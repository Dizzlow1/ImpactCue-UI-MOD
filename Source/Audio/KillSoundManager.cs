using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Networking;

namespace Dizzlow.ImpactCue
{
    internal enum KillSoundVariant
    {
        Normal,
        Headshot,
        Boss
    }

    internal static class KillSoundManager
    {
        private struct PendingSound
        {
            public float PlayAt;
            public KillSoundVariant Variant;
        }

        private const int SampleRate = 44100;
        private const string CustomSoundPrefix = "Custom: ";
        private const long MaxCustomSoundBytes = 8L * 1024L * 1024L;
        private const float MaxCustomSoundSeconds = 10f;
        private static readonly string[] SupportedCustomExtensions = { ".wav", ".mp3", ".ogg" };
        private static readonly string[] BuiltInPresetNames =
        {
            "Heavy Confirm",
            "Pulse Strike",
            "Sharp Confirm",
            "Bright Pop",
            "COD Style 1",
            "Battlefield Style 1",
            "Apex Style 1",
            "Apex Style 2",
            "Apex Style 3",
            "Apex Style 4",
            "Valorant Style 1",
            "Valorant Style 2",
            "Fortnite Style 1",
            "Among Us Style 1"
        };
        private static readonly Dictionary<string, AudioClip> Clips = new Dictionary<string, AudioClip>();
        private static readonly Dictionary<string, string> CustomSelectionClipKeys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, int> LoadingCustomClips = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, int> LoadingCustomSelections = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<string> FailedCustomSelections = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly HashSet<UnityWebRequest> ActiveCustomRequests = new HashSet<UnityWebRequest>();
        private static readonly List<PendingSound> Pending = new List<PendingSound>(8);
        private static GameObject _host;
        private static AudioSource _runtimeSource;
        private static AudioSource _previewSource;
        private static bool _audioConfigSubscribed;
        private static bool _selectionEventsSubscribed;
        private static float _lastPlayedAt = -100f;
        private static int _clipGeneration;
        private static string _customSoundDirectory;
        private static string[] _discoveredSoundOptions;
        private static bool _previewWhenReady;
        private static string _previewWhenReadySelection;
        private static KillSoundVariant _previewWhenReadyVariant;
        private static readonly System.Random PitchRandom = new System.Random();

        private static float AudioTime => Time.realtimeSinceStartup;

        internal static string[] DiscoverSoundOptions()
        {
            if (_discoveredSoundOptions != null)
                return _discoveredSoundOptions;

            var options = new List<string>(BuiltInPresetNames.Length + 8);
            options.AddRange(BuiltInPresetNames);

            try
            {
                var directory = ResolveCustomSoundDirectory();
                Directory.CreateDirectory(directory);
                var files = Directory.GetFiles(directory, "*.*", SearchOption.TopDirectoryOnly);
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);

                var added = 0;
                for (var i = 0; i < files.Length && added < 64; i++)
                {
                    var fileName = Path.GetFileName(files[i]);
                    if (string.IsNullOrWhiteSpace(fileName) || !IsSupportedCustomExtension(Path.GetExtension(fileName)))
                        continue;

                    FileInfo info;
                    try { info = new FileInfo(files[i]); }
                    catch { continue; }
                    var minimumBytes = fileName.EndsWith(".wav", StringComparison.OrdinalIgnoreCase) ? 44L : 128L;
                    if (!info.Exists || info.Length < minimumBytes || info.Length > MaxCustomSoundBytes)
                        continue;

                    options.Add(CustomSoundPrefix + fileName);
                    added++;
                }
            }
            catch (Exception ex)
            {
                Plugin.Debug("Custom kill-sound discovery failed: " + ex.GetType().Name + ": " + ex.Message);
            }

            _discoveredSoundOptions = options.ToArray();
            return _discoveredSoundOptions;
        }

        internal static AudioClip GetSharedClip(string selection, KillSoundVariant variant)
        {
            return GetOrCreateSelectedClip(selection, variant);
        }

        internal static bool IsSharedSelectionLoading(string selection)
        {
            return IsCustomSelectionLoading(selection);
        }

        internal static void EnsureCustomSoundDirectory()
        {
            try { Directory.CreateDirectory(ResolveCustomSoundDirectory()); }
            catch (Exception ex) { Plugin.Debug("Could not create custom sound directory: " + ex.Message); }
        }

        internal static void Initialize(GameObject host)
        {
            if (host != null)
                _host = host;

            EnsureSources();

            if (!_audioConfigSubscribed)
            {
                AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
                _audioConfigSubscribed = true;
            }

            SubscribeSelectionEvents();
        }

