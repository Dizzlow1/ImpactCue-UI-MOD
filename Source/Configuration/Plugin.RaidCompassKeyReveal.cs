using KeyboardShortcut = BepInEx.Unity.IL2CPP.Configuration.KeyboardShortcut;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        private static float _raidCompassRevealUntil = float.NegativeInfinity;
        private static bool _raidCompassHoldActive;
        private static KeyCode _cachedCompassRevealKey = KeyCode.None;
        private static KeyboardShortcut _cachedCompassRevealShortcut;

        private void UpdateRaidCompassKeyReveal()
        {
            if (RaidCompassEnabled == null || !RaidCompassEnabled.Value ||
                CompassKeyRevealEnabled == null || !CompassKeyRevealEnabled.Value)
            {
                _raidCompassRevealUntil = float.NegativeInfinity;
                _raidCompassHoldActive = false;
                return;
            }

            var key = CompassRevealKey != null ? CompassRevealKey.Value : KeyCode.None;
            if (key == KeyCode.None)
            {
                _raidCompassRevealUntil = float.NegativeInfinity;
                _raidCompassHoldActive = false;
                return;
            }

            if (StandaloneSettingsWindow.IsOpen)
            {
                _raidCompassHoldActive = false;
                return;
            }

            if (key != _cachedCompassRevealKey)
            {
                _cachedCompassRevealKey = key;
                _cachedCompassRevealShortcut = new KeyboardShortcut(key);
            }

            if (CompassHoldToShow != null && CompassHoldToShow.Value)
            {
                _raidCompassRevealUntil = float.NegativeInfinity;
                _raidCompassHoldActive = _cachedCompassRevealShortcut.IsPressed();
                return;
            }

            _raidCompassHoldActive = false;
            if (!_cachedCompassRevealShortcut.IsDown())
                return;

            var duration = CompassRevealDuration != null ? CompassRevealDuration.Value : 3.0f;
            duration = Mathf.Clamp(duration, 0.5f, 30.0f);
            _raidCompassRevealUntil = Time.unscaledTime + duration;
        }

        internal static bool ShouldRenderRaidCompass(bool editing, bool previewing)
        {
            if (RaidCompassEnabled == null || !RaidCompassEnabled.Value)
                return false;

            if (editing || previewing)
                return true;
            if (RequireCompass.Value && !HudTelemetryRuntime.HasCompass)
                return false;

            if (CompassKeyRevealEnabled == null || !CompassKeyRevealEnabled.Value)
                return true;

            var key = CompassRevealKey != null ? CompassRevealKey.Value : KeyCode.None;
            if (key == KeyCode.None)
                return true;

            if (CompassHoldToShow != null && CompassHoldToShow.Value)
                return _raidCompassHoldActive;

            return Time.unscaledTime < _raidCompassRevealUntil;
        }
    }
}
