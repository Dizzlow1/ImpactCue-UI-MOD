using System;
using System.Globalization;

namespace Dizzlow.ImpactCue;

internal static class ClassicMenuValues
{
    internal readonly struct AmmoExample
    {
        internal readonly int InMagazine;
        internal readonly string Count, Reserve, Compact, Suffix;

        internal AmmoExample(int flags)
        {
            InMagazine = (flags & 1) != 0 ? 3 : 27;
            var shown = InMagazine + ((flags & 2) != 0 ? 1 : 0);
            var padding = (flags & 4) != 0 ? "000" : "0";
            Count = shown.ToString(padding, CultureInfo.InvariantCulture);
            Reserve = ((flags & 8) != 0 ? 100 : 30).ToString(padding, CultureInfo.InvariantCulture);
            Suffix = "/ " + Reserve;
            Compact = Count + " " + Suffix;
        }
    }

    private static readonly AmmoExample[] Examples = MakeAmmoExamples();

    private static AmmoExample[] MakeAmmoExamples()
    {
        var result = new AmmoExample[16];
        for (int i = 0; i < result.Length; i++) result[i] = new AmmoExample(i);
        return result;
    }

    internal static AmmoExample Example(bool gallery, bool low, bool chamber, bool zeros, bool carried) =>
        Examples[gallery ? 0 : (low ? 1 : 0) | (chamber ? 2 : 0) | (zeros ? 4 : 0) | (carried ? 8 : 0)];

    internal static string Percent(float fraction) =>
        Math.Round((double)fraction * 100, 3).ToString("0.###", CultureInfo.InvariantCulture) + "%";

    internal static float ToFraction(float percent) => percent / 100f;

    internal static int SearchRows(float availableHeight, int count) =>
        Math.Clamp((int)Math.Floor((availableHeight - 8f) / 52f), 0, count);

    internal static int FirstRow(int first, int selected, int visible, int count)
    {
        if (visible < 1 || count <= visible) return 0;
        if (selected < first) first = selected;
        else if (selected >= first + visible) first = selected - visible + 1;
        return Math.Clamp(first, 0, count - visible);
    }
}
