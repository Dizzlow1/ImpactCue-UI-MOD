using System;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class LowAmmoWarningManager
    {
        private const int SampleRate = 44100;
        private const float PlaybackInterval = 0.045f;
        private const int MaxPendingWarnings = 32;

        private static GameObject _host;
        private static AudioSource _source;
        private static AudioClip _clip;
        private static object _ammoIdentity;
        private static object _weaponIdentity;
        private static int _lastMagazineAmmo = -1;
        private static int _lastLoadedAmmo = -1;
        private static int _pendingWarnings;
        private static float _nextPlaybackAt;

        internal static void Initialize(GameObject host)
        {
            _host = host;
            ResetObservation();
        }

        internal static void Update()
        {
            if (!IsFeatureActive() || !CanTrackGameplayAmmo())
            {
                ResetObservation();
                return;
            }

            if (Plugin.StatusLowAmmoWarningSoundEnabled == null || !Plugin.StatusLowAmmoWarningSoundEnabled.Value)
            {
                _pendingWarnings = 0;
                return;
            }

            if (_pendingWarnings <= 0 || Time.realtimeSinceStartup < _nextPlaybackAt)
                return;

            if (!EnsureSource() || !EnsureClip())
            {
                _pendingWarnings = 0;
                return;
            }

            var volume = Plugin.StatusLowAmmoWarningVolume != null
                ? Mathf.Clamp01(Plugin.StatusLowAmmoWarningVolume.Value)
                : 0.65f;

            try
            {
                _source.PlayOneShot(_clip, volume);
                _pendingWarnings--;
                _nextPlaybackAt = Time.realtimeSinceStartup + PlaybackInterval;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue low-ammo warning playback failed: " + ex.Message);
                _pendingWarnings = 0;
                RecoverSource();
            }
        }

        internal static void Observe(object weaponIdentity, object ammoIdentity, int currentMagazineAmmo, int capacity, int chamberAmmo)
        {
            if (!IsFeatureActive() || !CanTrackGameplayAmmo() ||
                weaponIdentity == null || ammoIdentity == null || capacity <= 0)
            {
                ResetObservation();
                return;
            }

            currentMagazineAmmo = Math.Max(0, currentMagazineAmmo);
            chamberAmmo = Math.Max(0, chamberAmmo);
            capacity = Math.Max(1, capacity);
            var currentLoadedAmmo = (int)Math.Min(int.MaxValue, (long)currentMagazineAmmo + chamberAmmo);

            if (!HudTelemetryRuntime.SameItem(_weaponIdentity, weaponIdentity) ||
                _ammoIdentity == null || !HudTelemetryRuntime.SameItem(_ammoIdentity, ammoIdentity))
            {
                _weaponIdentity = weaponIdentity;
                _ammoIdentity = ammoIdentity;
                _lastMagazineAmmo = currentMagazineAmmo;
                _lastLoadedAmmo = currentLoadedAmmo;
                _pendingWarnings = 0;
                return;
            }

            if (_lastMagazineAmmo < 0 || _lastLoadedAmmo < 0)
            {
                _lastMagazineAmmo = currentMagazineAmmo;
                _lastLoadedAmmo = currentLoadedAmmo;
                return;
            }

            var previousMagazineAmmo = _lastMagazineAmmo;
            var previousLoadedAmmo = _lastLoadedAmmo;
            _lastMagazineAmmo = currentMagazineAmmo;
            _lastLoadedAmmo = currentLoadedAmmo;

            if (currentLoadedAmmo >= previousLoadedAmmo)
            {
                if (currentLoadedAmmo > previousLoadedAmmo)
                    _pendingWarnings = 0;
                return;
            }

            if (Plugin.StatusLowAmmoWarningSoundEnabled == null || !Plugin.StatusLowAmmoWarningSoundEnabled.Value)
                return;

            var threshold = Plugin.StatusLowAmmoWarningThresholdPercent != null
                ? Mathf.Clamp(Plugin.StatusLowAmmoWarningThresholdPercent.Value, 1f, 100f)
                : 25f;

            var shotsFired = previousLoadedAmmo - currentLoadedAmmo;
            var magazineDecrease = Math.Max(0, previousMagazineAmmo - currentMagazineAmmo);
            var magazineFedShots = Math.Min(shotsFired, magazineDecrease);

            var shotsToInspect = Math.Min(magazineFedShots, MaxPendingWarnings);
            for (var shot = 0; shot < shotsToInspect; shot++)
            {
                var remaining = Math.Max(currentMagazineAmmo, previousMagazineAmmo - magazineFedShots + shot);
                if (LowAmmoWarningPolicy.IsBelowThreshold(remaining, capacity, threshold))
                    _pendingWarnings = Math.Min(MaxPendingWarnings, _pendingWarnings + 1);
            }

            var chamberOnlyShots = shotsFired - magazineFedShots;
            if (chamberOnlyShots > 0 && LowAmmoWarningPolicy.IsBelowThreshold(currentMagazineAmmo, capacity, threshold))
                _pendingWarnings = Math.Min(MaxPendingWarnings,
                    _pendingWarnings + Math.Min(MaxPendingWarnings, chamberOnlyShots));
        }

        internal static void ResetObservation()
        {
            _ammoIdentity = null;
            _weaponIdentity = null;
            _lastMagazineAmmo = -1;
            _lastLoadedAmmo = -1;
            _pendingWarnings = 0;
            _nextPlaybackAt = 0f;
        }

        internal static void Shutdown()
        {
            ResetObservation();

            if (_source != null)
            {
                try
                {
                    _source.Stop();
                    UnityEngine.Object.Destroy(_source);
                }
                catch
                {
                }
                _source = null;
            }

            if (_clip != null)
            {
                try { UnityEngine.Object.Destroy(_clip); } catch { }
                _clip = null;
            }

            _host = null;
        }

        private static bool IsFeatureActive()
        {
            return Plugin.ImpactCueEnabled != null && Plugin.ImpactCueEnabled.Value &&
                   Plugin.PlayerStatusHudEnabled != null && Plugin.PlayerStatusHudEnabled.Value &&
                   IsAmmoCountVisible() &&
                   Plugin.StatusLowAmmoWarningEnabled != null && Plugin.StatusLowAmmoWarningEnabled.Value;
        }

        private static bool IsAmmoCountVisible()
        {
            var preset = Plugin.PlayerStatusHudPreset != null
                ? Plugin.PlayerStatusHudPreset.Value
                : CompactHudPreset.Default;
            if (preset == CompactHudPreset.TacticalGlass)
            {
                var parts = Plugin.TacticalGlassParts;
                return parts == null || parts.Length == 0 || parts[0] == null ||
                       parts[0].Visible == null || parts[0].Visible.Value;
            }
            if (preset == CompactHudPreset.CombatStrip)
            {
                var parts = Plugin.StripParts;
                return parts != null && parts.Length > 2 && parts[2] != null &&
                       parts[2].Visible != null && parts[2].Visible.Value;
            }
            return Plugin.StatusShowAmmo != null && Plugin.StatusShowAmmo.Value;
        }

        private static bool CanTrackGameplayAmmo()
        {
            return HudTelemetryRuntime.CanRenderTacticalHudNow &&
                   !HudTelemetryRuntime.HudSuppressed &&
                   !FikaCompatibility.LocalPlayerDeadForHud &&
                   !StandaloneSettingsWindow.IsOpen &&
                   !StandaloneSettingsWindow.IsHudEditorPanelOpen &&
                   (Plugin.HudPositionEditMode == null || !Plugin.HudPositionEditMode.Value);
        }

        private static bool EnsureSource()
        {
            if (_source != null)
                return true;
            if (_host == null && Plugin.Instance != null)
                _host = Plugin.Instance.gameObject;
            if (_host == null)
                return false;

            try
            {
                _source = _host.AddComponent<AudioSource>();
                _source.enabled = true;
                _source.playOnAwake = false;
                _source.loop = false;
                _source.spatialBlend = 0f;
                _source.dopplerLevel = 0f;
                _source.priority = 0;
                _source.reverbZoneMix = 0f;
                _source.ignoreListenerPause = true;
                _source.bypassEffects = true;
                _source.bypassListenerEffects = true;
                _source.bypassReverbZones = true;
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue could not create the low-ammo warning AudioSource: " + ex.Message);
                _source = null;
                return false;
            }
        }

        private static bool EnsureClip()
        {
            if (_clip != null)
                return true;

            try
            {
                const float duration = 0.055f;
                var sampleCount = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
                var samples = new float[sampleCount];
                for (var i = 0; i < sampleCount; i++)
                {
                    var t = i / (float)SampleRate;
                    var attack = Mathf.Clamp01(t / 0.004f);
                    var decay = Mathf.Exp(-t * 42f);
                    var primary = Mathf.Sin(2f * Mathf.PI * 1320f * t);
                    var secondary = Mathf.Sin(2f * Mathf.PI * 1980f * t) * 0.32f;
                    samples[i] = (primary * 0.78f + secondary) * attack * decay * 0.72f;
                }

                _clip = AudioClip.Create("ImpactCue_LowAmmoWarning", sampleCount, 1, SampleRate, false);
                _clip.SetData(samples, 0);
                return true;
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue could not create the low-ammo warning clip: " + ex.Message);
                _clip = null;
                return false;
            }
        }

        private static void RecoverSource()
        {
            if (_source != null)
            {
                try { UnityEngine.Object.Destroy(_source); } catch { }
                _source = null;
            }
            EnsureSource();
        }
    }
}
