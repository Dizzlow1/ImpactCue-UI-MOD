namespace Dizzlow.ImpactCue;

internal static class TacticalPresetLayout
{
    internal static readonly string[] PresetNames = { "Default", "Tactical Glass", "Combat Strip" };

    internal static string Name(CompactHudPreset preset)
    {
        int index = (int)preset;
        return (uint)index < PresetNames.Length ? PresetNames[index] : PresetNames[0];
    }
}
