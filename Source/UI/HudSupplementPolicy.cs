using System;
using System.Collections.Generic;

namespace Dizzlow.ImpactCue
{
    internal static class HudSupplementPolicy
    {
        internal static bool IsResourceLow(float current, float maximum, float thresholdPercent)
        {
            if (!IsFinite(current) || !IsFinite(maximum) || maximum <= 0f || !IsFinite(thresholdPercent))
                return false;
            return Math.Max(0f, current) / maximum * 100f <= Math.Max(1f, Math.Min(100f, thresholdPercent));
        }

        internal static int ResourcePercentage(float current, float maximum)
        {
            if (!IsFinite(current) || !IsFinite(maximum) || maximum <= 0f)
                return 0;
            return (int)Math.Round(Math.Max(0d, Math.Min(100d, (double)current / maximum * 100d)));
        }

        internal static int SelectMagazines(IReadOnlyList<MagazineHudRecord> records,
            List<MagazineHudRecord> visible, bool hideEmpty, int maximumVisible)
        {
            visible.Clear();
            if (records == null)
                return 0;
            maximumVisible = Math.Max(1, Math.Min(12, maximumVisible));
            var eligibleCount = 0;
            for (var i = 0; i < records.Count; i++)
            {
                var record = records[i];
                if (hideEmpty && record.Ammo <= 0)
                    continue;
                eligibleCount++;
                if (visible.Count < maximumVisible)
                    visible.Add(record);
            }
            return eligibleCount;
        }

        private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
