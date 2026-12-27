using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue;

public sealed partial class Plugin
{
    internal static ConfigEntry<KeyCode> HudToggleKey;
    internal static ConfigEntry<bool> ShowRaidKills;
    internal static ConfigEntry<bool> ShowShots;
    internal static ConfigEntry<bool> ShowBuffs;
    internal static ConfigEntry<bool> IncomingDirection;
    internal static ConfigEntry<float> StatsX;
    internal static ConfigEntry<float> StatsY;
    internal static ConfigEntry<float> StatsScale;
    internal static ConfigEntry<bool> DynamicMarker;
    internal static ConfigEntry<bool> FollowMuzzle;
    internal static ConfigEntry<bool> RequireLaser;
    internal static ConfigEntry<bool> SeparateHead;
    internal static ConfigEntry<MarkerStyleMode> HeadStyle;
    internal static ConfigEntry<bool> CustomShield;
    internal static ConfigEntry<bool> BreakSound;
    internal static ConfigEntry<string> BreakPreset;
    internal static ConfigEntry<bool> LatinVictims;
    internal static ConfigEntry<bool> TextFaction;
    internal static ConfigEntry<bool> ShowLevel;
    internal static ConfigEntry<bool> LevelIcons;
    internal static ConfigEntry<bool> ShowVictimArmor;
    internal static ConfigEntry<bool> ShowRound;
    internal static ConfigEntry<bool> RequireCompass;
    internal static ConfigEntry<bool> MatchNameColor;

    private void BindRaidOptions()
    {
        HudToggleKey = Config.Bind("01. General", "HUD Toggle Key", KeyCode.None,
            new ConfigDescription("Temporarily hide the HUD without changing your settings.", null, Ui(1002)));
        ShowRaidKills = Config.Bind("01. General", "Raid Kill Count", false,
            new ConfigDescription("Show your kills this raid.", null, Ui(884)));
        ShowShots = Config.Bind("01. General", "Shots Fired", false,
            new ConfigDescription("Count shots fired this raid.", null, Ui(883)));
        ShowBuffs = Config.Bind("01. General", "Active Buffs", false,
            new ConfigDescription("List active stimulant effects.", null, Ui(882)));
        IncomingDirection = Config.Bind("01. General", "Damage Direction", false,
            new ConfigDescription("Show the direction of incoming rounds for one second.", null, Ui(881)));
        StatsX = Config.Bind("01. General", "Raid Stats X", 0.035f,
            new ConfigDescription("Horizontal position of the raid counters.", new AcceptableValueRange<float>(0f, 1f), Ui(880)));
        StatsY = Config.Bind("01. General", "Raid Stats Y", 0.15f,
            new ConfigDescription("Vertical position of the raid counters.", new AcceptableValueRange<float>(0f, 1f), Ui(879)));
        StatsScale = Config.Bind("01. General", "Raid Stats Scale", 1f,
            new ConfigDescription("Size of the raid counters.", new AcceptableValueRange<float>(0.6f, 1.8f), Ui(878)));
        FollowMuzzle = Config.Bind("14. Crosshair", "Follow Muzzle", false,
            new ConfigDescription("Aim the crosshair along the barrel. Does not predict bullet drop.", null, Ui(799)));
        RequireLaser = Config.Bind("14. Crosshair", "Require Laser", false,
            new ConfigDescription("Use the fixed crosshair without an active laser. IR-tagged beams also need night vision.", null, Ui(798)));
        DynamicMarker = Config.Bind("02. Hit Marker", "Mark Impact Point", false,
            new ConfigDescription("Place hit markers at the point of impact. Use the fixed position when it cannot be projected.", null, Ui(877)));
        SeparateHead = Config.Bind("02. Hit Marker", "Separate Headshot Marker", false,
            new ConfigDescription("Use the headshot shape and color even on a kill.", null, Ui(876)));
        HeadStyle = Config.Bind("02. Hit Marker", "Headshot Shape", MarkerStyleMode.Corner,
            new ConfigDescription("Shape for headshots.", null, Ui(875)));
        CustomShield = Config.Bind("02. Hit Marker", "Custom Armor Icon", false,
            new ConfigDescription("Use armor.png for hits and armor-break.png at zero durability. Put both in FactionIcons.", null, Ui(874)));
        LatinVictims = Config.Bind("04. Kill Feed", "Romanize Victim Names", false,
            new ConfigDescription("Write Cyrillic names in Latin letters.", null, Ui(873)));
        TextFaction = Config.Bind("04. Kill Feed", "Faction Labels", false,
            new ConfigDescription("Replace faction icons with a label before the victim name.", null, Ui(872)));
        ShowLevel = Config.Bind("04. Kill Feed", "Victim Level", false,
            new ConfigDescription("Show the victim’s level beside their name.", null, Ui(871)));
        LevelIcons = Config.Bind("04. Kill Feed", "Level Icons", false,
            new ConfigDescription("Show Tarkov's level icon for the victim. Level PNGs in FactionIcons override it. If neither is available, use the usual faction or boss display.", null, Ui(870)));
        ShowVictimArmor = Config.Bind("04. Kill Feed", "Victim Armor Class", false,
            new ConfigDescription("Highest equipped body armor class at death.", null, Ui(869)));
        ShowRound = Config.Bind("04. Kill Feed", "Killing Round", false,
            new ConfigDescription("Show the ammo used for the final shot when known.", null, Ui(868)));
        RequireCompass = Config.Bind("15. Raid Compass", "Require Compass Item", false,
            new ConfigDescription("Show the compass only while carrying one. Works with the reveal key.", null, Ui(867)));
        MatchNameColor = Config.Bind("08.6 Custom Faction Icons", "Use Faction Name Colors", false,
            new ConfigDescription("Tint custom icons with faction colors when Preserve PNG Colors is off.", null, Ui(866)));
    }
}
