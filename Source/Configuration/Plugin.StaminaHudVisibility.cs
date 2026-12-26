using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        internal static bool ShouldRenderStaminaHud(bool editing, bool previewing)
        {
            if (StaminaHudEnabled == null || !StaminaHudEnabled.Value)
                return false;

            if (editing || previewing)
                return true;

            if (StaminaHudOnlyWhenConsumed == null || !StaminaHudOnlyWhenConsumed.Value)
                return true;

            var data = HudTelemetryRuntime.Snapshot;
            if (data == null || !data.Valid)
                return false;

            var maximum = Mathf.Max(0f, data.StaminaMaximum);
            if (maximum <= 0.01f)
                return false;

            var current = Mathf.Clamp(data.StaminaCurrent, 0f, maximum);
            var fullTolerance = Mathf.Max(0.05f, maximum * 0.001f);
            return current < maximum - fullTolerance;
        }
    }
}
