using System;
using static Dizzlow.ImpactCue.SettingsTopic;

namespace Dizzlow.ImpactCue;

internal enum SettingsTopic
{
    Main, Layout, Colors, Warnings, Behavior, Timing, Headshots, Armor, Identity, Reset
}

internal static class SettingsTopics
{
    internal static SettingsTopic For(string tab, string key)
    {
        if (string.IsNullOrEmpty(key)) return Main;
        switch (tab)
        {
            case "general":
                return key is "UI Animation FPS Independent" or "HUD Click To Settings" or "Patch Notes" ? Behavior : Main;
            case "hud_position":
                if (key.StartsWith("Reset ", StringComparison.Ordinal)) return Reset;
                return Axis(key) ? Layout : Main;
            case "hit_marker":
                if (key.Contains("Headshot")) return Headshots;
                return key is "Kill Color" or "Use Kill Color" ? Colors : Main;
            case "armor_hit_icon":
                return Axis(key) || key.Contains("Size") || key.Contains("Opacity") ? Layout :
                    key.Contains("Duration") || key.Contains("Motion") || key.Contains("Sustain") ? Timing : Main;
            case "floating_damage":
                return key.Contains("Combine") || key.Contains("Damage Offset") || key.Contains("Overlap") ||
                       key.Contains("Spread") || key.Contains("Separation") || key == "Maximum Damage Numbers" ? Behavior : Main;
            case "kill_effect":
                if (Axis(key) || key == "Follow Hit Marker Position") return Layout;
                return key.Contains("Flash") || key.Contains("Glow") || key.EndsWith(" Accent", StringComparison.Ordinal) ? Behavior : Main;
            case "kill_feed":
                if (key.Contains("Color") || key.StartsWith("Row Background", StringComparison.Ordinal)) return Colors;
                return key.StartsWith("Victim ", StringComparison.Ordinal) ||
                    key is "Romanize Victim Names" or "Faction Labels" or "Level Icons" or "Killing Round" ? Identity : Main;
            case "kill_feed_elements":
                if (key.Contains("Boss")) return Behavior;
                return key.StartsWith("Own Kill Logo", StringComparison.Ordinal) ? Identity : Main;
            case "hit_sound":
            case "kill_sound":
                if (key.Contains("Pitch") || key is "Stereo Pan" or "Playback Delay" or "Minimum Interval" or "Mute While Scoped")
                    return Timing;
                if (key.Contains("Armor")) return Armor;
                return key.Contains("Head") || key.Contains("Boss") ? Headshots : Main;
            case "stamina_hud":
            case "magazine_hud":
            case "breath_bar":
            case "health":
            case "armor_zones":
            case "raid_start_location":
            case "btr_passenger_hud":
                if (key.StartsWith("Low ", StringComparison.Ordinal)) return Warnings;
                if (key.EndsWith(" Color", StringComparison.Ordinal) || key == "Color") return Colors;
                return Axis(key) || key.EndsWith("Scale", StringComparison.Ordinal) ||
                    key.EndsWith("Opacity", StringComparison.Ordinal) || key.Contains("Layout") ||
                    key is "Maximum Visible Magazines" or "Magazine Columns" ? Layout : Main;
            case "compass_markers":
                return key.Contains("Size") || key.Contains("Color") ? Colors : Main;
            default:
                return Main;
        }
    }

    private static bool Axis(string key) =>
        key.EndsWith(" X", StringComparison.Ordinal) || key.EndsWith(" Y", StringComparison.Ordinal);
}
