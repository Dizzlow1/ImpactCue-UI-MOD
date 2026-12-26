using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class HudScaleLimits
    {
        internal const float KillFeedOverallMin = 0.55f;
        internal const float KillFeedOverallMax = 3.00f;
        internal const float KillFeedElementMin = 0.50f;
        internal const float KillFeedElementMax = 3.00f;

        internal const float TacticalOverallMin = 0.60f;
        internal const float TacticalOverallMax = 3.00f;
        internal const float TacticalElementMin = 0.50f;
        internal const float TacticalElementMax = 3.00f;

        internal const float CurrentWeaponMin = 0.50f;
        internal const float CurrentWeaponMax = 3.00f;

        internal const float WeaponIconHeightMin = 8.00f;
        internal const float WeaponIconHeightMax = 60.00f;
        internal const float FactionIconSizeMin = 10.00f;
        internal const float FactionIconSizeMax = 84.00f;

        internal static float Clamp(float value, float minimum, float maximum, float fallback = 1.00f)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return fallback;
            return Mathf.Clamp(value, minimum, maximum);
        }
    }
}
