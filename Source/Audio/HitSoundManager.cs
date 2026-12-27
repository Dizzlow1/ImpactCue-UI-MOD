using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal enum HitSoundVariant
    {
        Flesh,
        Armor,
        Break,
        Head
    }

    internal static class HitSoundManager
    {
        private struct PendingSound
        {
            public float PlayAt;
            public HitSoundVariant Variant;
        }

        private static readonly List<PendingSound> Pending = new List<PendingSound>(16);
        private static readonly System.Random PitchRandom = new System.Random();

        private static GameObject _host;
        private static AudioSource _runtimeSource;
        private static AudioSource _previewSource;
        private static bool _selectionEventsSubscribed;
        private static int _breakId, _breakFrame = -1;
        private static float _lastPlayedAt = -100f;

        private static bool _previewWhenReady;
        private static string _previewWhenReadySelection;
        private static HitSoundVariant _previewWhenReadyVariant;

        private static float AudioTime => Time.realtimeSinceStartup;

        internal static void Initialize(GameObject host)
        {
            if (host != null)
                _host = host;

            EnsureSources();
            SubscribeSelectionEvents();
        }

        internal static void PreloadConfiguredPresets()
        {
            if (Plugin.HitSoundEnabled == null || !Plugin.HitSoundEnabled.Value)
                return;

            try
            {
                if (Plugin.HitSoundBodyEnabled == null || Plugin.HitSoundBodyEnabled.Value)
                    WarmSelection(GetPresetName(HitSoundVariant.Flesh), HitSoundVariant.Flesh);

                if (Plugin.HitSoundArmorEnabled == null || Plugin.HitSoundArmorEnabled.Value)
                    WarmSelection(GetPresetName(HitSoundVariant.Armor), HitSoundVariant.Armor);

                if (Plugin.BreakSound.Value)
                    WarmSelection(GetPresetName(HitSoundVariant.Break), HitSoundVariant.Break);

                if (Plugin.HitSoundHeadEnabled == null || Plugin.HitSoundHeadEnabled.Value)
                    WarmSelection(GetPresetName(HitSoundVariant.Head), HitSoundVariant.Head);
            }
            catch (Exception ex)
            {
                Plugin.Debug("Hit sound preload failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static void SubscribeSelectionEvents()
        {
            if (_selectionEventsSubscribed)
                return;

            if (Plugin.HitSoundBodyPresetEntry != null)
                Plugin.HitSoundBodyPresetEntry.SettingChanged += OnBodySelectionChanged;
            if (Plugin.HitSoundArmorPresetEntry != null)
                Plugin.HitSoundArmorPresetEntry.SettingChanged += OnArmorSelectionChanged;
            if (Plugin.HitSoundHeadPresetEntry != null)
                Plugin.HitSoundHeadPresetEntry.SettingChanged += OnHeadSelectionChanged;
            if (Plugin.HitSoundEnabled != null)
                Plugin.HitSoundEnabled.SettingChanged += OnHitSoundEnabledChanged;
            if (Plugin.HitSoundBodyEnabled != null)
                Plugin.HitSoundBodyEnabled.SettingChanged += OnBodyEnabledChanged;
            if (Plugin.HitSoundArmorEnabled != null)
                Plugin.HitSoundArmorEnabled.SettingChanged += OnArmorEnabledChanged;
            if (Plugin.HitSoundHeadEnabled != null)
                Plugin.HitSoundHeadEnabled.SettingChanged += OnHeadEnabledChanged;

            Plugin.BreakSound.SettingChanged += OnBreakChanged;
            Plugin.BreakPreset.SettingChanged += OnBreakChanged;
            _selectionEventsSubscribed = true;
        }

        private static void UnsubscribeSelectionEvents()
        {
            if (!_selectionEventsSubscribed)
                return;

            if (Plugin.HitSoundBodyPresetEntry != null)
                Plugin.HitSoundBodyPresetEntry.SettingChanged -= OnBodySelectionChanged;
            if (Plugin.HitSoundArmorPresetEntry != null)
                Plugin.HitSoundArmorPresetEntry.SettingChanged -= OnArmorSelectionChanged;
            if (Plugin.HitSoundHeadPresetEntry != null)
                Plugin.HitSoundHeadPresetEntry.SettingChanged -= OnHeadSelectionChanged;
            if (Plugin.HitSoundEnabled != null)
                Plugin.HitSoundEnabled.SettingChanged -= OnHitSoundEnabledChanged;
            if (Plugin.HitSoundBodyEnabled != null)
                Plugin.HitSoundBodyEnabled.SettingChanged -= OnBodyEnabledChanged;
            if (Plugin.HitSoundArmorEnabled != null)
                Plugin.HitSoundArmorEnabled.SettingChanged -= OnArmorEnabledChanged;
            if (Plugin.HitSoundHeadEnabled != null)
                Plugin.HitSoundHeadEnabled.SettingChanged -= OnHeadEnabledChanged;

            Plugin.BreakSound.SettingChanged -= OnBreakChanged;
            Plugin.BreakPreset.SettingChanged -= OnBreakChanged;
            _selectionEventsSubscribed = false;
        }

        private static void OnBreakChanged(object sender, EventArgs args)
        {
            if (Plugin.BreakSound.Value && Plugin.HitSoundEnabled.Value)
                WarmSelection(GetPresetName(HitSoundVariant.Break), HitSoundVariant.Break);
        }

        private static void OnBodySelectionChanged(object sender, EventArgs args)
        {
            WarmSelection(GetPresetName(HitSoundVariant.Flesh), HitSoundVariant.Flesh);
        }

        private static void OnArmorSelectionChanged(object sender, EventArgs args)
        {
            WarmSelection(GetPresetName(HitSoundVariant.Armor), HitSoundVariant.Armor);
        }

        private static void OnHeadSelectionChanged(object sender, EventArgs args)
        {
            WarmSelection(GetPresetName(HitSoundVariant.Head), HitSoundVariant.Head);
        }

        private static void OnHitSoundEnabledChanged(object sender, EventArgs args)
        {
            if (Plugin.HitSoundEnabled != null && Plugin.HitSoundEnabled.Value)
                PreloadConfiguredPresets();
        }

        private static void OnBodyEnabledChanged(object sender, EventArgs args)
        {
            if (Plugin.HitSoundBodyEnabled != null && Plugin.HitSoundBodyEnabled.Value)
                OnBodySelectionChanged(sender, args);
        }

        private static void OnArmorEnabledChanged(object sender, EventArgs args)
        {
            if (Plugin.HitSoundArmorEnabled != null && Plugin.HitSoundArmorEnabled.Value)
                OnArmorSelectionChanged(sender, args);
        }

        private static void OnHeadEnabledChanged(object sender, EventArgs args)
        {
            if (Plugin.HitSoundHeadEnabled != null && Plugin.HitSoundHeadEnabled.Value)
                OnHeadSelectionChanged(sender, args);
        }

        private static void WarmSelection(string selection, HitSoundVariant variant)
        {
            try
            {
                if (_previewWhenReady && _previewWhenReadyVariant == variant &&
                    !string.Equals(_previewWhenReadySelection, (selection ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase))
                    StopPreview();

                KillSoundManager.GetSharedClip(selection, ToKillVariant(variant));
            }
            catch (Exception ex)
            {
                Plugin.Debug("Hit sound warm-up failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        internal static void Reset()
        {
            Pending.Clear();
            _breakFrame = -1;
            _breakId = 0;
            _lastPlayedAt = -100f;
            _previewWhenReady = false;
            _previewWhenReadySelection = null;

            if (_runtimeSource != null)
                _runtimeSource.Stop();
            if (_previewSource != null)
                _previewSource.Stop();
        }

        internal static void Shutdown()
        {
            Reset();
            UnsubscribeSelectionEvents();
            DestroySource(ref _runtimeSource);
            DestroySource(ref _previewSource);
            _host = null;
        }

        private static bool IsBreakShot() =>
            _breakFrame == Time.frameCount && _breakId == ShotCorrelationContext.CurrentId;

        internal static void QueueBreak(bool muted)
        {
            if (muted || IsBreakShot()) return;
            _breakFrame = Time.frameCount;
            _breakId = ShotCorrelationContext.CurrentId;
            Pending.Add(new PendingSound
            {
                PlayAt = AudioTime + Mathf.Max(0f, Plugin.HitSoundDelay.Value),
                Variant = HitSoundVariant.Break
            });
        }

        internal static void QueueHit(bool headshot, bool armorHit, bool fleshHit, bool lethal, bool wasAiming)
        {
            if (lethal || IsBreakShot())
                return;
            if (Plugin.HitSoundEnabled == null || !Plugin.HitSoundEnabled.Value)
                return;
            if (Plugin.ImpactCueEnabled != null && !Plugin.ImpactCueEnabled.Value)
                return;
            if (Plugin.HitSoundMuteScoped != null && Plugin.HitSoundMuteScoped.Value && wasAiming)
                return;

            if (!armorHit && !fleshHit)
                return;

            var variant = armorHit
                ? HitSoundVariant.Armor
                : headshot
                    ? HitSoundVariant.Head
                    : HitSoundVariant.Flesh;

            if (!IsVariantEnabled(variant))
                return;

            var delay = Plugin.HitSoundDelay != null ? Mathf.Max(0f, Plugin.HitSoundDelay.Value) : 0f;
            Pending.Add(new PendingSound
            {
                PlayAt = AudioTime + delay,
                Variant = variant
            });

            if (Pending.Count > 16)
                Pending.RemoveRange(0, Pending.Count - 16);
        }

        internal static void Preview(HitSoundVariant variant)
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
            if (_previewWhenReady)
            {
                var selection = _previewWhenReadySelection;
                if (!KillSoundManager.IsSharedSelectionLoading(selection))
                {
                    var variant = _previewWhenReadyVariant;
                    _previewWhenReady = false;
                    _previewWhenReadySelection = null;
                    Play(variant, true);
                }
            }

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

        private static void Play(HitSoundVariant variant, bool preview)
        {
            if (!EnsureSources())
            {
                Plugin.Log?.LogWarning("ImpactCue hit sound skipped because no AudioSource could be created.");
                return;
            }

            if (!preview)
            {
                if (Plugin.HitSoundEnabled == null || !Plugin.HitSoundEnabled.Value)
                    return;
                if (Plugin.ImpactCueEnabled != null && !Plugin.ImpactCueEnabled.Value)
                    return;

                if (!IsVariantEnabled(variant))
                    return;

                var minInterval = Plugin.HitSoundMinInterval != null
                    ? Mathf.Max(0f, Plugin.HitSoundMinInterval.Value)
                    : 0.025f;
                if (AudioTime - _lastPlayedAt < minInterval)
                    return;
            }

            var presetName = GetPresetName(variant);
            var clip = KillSoundManager.GetSharedClip(presetName, ToKillVariant(variant));
            if (clip == null)
            {
                if (KillSoundManager.IsSharedSelectionLoading(presetName))
                {
                    if (preview)
                    {
                        _previewWhenReady = true;
                        _previewWhenReadySelection = (presetName ?? string.Empty).Trim();
                        _previewWhenReadyVariant = variant;
                    }
                    return;
                }

                Plugin.Log?.LogWarning("ImpactCue hit sound clip could not be created for preset '" + presetName + "'.");
                return;
            }

            var master = Plugin.HitSoundMasterVolume != null
                ? Mathf.Clamp01(Plugin.HitSoundMasterVolume.Value)
                : 0.65f;
            var eventVolume = GetEventVolume(variant);

            var pitch = Plugin.HitSoundPitch != null ? Plugin.HitSoundPitch.Value : 1f;
            if (variant == HitSoundVariant.Flesh && Plugin.HitSoundBodyPitchOffset != null)
                pitch += Plugin.HitSoundBodyPitchOffset.Value;
            else if ((variant is HitSoundVariant.Armor or HitSoundVariant.Break) && Plugin.HitSoundArmorPitchOffset != null)
                pitch += Plugin.HitSoundArmorPitchOffset.Value;
            else if (variant == HitSoundVariant.Head && Plugin.HitSoundHeadPitchOffset != null)
                pitch += Plugin.HitSoundHeadPitchOffset.Value;

            var random = Plugin.HitSoundPitchVariation != null
                ? Mathf.Max(0f, Plugin.HitSoundPitchVariation.Value)
                : 0f;
            if (random > 0.0001f)
                pitch += (float)((PitchRandom.NextDouble() * 2.0 - 1.0) * random);

            var volume = Mathf.Clamp01(master * eventVolume);
            var pan = Plugin.HitSoundStereoPan != null
                ? Mathf.Clamp(Plugin.HitSoundStereoPan.Value, -1f, 1f)
                : 0f;
            var source = preview ? _previewSource : _runtimeSource;

            if (!TryPlay(source, clip, volume, pitch, pan, preview))
            {
                RecoverSource(preview);
                source = preview ? _previewSource : _runtimeSource;
                if (!TryPlay(source, clip, volume, pitch, pan, preview))
                {
                    Plugin.Log?.LogError("ImpactCue hit sound playback failed after recreating the AudioSource.");
                    return;
                }
            }

            if (!preview)
                _lastPlayedAt = AudioTime;

            if (Plugin.IsDebugLoggingEnabled)
            {
                Plugin.Log?.LogInfo(
                    "ImpactCue hit sound played: variant=" + variant +
                    ", preset='" + presetName +
                    "', preview=" + preview +
                    ", volume=" + volume.ToString("0.00") +
                    ", pitch=" + Mathf.Clamp(pitch, 0.50f, 1.75f).ToString("0.00"));
            }
        }

        private static bool IsVariantEnabled(HitSoundVariant variant)
        {
            switch (variant)
            {
                case HitSoundVariant.Break:
                    return Plugin.BreakSound.Value;
                case HitSoundVariant.Armor:
                    return Plugin.HitSoundArmorEnabled == null || Plugin.HitSoundArmorEnabled.Value;
                case HitSoundVariant.Head:
                    return Plugin.HitSoundHeadEnabled == null || Plugin.HitSoundHeadEnabled.Value;
                default:
                    return Plugin.HitSoundBodyEnabled == null || Plugin.HitSoundBodyEnabled.Value;
            }
        }

        private static float GetEventVolume(HitSoundVariant variant)
        {
            switch (variant)
            {
                case HitSoundVariant.Break:
                case HitSoundVariant.Armor:
                    return Plugin.HitSoundArmorVolume != null
                        ? Mathf.Clamp01(Plugin.HitSoundArmorVolume.Value)
                        : 0.64f;
                case HitSoundVariant.Head:
                    return Plugin.HitSoundHeadVolume != null
                        ? Mathf.Clamp01(Plugin.HitSoundHeadVolume.Value)
                        : 0.72f;
                default:
                    return Plugin.HitSoundBodyVolume != null
                        ? Mathf.Clamp01(Plugin.HitSoundBodyVolume.Value)
                        : 0.52f;
            }
        }

        private static string GetPresetName(HitSoundVariant variant)
        {
            switch (variant)
            {
                case HitSoundVariant.Break:
                    return Plugin.BreakPreset.Value;
                case HitSoundVariant.Armor:
                    return Plugin.HitSoundArmorPresetEntry != null
                        ? Plugin.HitSoundArmorPresetEntry.Value
                        : "Pulse Strike";
                case HitSoundVariant.Head:
                    return Plugin.HitSoundHeadPresetEntry != null
                        ? Plugin.HitSoundHeadPresetEntry.Value
                        : "Sharp Confirm";
                default:
                    return Plugin.HitSoundBodyPresetEntry != null
                        ? Plugin.HitSoundBodyPresetEntry.Value
                        : "Bright Pop";
            }
        }

        private static KillSoundVariant ToKillVariant(HitSoundVariant variant)
        {
            return variant == HitSoundVariant.Head
                ? KillSoundVariant.Headshot
                : KillSoundVariant.Normal;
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
                Plugin.Log?.LogWarning("ImpactCue hit sound playback exception: " + ex.Message);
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
                Plugin.Log?.LogWarning("ImpactCue could not create a hit-sound AudioSource: " + ex.Message);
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
    }
}
