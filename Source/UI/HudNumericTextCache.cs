using System;
using System.Globalization;

namespace Dizzlow.ImpactCue
{
    internal static class HudNumericTextCache
    {
        private const int MaxMeterCacheValue = 1024;
        private const int MaxPlainCacheValue = 1023;
        private static readonly string[] MeterLabels = new string[MaxMeterCacheValue + 1];
        private static readonly string[] PlainNumbers = new string[MaxPlainCacheValue + 1];
        private static readonly string[] PaddedNumbers = new string[1000];
        private static readonly string[] HeadingLabels = new string[360];
        private static readonly string[] UpLabels = new string[257];
        private static readonly string[] DownLabels = new string[257];
        private static CultureInfo _culture = CultureInfo.CurrentCulture;

        private static void EnsureCulture()
        {
            var current = CultureInfo.CurrentCulture;
            if (object.Equals(_culture, current))
                return;
            _culture = current;
            ClearArrays();
        }

        internal static void ResetForRaidTransition()
        {
            _culture = CultureInfo.CurrentCulture;
            ClearArrays();
        }

        private static void ClearArrays()
        {
            Array.Clear(MeterLabels, 0, MeterLabels.Length);
            Array.Clear(PlainNumbers, 0, PlainNumbers.Length);
            Array.Clear(PaddedNumbers, 0, PaddedNumbers.Length);
            Array.Clear(HeadingLabels, 0, HeadingLabels.Length);
            Array.Clear(UpLabels, 0, UpLabels.Length);
            Array.Clear(DownLabels, 0, DownLabels.Length);
        }

        internal static string Meters(int meters)
        {
            if (meters < 0 || meters > MaxMeterCacheValue)
                return meters + "m";
            EnsureCulture();
            return MeterLabels[meters] ?? (MeterLabels[meters] = meters + "m");
        }

        internal static string Heading(int degrees)
        {
            if (degrees < 0 || degrees >= HeadingLabels.Length)
                return degrees.ToString("000");
            EnsureCulture();
            return HeadingLabels[degrees] ?? (HeadingLabels[degrees] = degrees.ToString("000"));
        }

        internal static string Plain(int value)
        {
            if (value < 0 || value > MaxPlainCacheValue)
                return value.ToString();
            EnsureCulture();
            return PlainNumbers[value] ?? (PlainNumbers[value] = value.ToString());
        }

        internal static string Ammo(int value, bool leadingZeros)
        {
            value = Math.Max(0, value);
            if (!leadingZeros || value >= 1000)
                return Plain(value);
            EnsureCulture();
            return PaddedNumbers[value] ?? (PaddedNumbers[value] = value.ToString("000"));
        }

        internal static string Vertical(int meters, int direction)
        {
            if (direction == 0)
                return string.Empty;
            if (meters < 0 || meters > 256)
                return (direction > 0 ? "▲ " : "▼ ") + meters + "m";
            EnsureCulture();
            var labels = direction > 0 ? UpLabels : DownLabels;
            return labels[meters] ?? (labels[meters] = (direction > 0 ? "▲ " : "▼ ") + meters + "m");
        }
    }
}
