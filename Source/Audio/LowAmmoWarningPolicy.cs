using System;

namespace Dizzlow.ImpactCue
{
    internal static class LowAmmoWarningPolicy
    {
        internal static bool IsBelowThreshold(int magazineAmmo, int capacity, float thresholdPercent)
        {
            if (capacity <= 0)
                return false;

            var threshold = Math.Max(1f, Math.Min(100f, thresholdPercent));
            return Math.Max(0, magazineAmmo) * 100f / capacity < threshold;
        }
    }
}