        internal static void PreloadConfiguredPresets()
        {
            if (Plugin.KillSoundEnabled == null || !Plugin.KillSoundEnabled.Value)
                return;

            try
            {
                var normalName = Plugin.KillSoundNormalPresetEntry != null
                    ? Plugin.KillSoundNormalPresetEntry.Value
                    : "Heavy Confirm";
                GetOrCreateSelectedClip(normalName, KillSoundVariant.Normal);

                if (Plugin.KillSoundHeadshotEnabled != null && Plugin.KillSoundHeadshotEnabled.Value)
                {
                    var headshotName = Plugin.KillSoundHeadshotPresetEntry != null
                        ? Plugin.KillSoundHeadshotPresetEntry.Value
                        : "Sharp Confirm";
                    GetOrCreateSelectedClip(headshotName, KillSoundVariant.Headshot);
                }

                if (Plugin.KillSoundBossEnabled != null && Plugin.KillSoundBossEnabled.Value)
                {
                    var bossName = Plugin.KillSoundBossPresetEntry != null
                        ? Plugin.KillSoundBossPresetEntry.Value
                        : "Heavy Confirm";
                    GetOrCreateSelectedClip(bossName, KillSoundVariant.Boss);
                }
            }
            catch (Exception ex)
            {
                Plugin.Debug("Kill sound preload failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void SubscribeSelectionEvents()
        {
            if (_selectionEventsSubscribed)
                return;

            if (Plugin.KillSoundNormalPresetEntry != null)
                Plugin.KillSoundNormalPresetEntry.SettingChanged += OnNormalSelectionChanged;
            if (Plugin.KillSoundHeadshotPresetEntry != null)
                Plugin.KillSoundHeadshotPresetEntry.SettingChanged += OnHeadshotSelectionChanged;
            if (Plugin.KillSoundBossPresetEntry != null)
                Plugin.KillSoundBossPresetEntry.SettingChanged += OnBossSelectionChanged;
            if (Plugin.KillSoundEnabled != null)
                Plugin.KillSoundEnabled.SettingChanged += OnKillSoundEnabledChanged;
            if (Plugin.KillSoundHeadshotEnabled != null)
                Plugin.KillSoundHeadshotEnabled.SettingChanged += OnHeadshotEnabledChanged;
            if (Plugin.KillSoundBossEnabled != null)
                Plugin.KillSoundBossEnabled.SettingChanged += OnBossEnabledChanged;
            _selectionEventsSubscribed = true;
        }

        private static void UnsubscribeSelectionEvents()
        {
            if (!_selectionEventsSubscribed)
                return;

            if (Plugin.KillSoundNormalPresetEntry != null)
                Plugin.KillSoundNormalPresetEntry.SettingChanged -= OnNormalSelectionChanged;
            if (Plugin.KillSoundHeadshotPresetEntry != null)
                Plugin.KillSoundHeadshotPresetEntry.SettingChanged -= OnHeadshotSelectionChanged;
            if (Plugin.KillSoundBossPresetEntry != null)
                Plugin.KillSoundBossPresetEntry.SettingChanged -= OnBossSelectionChanged;
            if (Plugin.KillSoundEnabled != null)
                Plugin.KillSoundEnabled.SettingChanged -= OnKillSoundEnabledChanged;
            if (Plugin.KillSoundHeadshotEnabled != null)
                Plugin.KillSoundHeadshotEnabled.SettingChanged -= OnHeadshotEnabledChanged;
            if (Plugin.KillSoundBossEnabled != null)
                Plugin.KillSoundBossEnabled.SettingChanged -= OnBossEnabledChanged;
            _selectionEventsSubscribed = false;
        }

        private static void OnNormalSelectionChanged(object sender, EventArgs args)
        {
            WarmSelection(Plugin.KillSoundNormalPresetEntry != null ? Plugin.KillSoundNormalPresetEntry.Value : "Heavy Confirm", KillSoundVariant.Normal);
        }

        private static void OnHeadshotSelectionChanged(object sender, EventArgs args)
        {
            WarmSelection(Plugin.KillSoundHeadshotPresetEntry != null ? Plugin.KillSoundHeadshotPresetEntry.Value : "Sharp Confirm", KillSoundVariant.Headshot);
        }

        private static void OnBossSelectionChanged(object sender, EventArgs args)
        {
            WarmSelection(Plugin.KillSoundBossPresetEntry != null ? Plugin.KillSoundBossPresetEntry.Value : "Heavy Confirm", KillSoundVariant.Boss);
        }

        private static void WarmSelection(string selection, KillSoundVariant variant)
        {
            try
            {
                if (_previewWhenReady && _previewWhenReadyVariant == variant &&
                    !string.Equals(_previewWhenReadySelection, (selection ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase))
                {
                    _previewWhenReady = false;
                    _previewWhenReadySelection = null;
                }

                FailedCustomSelections.Remove((selection ?? string.Empty).Trim());
                GetOrCreateSelectedClip(selection, variant);
            }
            catch (Exception ex)
            {
                Plugin.Debug("Kill sound warm-up failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void OnKillSoundEnabledChanged(object sender, EventArgs args)
        {
            if (Plugin.KillSoundEnabled != null && Plugin.KillSoundEnabled.Value)
                PreloadConfiguredPresets();
        }

        private static void OnHeadshotEnabledChanged(object sender, EventArgs args)
        {
            if (Plugin.KillSoundHeadshotEnabled != null && Plugin.KillSoundHeadshotEnabled.Value)
                OnHeadshotSelectionChanged(sender, args);
        }

        private static void OnBossEnabledChanged(object sender, EventArgs args)
        {
            if (Plugin.KillSoundBossEnabled != null && Plugin.KillSoundBossEnabled.Value)
                OnBossSelectionChanged(sender, args);
        }

        internal static void Reset()
        {
            Pending.Clear();
            _lastPlayedAt = -100f;

            if (_runtimeSource != null)
                _runtimeSource.Stop();
            StopPreview();
        }

        internal static void Shutdown()
        {
            Pending.Clear();
            _lastPlayedAt = -100f;

            if (_audioConfigSubscribed)
            {
                AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
                _audioConfigSubscribed = false;
            }

            UnsubscribeSelectionEvents();
            DestroySource(ref _runtimeSource);
            DestroySource(ref _previewSource);
            ClearClipCache();
            AbortAndDisposeActiveCustomRequests();
            FailedCustomSelections.Clear();
            _discoveredSoundOptions = null;
            _customSoundDirectory = null;
            _previewWhenReady = false;
            _previewWhenReadySelection = null;
            _host = null;
        }

        internal static void QueueKill(bool headshot, bool boss, bool wasAiming)
        {
            if (Plugin.KillSoundEnabled == null || !Plugin.KillSoundEnabled.Value)
                return;
            if (Plugin.ImpactCueEnabled != null && !Plugin.ImpactCueEnabled.Value)
                return;
            if (Plugin.KillSoundMuteScoped != null && Plugin.KillSoundMuteScoped.Value && wasAiming)
                return;

            KillSoundVariant variant;
            if (boss && Plugin.KillSoundBossEnabled != null && Plugin.KillSoundBossEnabled.Value)
                variant = KillSoundVariant.Boss;
            else if (headshot && Plugin.KillSoundHeadshotEnabled != null && Plugin.KillSoundHeadshotEnabled.Value)
                variant = KillSoundVariant.Headshot;
            else
                variant = KillSoundVariant.Normal;

            var delay = Plugin.KillSoundDelay != null ? Mathf.Max(0f, Plugin.KillSoundDelay.Value) : 0f;
            Pending.Add(new PendingSound
            {
                PlayAt = AudioTime + delay,
                Variant = variant
            });

            if (Pending.Count > 8)
                Pending.RemoveRange(0, Pending.Count - 8);
        }

        internal static void Preview(KillSoundVariant variant)
        {
            StopPreview();
            Play(variant, true);
        }

        internal static void StopPreview()
        {
            _previewWhenReady = false;
            _previewWhenReadySelection = null;
            if (_previewSource != null)
            {
                _previewSource.Stop();
                _previewSource.clip = null;
            }
        }

        internal static void Update()
        {
            if (Pending.Count == 0)
                return;

            if (!EnsureSources())
                return;

            var now = AudioTime;

            var writeIndex = 0;
            var count = Pending.Count;
            for (var readIndex = 0; readIndex < count; readIndex++)
            {
                var pending = Pending[readIndex];
                if (now >= pending.PlayAt)
                {
                    Play(pending.Variant, false);
                    continue;
                }

                if (writeIndex != readIndex)
                    Pending[writeIndex] = pending;
                writeIndex++;
            }

            if (writeIndex < count)
                Pending.RemoveRange(writeIndex, count - writeIndex);
        }

        private static void Play(KillSoundVariant variant, bool preview)
        {
            if (!EnsureSources())
            {
                Plugin.Log?.LogWarning("ImpactCue kill sound skipped because no AudioSource could be created.");
                return;
            }

            if (!preview)
            {
                if (Plugin.KillSoundEnabled == null || !Plugin.KillSoundEnabled.Value)
                    return;
                if (Plugin.ImpactCueEnabled != null && !Plugin.ImpactCueEnabled.Value)
                    return;
            }

            var now = AudioTime;
            if (!preview)
            {
                var minInterval = Plugin.KillSoundMinInterval != null ? Mathf.Max(0f, Plugin.KillSoundMinInterval.Value) : 0f;
                if (now - _lastPlayedAt < minInterval)
                    return;
            }

            string presetName;
            switch (variant)
            {
                case KillSoundVariant.Boss:
                    presetName = Plugin.KillSoundBossPresetEntry != null
                        ? Plugin.KillSoundBossPresetEntry.Value
                        : "Heavy Confirm";
                    break;
                case KillSoundVariant.Headshot:
                    presetName = Plugin.KillSoundHeadshotPresetEntry != null
                        ? Plugin.KillSoundHeadshotPresetEntry.Value
                        : "Sharp Confirm";
                    break;
                default:
                    presetName = Plugin.KillSoundNormalPresetEntry != null
                        ? Plugin.KillSoundNormalPresetEntry.Value
                        : "Heavy Confirm";
                    break;
            }

            var clip = GetOrCreateSelectedClip(presetName, variant);
            if (clip == null)
            {
                if (IsCustomSelectionLoading(presetName))
                {
                    if (preview)
                    {
                        _previewWhenReady = true;
                        _previewWhenReadySelection = (presetName ?? string.Empty).Trim();
                        _previewWhenReadyVariant = variant;
                    }
                    return;
                }

                Plugin.Log?.LogWarning("ImpactCue kill sound clip could not be created for preset '" + presetName + "'.");
                return;
            }

            var master = Plugin.KillSoundMasterVolume != null ? Mathf.Clamp01(Plugin.KillSoundMasterVolume.Value) : 1f;
            var eventVolume = 1f;
            if (variant == KillSoundVariant.Headshot && Plugin.KillSoundHeadshotVolume != null)
                eventVolume = Mathf.Clamp01(Plugin.KillSoundHeadshotVolume.Value);
            else if (variant == KillSoundVariant.Boss && Plugin.KillSoundBossVolume != null)
                eventVolume = Mathf.Clamp01(Plugin.KillSoundBossVolume.Value);
            else if (Plugin.KillSoundKillVolume != null)
                eventVolume = Mathf.Clamp01(Plugin.KillSoundKillVolume.Value);

            var pitch = Plugin.KillSoundPitch != null ? Plugin.KillSoundPitch.Value : 1f;
            if (variant == KillSoundVariant.Headshot && Plugin.KillSoundHeadshotPitchOffset != null)
                pitch += Plugin.KillSoundHeadshotPitchOffset.Value;
            if (variant == KillSoundVariant.Boss && Plugin.KillSoundBossPitchOffset != null)
                pitch += Plugin.KillSoundBossPitchOffset.Value;

            var random = Plugin.KillSoundPitchVariation != null ? Mathf.Max(0f, Plugin.KillSoundPitchVariation.Value) : 0f;
            if (random > 0.0001f)
                pitch += (float)((PitchRandom.NextDouble() * 2.0 - 1.0) * random);

            var volume = Mathf.Clamp01(master * eventVolume);
            var pan = Plugin.KillSoundStereoPan != null ? Mathf.Clamp(Plugin.KillSoundStereoPan.Value, -1f, 1f) : 0f;
            var source = preview ? _previewSource : _runtimeSource;

            if (!TryPlay(source, clip, volume, pitch, pan, preview))
            {

                RecoverSource(preview);
                source = preview ? _previewSource : _runtimeSource;
                if (!TryPlay(source, clip, volume, pitch, pan, preview))
                {
                    Plugin.Log?.LogError("ImpactCue kill sound playback failed after recreating the AudioSource.");
                    return;
                }
            }

            if (!preview)
                _lastPlayedAt = now;

            if (Plugin.IsDebugLoggingEnabled)
            {
                Plugin.Log?.LogInfo(
                    "ImpactCue kill sound played: variant=" + variant +
                    ", preset='" + presetName +
                    "', preview=" + preview +
                    ", volume=" + volume.ToString("0.00") +
                    ", pitch=" + Mathf.Clamp(pitch, 0.50f, 1.75f).ToString("0.00"));
            }
        }

        private static bool TryPlay(AudioSource source, AudioClip clip, float volume, float pitch, float pan, bool preview)
        {
            if (source == null || clip == null)
                return false;

            try
            {
                source.pitch = Mathf.Clamp(pitch, 0.50f, 1.75f);
                source.panStereo = Mathf.Clamp(pan, -1f, 1f);

                if (preview)
                {
                    source.Stop();
                    source.clip = clip;
                    source.volume = volume;
                    source.Play();
                }
                else
                {
                    source.volume = 1f;
                    source.PlayOneShot(clip, volume);
                }

                return true;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue kill sound playback exception: " + ex.Message);
                return false;
            }
        }

        private static bool EnsureSources()
        {
            if (_host == null && Plugin.Instance != null)
                _host = Plugin.Instance.gameObject;
            if (_host == null)
                return false;

            if (_runtimeSource == null)
                _runtimeSource = CreateSource();

            if (_previewSource == null)
                _previewSource = CreateSource();

            return _runtimeSource != null && _previewSource != null;
        }

        private static AudioSource CreateSource()
        {
            try
            {
                var source = _host.AddComponent<AudioSource>();
                ConfigureSource(source);
                return source;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue could not create an AudioSource: " + ex.Message);
                return null;
            }
        }

        private static void ConfigureSource(AudioSource source)
        {
            if (source == null)
                return;

            source.enabled = true;
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.priority = 0;
            source.reverbZoneMix = 0f;
            source.ignoreListenerPause = true;
            source.bypassEffects = true;
            source.bypassListenerEffects = true;
            source.bypassReverbZones = true;
            source.mute = false;
        }

        private static void RecoverSource(bool preview)
        {
            if (preview)
                DestroySource(ref _previewSource);
            else
                DestroySource(ref _runtimeSource);

            EnsureSources();
        }

        private static void DestroySource(ref AudioSource source)
        {
            if (source != null)
            {
                try
                {
                    source.Stop();
                    UnityEngine.Object.Destroy(source);
                }
                catch
                {

                }
            }

            source = null;
        }

        private static void ClearClipCache()
        {
            _clipGeneration++;
            LoadingCustomClips.Clear();
            LoadingCustomSelections.Clear();
            CustomSelectionClipKeys.Clear();
            _previewWhenReady = false;
            _previewWhenReadySelection = null;

            foreach (var pair in Clips)
            {
                if (pair.Value != null)
                    UnityEngine.Object.Destroy(pair.Value);
            }

            Clips.Clear();
        }

        private static void AbortAndDisposeActiveCustomRequests()
        {
            if (ActiveCustomRequests.Count == 0)
                return;

            var requests = new UnityWebRequest[ActiveCustomRequests.Count];
            ActiveCustomRequests.CopyTo(requests);
            ActiveCustomRequests.Clear();

            for (var i = 0; i < requests.Length; i++)
            {
                var request = requests[i];
                if (request == null)
                    continue;

                try { request.Abort(); }
                catch (Exception ex) { Plugin.Debug("Custom audio request abort during shutdown failed: " + ex.Message); }

                try { request.Dispose(); }
                catch (Exception ex) { Plugin.Debug("Custom audio request dispose during shutdown failed: " + ex.Message); }
            }
        }

        private static void ReleaseCustomRequest(ref UnityWebRequest request, bool abort)
        {
            var current = request;
            request = null;
            if (current == null || !ActiveCustomRequests.Remove(current))
                return;

            if (abort)
            {
                try { current.Abort(); }
                catch (Exception ex) { Plugin.Debug("Custom audio request abort failed: " + ex.Message); }
            }

            try { current.Dispose(); }
            catch (Exception ex) { Plugin.Debug("Custom audio request dispose failed: " + ex.Message); }
        }

        private static void OnAudioConfigurationChanged(bool deviceWasChanged)
        {

            DestroySource(ref _runtimeSource);
            DestroySource(ref _previewSource);
            ClearClipCache();
            _lastPlayedAt = -100f;
            EnsureSources();
            PreloadConfiguredPresets();

            if (Plugin.IsDebugLoggingEnabled)
                Plugin.Log?.LogInfo("ImpactCue audio backend changed; kill-sound sources were rebuilt. deviceChanged=" + deviceWasChanged);
        }

        private static AudioClip GetOrCreateSelectedClip(string selection, KillSoundVariant variant)
        {
            var value = (selection ?? string.Empty).Trim();
            var isCustom = value.StartsWith(CustomSoundPrefix, StringComparison.OrdinalIgnoreCase);
            if (isCustom)
            {
                if (FailedCustomSelections.Contains(value))
                    return null;

                if (CustomSelectionClipKeys.TryGetValue(value, out var cachedKey) &&
                    Clips.TryGetValue(cachedKey, out var cachedClip) && cachedClip != null)
                    return cachedClip;

                if (!TryResolveCustomSoundPath(value, out var customPath))
                {
                    FailedCustomSelections.Add(value);
                    Plugin.Log?.LogWarning("ImpactCue custom kill sound is missing or invalid: " + value);
                    return null;
                }

                string fullPath;
                try { fullPath = Path.GetFullPath(customPath); }
                catch { fullPath = customPath; }

                var key = "custom|" + fullPath.ToLowerInvariant();
                CustomSelectionClipKeys[value] = key;
                if (Clips.TryGetValue(key, out var existing) && existing != null)
                    return existing;

                var extension = Path.GetExtension(fullPath);
                if (extension.Equals(".wav", StringComparison.OrdinalIgnoreCase))
                {
                    var clip = LoadCustomPcm16Wav(fullPath);
                    if (clip != null)
                    {
                        Clips[key] = clip;
                        return clip;
                    }

                    // Fall back to Unity's native WAV decoder for non-PCM / compressed WAV formats.
                    ScheduleCompressedCustomLoad(fullPath, key, value);
                    return null;
                }

                ScheduleCompressedCustomLoad(fullPath, key, value);
                return null;
            }

            return GetOrCreateClip(ResolvePreset(value), variant);
        }

        private static bool TryResolveCustomSoundPath(string selection, out string path)
        {
            path = null;
            var value = (selection ?? string.Empty).Trim();
            if (!value.StartsWith(CustomSoundPrefix, StringComparison.OrdinalIgnoreCase))
                return false;

            var fileName = value.Substring(CustomSoundPrefix.Length).Trim();
            if (fileName.Length == 0 || fileName.Length > 180)
                return false;
            if (!string.Equals(fileName, Path.GetFileName(fileName), StringComparison.Ordinal) ||
                !IsSupportedCustomExtension(Path.GetExtension(fileName)))
                return false;

            var directory = ResolveCustomSoundDirectory();
            var candidate = Path.Combine(directory, fileName);
            try
            {
                var fullDirectory = Path.GetFullPath(directory).TrimEnd(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }) + Path.DirectorySeparatorChar;
                var fullCandidate = Path.GetFullPath(candidate);
                if (!fullCandidate.StartsWith(fullDirectory, StringComparison.OrdinalIgnoreCase))
                    return false;
                if (!File.Exists(fullCandidate))
                    return false;
                path = fullCandidate;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsSupportedCustomExtension(string extension)
        {
            if (string.IsNullOrWhiteSpace(extension))
                return false;

            for (var i = 0; i < SupportedCustomExtensions.Length; i++)
            {
                if (extension.Equals(SupportedCustomExtensions[i], StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

        private static bool IsCustomSelectionLoading(string selection)
        {
            var value = (selection ?? string.Empty).Trim();
            if (value.Length == 0)
                return false;

            return LoadingCustomSelections.TryGetValue(value, out var generation) && generation == _clipGeneration;
        }

        private static void ScheduleCompressedCustomLoad(string fullPath, string key, string selection)
        {
            if (string.IsNullOrWhiteSpace(fullPath) || string.IsNullOrWhiteSpace(key))
                return;
            if (Clips.TryGetValue(key, out var existing) && existing != null)
                return;
            if (LoadingCustomClips.TryGetValue(key, out var loadingGeneration) && loadingGeneration == _clipGeneration)
                return;
            if (Plugin.Instance == null)
            {
                FailedCustomSelections.Add(selection);
                return;
            }

            var generation = _clipGeneration;
            LoadingCustomClips[key] = generation;
            LoadingCustomSelections[selection] = generation;
            Plugin.Instance.StartCoroutine(LoadCompressedCustomClipCoroutine(fullPath, key, selection, generation));
        }

        private static IEnumerator LoadCompressedCustomClipCoroutine(string fullPath, string key, string selection, int generation)
        {
            UnityWebRequest request = null;
            string setupError = null;

            try
            {
                var info = new FileInfo(fullPath);
                if (!info.Exists || info.Length < 128)
                    setupError = "Audio file is empty or incomplete.";
                else if (info.Length > MaxCustomSoundBytes)
                    setupError = "Custom sound file is larger than 8 MB.";
                else
                {
                    var extension = Path.GetExtension(fullPath);
                    var audioType = extension.Equals(".mp3", StringComparison.OrdinalIgnoreCase)
                        ? AudioType.MPEG
                        : extension.Equals(".wav", StringComparison.OrdinalIgnoreCase)
                            ? AudioType.WAV
                            : AudioType.OGGVORBIS;
                    var uri = new Uri(fullPath).AbsoluteUri;
                    request = UnityWebRequestMultimedia.GetAudioClip(uri, audioType);
                    if (request != null)
                        ActiveCustomRequests.Add(request);
                }
            }
            catch (Exception ex)
            {
                setupError = ex.Message;
            }

            if (!string.IsNullOrEmpty(setupError) || request == null)
            {
                ReleaseCustomRequest(ref request, true);
                MarkCustomLoadFailed(selection, key, generation, setupError ?? "Could not create Unity audio request.");
                yield break;
            }

            UnityWebRequestAsyncOperation operation = null;
            string sendError = null;
            try
            {
                operation = request.SendWebRequest();
            }
            catch (Exception ex)
            {
                sendError = ex.Message;
            }

            if (!string.IsNullOrEmpty(sendError) || operation == null)
            {
                ReleaseCustomRequest(ref request, true);
                MarkCustomLoadFailed(selection, key, generation, sendError ?? "Could not start Unity audio request.");
                yield break;
            }

            try
            {
                while (!operation.isDone)
                    yield return null;

                if (generation != _clipGeneration)
                {
                    CompleteCustomLoad(key, selection, generation);
                    yield break;
                }

                AudioClip loadedClip = null;
                string loadError = null;
                try
                {
                    if (request.result != UnityWebRequest.Result.Success)
                        loadError = "Unity audio decoder failed: " + request.error;
                    else
                    {
                        loadedClip = DownloadHandlerAudioClip.GetContent(request);
                        if (loadedClip == null)
                            loadError = "Unity returned no AudioClip.";
                        else if (loadedClip.length <= 0f || loadedClip.length > MaxCustomSoundSeconds + 0.01f)
                            loadError = "Custom sound must be 10 seconds or shorter.";
                        else if (loadedClip.channels < 1 || loadedClip.channels > 2)
                            loadError = "Custom sound must be mono or stereo.";
                    }

                    if (loadError == null && loadedClip != null)
                    {
                        loadedClip.name = "ImpactCue_Custom_" + Path.GetFileNameWithoutExtension(fullPath);
                        Clips[key] = loadedClip;
                        loadedClip = null;
                        FailedCustomSelections.Remove(selection);
                    }
                }
                catch (Exception ex)
                {
                    loadError = ex.Message;
                }

                if (loadedClip != null)
                    UnityEngine.Object.Destroy(loadedClip);
                CompleteCustomLoad(key, selection, generation);

                if (loadError != null)
                {
                    if (generation == _clipGeneration)
                    {
                        FailedCustomSelections.Add(selection);
                        if (_previewWhenReady && string.Equals(_previewWhenReadySelection, selection, StringComparison.OrdinalIgnoreCase))
                        {
                            _previewWhenReady = false;
                            _previewWhenReadySelection = null;
                        }
                        Plugin.Log?.LogWarning("ImpactCue custom kill sound could not be loaded: " + loadError);
                    }
                    yield break;
                }

                if (generation == _clipGeneration && _previewWhenReady &&
                    string.Equals(_previewWhenReadySelection, selection, StringComparison.OrdinalIgnoreCase))
                {
                    var variant = _previewWhenReadyVariant;
                    _previewWhenReady = false;
                    _previewWhenReadySelection = null;
                    Play(variant, true);
                }
            }
            finally
            {
                ReleaseCustomRequest(ref request, false);
            }
        }

        private static void MarkCustomLoadFailed(string selection, string key, int generation, string error)
        {
            CompleteCustomLoad(key, selection, generation);
            if (generation != _clipGeneration)
                return;

            FailedCustomSelections.Add(selection);
            if (_previewWhenReady && string.Equals(_previewWhenReadySelection, selection, StringComparison.OrdinalIgnoreCase))
            {
                _previewWhenReady = false;
                _previewWhenReadySelection = null;
            }
            Plugin.Log?.LogWarning("ImpactCue custom kill sound could not be loaded: " + error);
        }

        private static void CompleteCustomLoad(string key, string selection, int generation)
        {
            if (LoadingCustomClips.TryGetValue(key, out var activeGeneration) && activeGeneration == generation)
                LoadingCustomClips.Remove(key);
            if (!string.IsNullOrWhiteSpace(selection) &&
                LoadingCustomSelections.TryGetValue(selection, out var selectionGeneration) && selectionGeneration == generation)
                LoadingCustomSelections.Remove(selection);
        }

        private static string ResolveCustomSoundDirectory()
        {
            if (!string.IsNullOrEmpty(_customSoundDirectory))
                return _customSoundDirectory;

            var assemblyPath = Assembly.GetExecutingAssembly().Location;
            var pluginDirectory = Path.GetDirectoryName(assemblyPath) ?? string.Empty;
            _customSoundDirectory = Path.Combine(pluginDirectory, "sounds");
            return _customSoundDirectory;
        }

        private static AudioClip LoadCustomPcm16Wav(string path)
        {
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists || info.Length < 44)
                    throw new InvalidDataException("WAV file is empty or incomplete.");
                if (info.Length > MaxCustomSoundBytes)
                    throw new InvalidDataException("Custom sound file is larger than 8 MB.");

                using (var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    return LoadPcm16Wav(stream, "ImpactCue_Custom_" + Path.GetFileNameWithoutExtension(path), "custom sound '" + Path.GetFileName(path) + "'", true);
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue custom kill sound could not be loaded: " + ex.Message);
                return null;
            }
        }

        private static KillSoundPreset ResolvePreset(string value)
        {
            switch ((value ?? string.Empty).Trim())
            {
                case "Pulse Strike":
                case "ApexStyle":
                    return KillSoundPreset.PulseStrike;
                case "Sharp Confirm":
                case "ValorantStyle":
                    return KillSoundPreset.SharpConfirm;
                case "Bright Pop":
                case "FortniteStyle":
                    return KillSoundPreset.BrightPop;
                case "Apex Style 1":
                    return KillSoundPreset.ApexStyle1;
                case "Apex Style 2":
                    return KillSoundPreset.ApexStyle2;
                case "Apex Style 3":
                    return KillSoundPreset.ApexStyle3;
                case "Apex Style 4":
                    return KillSoundPreset.ApexStyle4;
                case "Valorant Style 1":
                    return KillSoundPreset.ValorantStyle1;
                case "Valorant Style 2":
                    return KillSoundPreset.ValorantStyle2;
                case "Fortnite Style 1":
                    return KillSoundPreset.FortniteStyle1;
                case "Among Us Style 1":
                    return KillSoundPreset.AmongUsStyle1;
                case "COD Style 1":
                    return KillSoundPreset.CODStyle1;
                case "Battlefield Style 1":
                    return KillSoundPreset.BattlefieldStyle1;
                case "Heavy Confirm":
                case "CODStyle":
                default:
                    return KillSoundPreset.HeavyConfirm;
            }
        }

        private static AudioClip GetOrCreateClip(KillSoundPreset preset, KillSoundVariant variant)
        {
            var embedded = preset == KillSoundPreset.ApexStyle1 ||
                           preset == KillSoundPreset.ApexStyle2 ||
                           preset == KillSoundPreset.ApexStyle3 ||
                           preset == KillSoundPreset.ApexStyle4 ||
                           preset == KillSoundPreset.ValorantStyle1 ||
                           preset == KillSoundPreset.ValorantStyle2 ||
                           preset == KillSoundPreset.FortniteStyle1 ||
                           preset == KillSoundPreset.AmongUsStyle1 ||
                           preset == KillSoundPreset.CODStyle1 ||
                           preset == KillSoundPreset.BattlefieldStyle1;
            var key = embedded ? preset.ToString() : preset + "_" + variant;
            if (Clips.TryGetValue(key, out var existing) && existing != null)
                return existing;

            var clip = BuildClip(preset, variant);
            Clips[key] = clip;
            return clip;
        }

        private static AudioClip BuildClip(KillSoundPreset preset, KillSoundVariant variant)
        {
            if (preset == KillSoundPreset.ApexStyle1)
                return LoadEmbeddedPcm16Wav("ImpactCue.Audio.ApexStyle1.wav", "ImpactCue_ApexStyle1");
            if (preset == KillSoundPreset.ApexStyle2)
                return LoadEmbeddedPcm16Wav("ImpactCue.Audio.ApexStyle2.wav", "ImpactCue_ApexStyle2");
            if (preset == KillSoundPreset.ApexStyle3)
                return LoadEmbeddedPcm16Wav("ImpactCue.Audio.ApexStyle3.wav", "ImpactCue_ApexStyle3");
            if (preset == KillSoundPreset.ApexStyle4)
                return LoadEmbeddedPcm16Wav("ImpactCue.Audio.ApexStyle4.wav", "ImpactCue_ApexStyle4");
            if (preset == KillSoundPreset.ValorantStyle1)
                return LoadEmbeddedPcm16Wav("ImpactCue.Audio.ValorantStyle1.wav", "ImpactCue_ValorantStyle1");
            if (preset == KillSoundPreset.ValorantStyle2)
                return LoadEmbeddedPcm16Wav("ImpactCue.Audio.ValorantStyle2.wav", "ImpactCue_ValorantStyle2");
            if (preset == KillSoundPreset.FortniteStyle1)
                return LoadEmbeddedPcm16Wav("ImpactCue.Audio.FortniteStyle1.wav", "ImpactCue_FortniteStyle1");
            if (preset == KillSoundPreset.AmongUsStyle1)
                return LoadEmbeddedPcm16Wav("ImpactCue.Audio.AmongUsStyle1.wav", "ImpactCue_AmongUsStyle1");
            if (preset == KillSoundPreset.CODStyle1)
                return LoadEmbeddedPcm16Wav("ImpactCue.Audio.CODStyle1.wav", "ImpactCue_CODStyle1");
            if (preset == KillSoundPreset.BattlefieldStyle1)
                return LoadEmbeddedPcm16Wav("ImpactCue.Audio.BattlefieldStyle1.wav", "ImpactCue_BattlefieldStyle1");

            var duration = preset == KillSoundPreset.BrightPop ? 0.19f :
                           preset == KillSoundPreset.PulseStrike ? 0.17f :
                           preset == KillSoundPreset.SharpConfirm ? 0.145f : 0.12f;
            if (variant == KillSoundVariant.Boss)
                duration += 0.045f;

            var count = Mathf.CeilToInt(duration * SampleRate);
            var samples = new float[count];
            uint noiseState = (uint)(0x91E10DA5u + (int)preset * 977u + (int)variant * 131u);
            var variantFreq = variant == KillSoundVariant.Headshot ? 1.16f : variant == KillSoundVariant.Boss ? 0.84f : 1f;

            for (var i = 0; i < count; i++)
            {
                var t = i / (float)SampleRate;
                var n = NextNoise(ref noiseState);
                float value;

                switch (preset)
                {
                    case KillSoundPreset.PulseStrike:
                    {
                        var env = Mathf.Exp(-t * 17f);
                        var chirpFreq = (420f + 2400f * t) * variantFreq;
                        var pulse = Mathf.Sin(2f * Mathf.PI * chirpFreq * t) * 0.48f;
                        var body = Mathf.Sin(2f * Mathf.PI * 168f * variantFreq * t) * Mathf.Exp(-t * 22f) * 0.30f;
                        var secondT = Mathf.Max(0f, t - 0.055f);
                        var second = t > 0.055f
                            ? Mathf.Sin(2f * Mathf.PI * 690f * variantFreq * secondT) * Mathf.Exp(-secondT * 32f) * 0.28f
                            : 0f;
                        value = (pulse + body + second + n * 0.035f) * env;
                        break;
                    }

                    case KillSoundPreset.SharpConfirm:
                    {
                        var env = Mathf.Exp(-t * 23f);
                        var ping = Mathf.Sin(2f * Mathf.PI * 1040f * variantFreq * t) * 0.52f;
                        var harmonic = Mathf.Sin(2f * Mathf.PI * 1560f * variantFreq * t) * 0.24f;
                        var click = n * Mathf.Exp(-t * 80f) * 0.16f;
                        value = (ping + harmonic) * env + click;
                        break;
                    }

                    case KillSoundPreset.BrightPop:
                    {
                        var env = Mathf.Exp(-t * 13f);
                        var a = Mathf.Sin(2f * Mathf.PI * 660f * variantFreq * t) * 0.38f;
                        var b = Mathf.Sin(2f * Mathf.PI * 990f * variantFreq * t) * 0.22f;
                        var c = Mathf.Sin(2f * Mathf.PI * 1320f * variantFreq * t) * 0.14f;
                        var secondT = Mathf.Max(0f, t - 0.07f);
                        var sparkle = t > 0.07f
                            ? Mathf.Sin(2f * Mathf.PI * 880f * variantFreq * secondT) * Mathf.Exp(-secondT * 25f) * 0.20f
                            : 0f;
                        value = (a + b + c) * env + sparkle + n * Mathf.Exp(-t * 50f) * 0.025f;
                        break;
                    }

                    default:
                    {
                        var low = Mathf.Sin(2f * Mathf.PI * 108f * variantFreq * t) * Mathf.Exp(-t * 30f) * 0.50f;
                        var mid = Mathf.Sin(2f * Mathf.PI * 720f * variantFreq * t) * Mathf.Exp(-t * 42f) * 0.30f;
                        var tick = n * Mathf.Exp(-t * 95f) * 0.18f;
                        value = low + mid + tick;
                        break;
                    }
                }

                if (variant == KillSoundVariant.Boss)
                    value += Mathf.Sin(2f * Mathf.PI * 72f * t) * Mathf.Exp(-t * 16f) * 0.20f;
                else if (variant == KillSoundVariant.Headshot)
                    value += Mathf.Sin(2f * Mathf.PI * 2100f * t) * Mathf.Exp(-t * 55f) * 0.12f;

                samples[i] = value;
            }

            Normalize(samples, 0.88f);
            var clip = AudioClip.Create("ImpactCue_" + preset + "_" + variant, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip LoadEmbeddedPcm16Wav(string resourceName, string clipName)
        {
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                using (var stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                    {
                        Plugin.Log?.LogError("ImpactCue embedded kill-sound resource not found: " + resourceName);
                        return null;
                    }

                    return LoadPcm16Wav(stream, clipName, "embedded sound '" + resourceName + "'", false);
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogError("ImpactCue failed to load embedded kill sound '" + resourceName + "': " + ex.Message);
                return null;
            }
        }

        private static AudioClip LoadPcm16Wav(Stream stream, string clipName, string sourceLabel, bool enforceCustomLimits)
        {
            using (var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, true))
            {
                if (new string(reader.ReadChars(4)) != "RIFF")
                    throw new InvalidDataException("Missing RIFF header in " + sourceLabel + ".");

                reader.ReadInt32();
                if (new string(reader.ReadChars(4)) != "WAVE")
                    throw new InvalidDataException("Missing WAVE header in " + sourceLabel + ".");

                ushort audioFormat = 0;
                ushort channels = 0;
                int sampleRate = 0;
                ushort bitsPerSample = 0;
                byte[] pcmData = null;

                while (stream.Position + 8 <= stream.Length)
                {
                    var chunkId = new string(reader.ReadChars(4));
                    var chunkSize = reader.ReadInt32();
                    if (chunkSize < 0 || stream.Position + chunkSize > stream.Length)
                        throw new InvalidDataException("Invalid WAV chunk size in " + sourceLabel + ".");

                    if (chunkId == "fmt ")
                    {
                        if (chunkSize < 16)
                            throw new InvalidDataException("Invalid WAV fmt chunk in " + sourceLabel + ".");
                        audioFormat = reader.ReadUInt16();
                        channels = reader.ReadUInt16();
                        sampleRate = reader.ReadInt32();
                        reader.ReadInt32();
                        reader.ReadUInt16();
                        bitsPerSample = reader.ReadUInt16();
                        var remaining = chunkSize - 16;
                        if (remaining > 0)
                        {
                            var extra = reader.ReadBytes(remaining);
                            // WAVE_FORMAT_EXTENSIBLE (0xFFFE): sub-format tag is at offset 8..9 of the extension.
                            if (audioFormat == 0xFFFE && extra.Length >= 10)
                                audioFormat = (ushort)(extra[8] | (extra[9] << 8));
                        }
                    }
                    else if (chunkId == "data")
                    {
                        pcmData = reader.ReadBytes(chunkSize);
                    }
                    else
                    {
                        reader.ReadBytes(chunkSize);
                    }

                    if ((chunkSize & 1) != 0 && stream.Position < stream.Length)
                        reader.ReadByte();
                }

                var isPcm = audioFormat == 1 && (bitsPerSample == 8 || bitsPerSample == 16 || bitsPerSample == 24 || bitsPerSample == 32);
                var isFloat = audioFormat == 3 && bitsPerSample == 32;
                if (!isPcm && !isFloat)
                    throw new InvalidDataException($"Unsupported WAV encoding (format={audioFormat}, bits={bitsPerSample}) for {sourceLabel}.");
                var bytesPerSample = bitsPerSample / 8;
                if (channels < 1 || channels > 2 || sampleRate < 8000 || sampleRate > 192000 || pcmData == null || pcmData.Length < bytesPerSample)
                    throw new InvalidDataException("Unsupported or incomplete WAV format in " + sourceLabel + ".");

                var sampleCount = pcmData.Length / bytesPerSample;
                var frameCount = sampleCount / channels;
                if (frameCount <= 0)
                    throw new InvalidDataException("WAV has no audio frames in " + sourceLabel + ".");
                if (enforceCustomLimits && frameCount / (float)sampleRate > MaxCustomSoundSeconds)
                    throw new InvalidDataException("Custom sound must be 10 seconds or shorter.");

                var samples = new float[frameCount * channels];
                if (isFloat)
                {
                    for (var i = 0; i < samples.Length; i++)
                        samples[i] = Mathf.Clamp(BitConverter.ToSingle(pcmData, i * 4), -1f, 1f);
                }
                else if (bitsPerSample == 8)
                {
                    for (var i = 0; i < samples.Length; i++)
                        samples[i] = (pcmData[i] - 128) / 128f;
                }
                else if (bitsPerSample == 16)
                {
                    for (var i = 0; i < samples.Length; i++)
                    {
                        var lo = pcmData[i * 2];
                        var hi = pcmData[i * 2 + 1];
                        short value = (short)(lo | (hi << 8));
                        samples[i] = value / 32768f;
                    }
                }
                else if (bitsPerSample == 24)
                {
                    for (var i = 0; i < samples.Length; i++)
                    {
                        var o = i * 3;
                        int value = pcmData[o] | (pcmData[o + 1] << 8) | (pcmData[o + 2] << 16);
                        if ((value & 0x800000) != 0)
                            value |= unchecked((int)0xFF000000);
                        samples[i] = value / 8388608f;
                    }
                }
                else if (bitsPerSample == 32)
                {
                    for (var i = 0; i < samples.Length; i++)
                        samples[i] = BitConverter.ToInt32(pcmData, i * 4) / 2147483648f;
                }

                var safeName = string.IsNullOrWhiteSpace(clipName) ? "ImpactCue_Custom" : clipName;
                var clip = AudioClip.Create(safeName, frameCount, channels, sampleRate, false);
                if (!clip.SetData(samples, 0))
                {
                    UnityEngine.Object.Destroy(clip);
                    throw new InvalidDataException("Unity AudioClip.SetData failed for " + sourceLabel + ".");
                }

                return clip;
            }
        }

        private static float NextNoise(ref uint state)
        {
            state = state * 1664525u + 1013904223u;
            return ((state >> 8) / 8388607.5f) - 1f;
        }

        private static void Normalize(float[] samples, float peak)
        {
            var max = 0f;
            for (var i = 0; i < samples.Length; i++)
                max = Mathf.Max(max, Mathf.Abs(samples[i]));

            if (max < 0.0001f)
                return;

            var gain = peak / max;
            for (var i = 0; i < samples.Length; i++)
                samples[i] *= gain;
        }
    }
}
