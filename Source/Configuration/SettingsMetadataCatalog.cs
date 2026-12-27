using System;

namespace Dizzlow.ImpactCue
{
    internal enum SettingsMajorCategoryId
    {
        Favorites = -2,
        None = -1,
        General = 0,
        Combat = 1,
        KillFeed = 2,
        Audio = 3,
        TacticalHud = 4,
        Advanced = 5,
        Developer = 6,
        Equipment = 7,
        Crosshair = 8,
        Compass = 9,
        Raid = 10
    }

    internal sealed class StandaloneSettingLayoutMetadata
    {
        internal SettingsMajorCategoryId MajorCategory;
        internal string SubcategoryId;
        internal string CategoryKey;
        internal string CompactLabelKey;
        internal string CompactFallback;
        internal int SubcategoryOrder;
        internal bool DefaultAdvanced;
    }

    internal sealed class StandaloneSettingMetadata
    {
        internal SettingsMajorCategoryId MajorCategoryId;
        internal string MajorCategoryLabel;
        internal string SubcategoryId;
        internal string SubcategoryLabel;
        internal string Category;
        internal int SubcategoryOrder;
        internal string Name;
        internal string Description;
        internal int Order;
        internal bool Browsable;
        internal bool Advanced;
        internal bool Beta;
        internal Action<BepInEx.Configuration.ConfigEntryBase> CustomDrawer;
    }

    internal static class SettingsMetadataCatalog
    {
        private static StandaloneSettingLayoutMetadata M(
            SettingsMajorCategoryId major,
            string id,
            string categoryKey,
            string compactFallback,
            int order,
            bool advanced = false)
        {
            return new StandaloneSettingLayoutMetadata
            {
                MajorCategory = MenuSections.Route(major, id),
                SubcategoryId = id,
                CategoryKey = categoryKey,
                CompactLabelKey = "settings.subcategory." + id,
                CompactFallback = compactFallback,
                SubcategoryOrder = order,
                DefaultAdvanced = advanced
            };
        }

        internal static StandaloneSettingLayoutMetadata Resolve(string section, string key)
        {
            section = section ?? string.Empty;
            key = key ?? string.Empty;

            switch (section)
            {
                case "01. General":
                    return ResolveGeneral(key);
                case "02. Hit Marker":
                    return ResolveHitMarker(key);
                case "03. Floating Damage":
                    return M(SettingsMajorCategoryId.Combat, "floating_damage", "03. Floating Damage", "Damage", 20);
                case "04. Kill Feed":
                    return M(SettingsMajorCategoryId.KillFeed, "kill_feed", "04. Kill Feed", "Kill Feed", 10);
                case "05. Kill Feed Layout":
                    return M(SettingsMajorCategoryId.KillFeed, "kill_feed_layout", "05. Kill Feed Layout", "Kill Feed Layout", 20);
                case "06. Kill Feed Safe Area":
                    return M(SettingsMajorCategoryId.KillFeed, "kill_feed_safe_area", "06. Kill Feed Safe Area", "Kill Feed Safe Area", 30);
                case "07. Kill Feed Animation":
                    return M(SettingsMajorCategoryId.KillFeed, "kill_feed_animation", "07. Kill Feed Animation", "Kill Feed Animation", 40);
                case "08. Kill Feed Elements":
                    return M(SettingsMajorCategoryId.KillFeed, "kill_feed_elements", "08. Kill Feed Elements", "Kill Feed Elements", 50);
                case "08.5 Weapon Icons":
                    return M(SettingsMajorCategoryId.KillFeed, "weapon_icons", "08.5 Weapon Icons", "Weapon Icons", 55);
                case "08.6 Custom Faction Icons":
                    return M(SettingsMajorCategoryId.KillFeed, "custom_faction_icons", "08.6 Custom Faction Icons", "Custom Faction Icons", 56);
                case "09. HUD Position":
                    return M(SettingsMajorCategoryId.General, "hud_position", "09. HUD Position", "HUD Position", 20);
                case "11. Hit Sound":
                    return M(SettingsMajorCategoryId.Audio, "hit_sound", "11. Hit Sound", "Hit Sound", 10);
                case "11. Kill Sound":
                    return M(SettingsMajorCategoryId.Audio, "kill_sound", "11. Kill Sound", "Kill Sound", 20);
                case "12. Kill Effect":
                    return M(SettingsMajorCategoryId.Combat, "kill_effect", "12. Kill Effect", "Kill Effect", 40);
                case "13. Compact HUD":
                    return ResolveCompactHud(key);
                case "13.4 Default HUD":
                    return M(SettingsMajorCategoryId.TacticalHud, "default_hud", "13.4 Default HUD", "Default HUD", 62);
                case "13.4 Tactical Glass":
                    return M(SettingsMajorCategoryId.TacticalHud, "tactical_glass", "13.4 Tactical Glass", "Tactical Glass", 64);
                case "13.5 Current Weapon":
                    return M(SettingsMajorCategoryId.TacticalHud, "current_weapon", "13.5 Current Weapon", "Current Weapon", 60);
                case "13.6 Combat Strip":
                    return M(SettingsMajorCategoryId.TacticalHud, "combat_strip", "13.6 Combat Strip", "Combat Strip", 65);
                case "13.7 Stamina HUD":
                    return M(SettingsMajorCategoryId.TacticalHud, "stamina_hud", "13.7 Stamina HUD", "Stamina HUD", 70);
                case "13.8 Vanilla HUD":
                    return M(SettingsMajorCategoryId.TacticalHud, "vanilla_hud", "13.8 Vanilla HUD", "Vanilla HUD", 80);
                case "13.9 Magazine HUD":
                    return M(SettingsMajorCategoryId.TacticalHud, "magazine_hud", "13.9 Magazine HUD", "Magazine HUD", 90);
                case "13.10 Armor Zones":
                    return M(SettingsMajorCategoryId.TacticalHud, "armor_zones", "13.10 Armor Zones", "Armor Condition", 95);
                case "14. Crosshair":
                    return ResolveCrosshair(key);
                case "15. Raid Compass":
                    return ResolveCompass(key);
                case "16. Raid Start":
                    return M(SettingsMajorCategoryId.TacticalHud, "raid_start_location", "16. Raid Start", "Location Info", 260);
                case "17. BTR Passenger HUD":
                    return M(SettingsMajorCategoryId.TacticalHud, "btr_passenger_hud", "17. BTR Passenger HUD", "BTR Passenger HUD", 270);
                case "10. Advanced":
                    return ResolveAdvanced(key);
                case "00. Internal UI":
                case "99. Internal":
                    return M(SettingsMajorCategoryId.Advanced, "internal", section, "Internal", 990, true);
                default:
                    return M(SettingsMajorCategoryId.Advanced, "other:" + section, section, "Other", 900);
            }
        }

        private static StandaloneSettingLayoutMetadata ResolveGeneral(string key)
        {
            if (key is "Raid Kill Count" or "Shots Fired" or "Active Buffs" or "Raid Stats X" or "Raid Stats Y" or "Raid Stats Scale")
                return M(SettingsMajorCategoryId.Raid, "raid_stats", "01. General", "Raid counters", 10);
            if (key == "Damage Direction")
                return M(SettingsMajorCategoryId.Combat, "damage_direction", "01. General", "Incoming fire", 45);
            if (key.StartsWith("HUD Text Outline") || key.StartsWith("HUD Image Outline"))
                return M(SettingsMajorCategoryId.General, "outline", "01. General", "Outlines", 30);
            return M(SettingsMajorCategoryId.General, "general", "01. General", "General", 10);
        }

        private static StandaloneSettingLayoutMetadata ResolveAdvanced(string key)
        {
            switch (key)
            {
                case "Maximum Damage Numbers":
                    return M(SettingsMajorCategoryId.Combat, "floating_damage", "03. Floating Damage", "Damage", 20, true);
                case "UI Animation FPS Independent":
                    return M(SettingsMajorCategoryId.General, "general", "01. General", "General", 10, true);
                case "Developer Tools":
                case "Debug Logging":
                case "Dump Runtime Audit":
                    return M(SettingsMajorCategoryId.Advanced, "developer_tools", "10. Developer Tools", "Developer Tools", 10, true);
                default:
                    return M(SettingsMajorCategoryId.Advanced, "advanced", "10. Advanced", "Advanced", 20);
            }
        }

        private static StandaloneSettingLayoutMetadata ResolveHitMarker(string key)
        {
            switch (key)
            {
                case "Armor Blocked Icon Color":
                case "Armor Hit Icon Color":
                case "Armor Hit Icon Duration":
                case "Custom Armor Icon":
                case "Armor Hit Icon Enabled":
                case "Armor Hit Icon Motion Strength":
                case "Armor Hit Icon Offset X":
                case "Armor Hit Icon Offset Y":
                case "Armor Hit Icon Opacity":
                case "Armor Hit Icon Size":
                case "Armor Hit Icon Sustain Window":
                case "Blocked Armor Icon Enabled":
                case "Penetrated Armor Icon Enabled":
                    return M(SettingsMajorCategoryId.Combat, "armor_hit_icon", "02.1 Armor Hit Icon", "Armor Hit Icon", 15);

                default:
                    return M(SettingsMajorCategoryId.Combat, "hit_marker", "02. Hit Marker", "Hit Marker", 10);
            }
        }

        private static StandaloneSettingLayoutMetadata HealthLayout()
        {
            return new StandaloneSettingLayoutMetadata
            {
                MajorCategory = SettingsMajorCategoryId.TacticalHud,
                SubcategoryId = "health",
                CategoryKey = "13. Compact HUD",
                CompactLabelKey = "hud.health.label",
                CompactFallback = "Health",
                SubcategoryOrder = 22,
                DefaultAdvanced = false
            };
        }

        private static StandaloneSettingLayoutMetadata BreathBarLayout()
        {
            return new StandaloneSettingLayoutMetadata
            {
                MajorCategory = SettingsMajorCategoryId.TacticalHud,
                SubcategoryId = "breath_bar",
                CategoryKey = "13. Compact HUD",
                CompactLabelKey = "hud.hold_breath.label",
                CompactFallback = "Breath Bar",
                SubcategoryOrder = 25,
                DefaultAdvanced = false
            };
        }

        private static StandaloneSettingLayoutMetadata ResolveCompactHud(string key)
        {
            switch (key)
            {
                case "Compact HUD Enabled":
                case "Scale":
                case "Opacity":
                    return M(SettingsMajorCategoryId.TacticalHud, "hud_general", "13.1 Compact HUD - General", "HUD General", 10);

                case "Reset Individual Element Layout":
                    return M(SettingsMajorCategoryId.TacticalHud, "hud_general", "13.1 Compact HUD - General", "HUD General", 10);

                case "Show Energy":
                case "Show Hydration":
                case "Show Weight":
                case "Show Ammo":
                case "Low Ammo Warning":
                case "Low Ammo Threshold (%)":
                case "Low Ammo Warning Sound":
                case "Low Ammo Warning Volume":
                case "Low Ammo Warning Color":
                case "Show Fire Mode":
                case "Show Grenade":
                case "Show Weapon Name":
                    return M(SettingsMajorCategoryId.TacticalHud, "hud_elements", "13.2 Compact HUD - Elements", "HUD Elements", 20);

                case "Show Health":
                case "Show Health Bar":
                case "Show Health Logo":
                case "Show Health Value":
                case "Show Only When Health Is Reduced":
                case "Show Maximum Health":
                case "Low Health Threshold":
                case "Health Line Color":
                case "Health Icon Color":
                    return HealthLayout();

                case "Show Hold Breath":
                case "Single Icon Mode":
                case "Show Only When Holding Breath":
                case "Show Breath Label":
                case "Show Breath Bar":
                case "Show Breath Number":
                case "Breath Color":
                case "Low Breath Warning":
                case "Low Breath Threshold (%)":
                case "Low Breath Color":
                    return BreathBarLayout();

                case "Warning Color":
                case "Hydration Color":
                case "Energy Color":
                case "Low Hydration Color":
                case "Low Energy Color":
                    return M(SettingsMajorCategoryId.TacticalHud, "hud_appearance", "13.3 Compact HUD - Appearance", "HUD Appearance", 30);

                default:
                    return M(SettingsMajorCategoryId.TacticalHud, "hud_advanced", "13.9 Compact HUD - Advanced", "HUD Advanced", 90, true);
            }
        }

        private static StandaloneSettingLayoutMetadata ResolveCrosshair(string key)
        {
            switch (key)
            {
                case "Follow Muzzle":
                case "Require Laser":
                case "Crosshair Enabled":
                case "Preset":
                case "Show While ADS":
                case "Show While Scoped":
                case "Preview Crosshair":
                    return M(SettingsMajorCategoryId.TacticalHud, "crosshair_general", "14.1 Crosshair - General", "Crosshair - General", 110);

                case "Color":
                case "Opacity":
                case "Scale":
                case "Rotation":
                case "Outline":
                case "Outline Opacity":
                case "Enemy Color Change":
                case "Enemy Hover Color":
                    return M(SettingsMajorCategoryId.TacticalHud, "crosshair_appearance", "14.2 Crosshair - Appearance", "Crosshair - Appearance", 120);

                case "Custom Thickness":
                case "Custom Gap":
                case "Custom Center Dot":
                case "Save Custom Preset":
                case "Load Custom Preset":
                    return M(SettingsMajorCategoryId.TacticalHud, "crosshair_custom", "14.3 Crosshair - Custom", "Crosshair - Shape", 130);

                case "Screen X Offset":
                case "Screen Y Offset":
                case "Reset Crosshair":
                    return M(SettingsMajorCategoryId.TacticalHud, "crosshair_general", "14.1 Crosshair - General", "Crosshair - General", 110);

                default:
                    return M(SettingsMajorCategoryId.TacticalHud, "crosshair_internal", "14. Crosshair", "Crosshair", 199);
            }
        }

        private static StandaloneSettingLayoutMetadata ResolveCompass(string key)
        {
            switch (key)
            {
                case "Raid Compass Enabled":
                case "Key Reveal Enabled":
                case "Reveal Key":
                case "Hold to Show":
                case "Reveal Duration":
                case "Style":
                case "Auto Flip Vertical Layout":
                case "Manual Info Side":
                case "Focus Frame Style":
                case "Scale":
                case "Opacity":
                case "Width":
                case "Heading Span":
                    return M(SettingsMajorCategoryId.TacticalHud, "compass_general", "15.1 Raid Compass - General", "Compass General", 210);

                case "Show Extracts":
                case "Show Transits":
                case "Show Quest Objectives":
                case "Show Airdrops":
                case "Show BTR":
                case "Show Armored Train":
                case "Show Marker Distance":
                case "Show Marker Names":
                case "Quest Marker Name Size":
                case "Extract Marker Name Size":
                case "Transit Marker Name Size":
                case "Maximum Visible Markers":
                    return M(SettingsMajorCategoryId.TacticalHud, "compass_markers", "15.2 Raid Compass - Markers", "Compass Markers", 220);

                case "Compass Color":
                case "Extract Color":
                case "Transit Color":
                case "Quest Color":
                    return M(SettingsMajorCategoryId.TacticalHud, "compass_appearance", "15.3 Raid Compass - Appearance", "Compass Appearance", 230);

                case "Arc Focus Angle":
                case "Arc Marker Spacing":
                case "Arc Lane Spacing":
                    return M(SettingsMajorCategoryId.TacticalHud, "compass_arc", "15.4 Raid Compass - Arc", "Compass Arc", 240);

                case "Focus Rail Focus Angle":
                case "Focus Rail Length":
                case "Focus Rail Marker Spacing":
                case "Focus Rail Show Distance":
                case "Focus Rail Show Focus Name":
                case "Focus Rail Show Vertical Delta":
                case "Focus Rail Stack Nearby Markers":
                case "Focus Rail Show Edge Indicators":
                    return M(SettingsMajorCategoryId.TacticalHud, "compass_focus_rail", "15.5 Raid Compass - Focus Rail", "Compass Focus Rail", 250);

                default:
                    return M(SettingsMajorCategoryId.TacticalHud, "compass_general", "15.1 Raid Compass - General", "Compass General", 210, true);
            }
        }

        internal static string GetMajorCategoryLabel(SettingsMajorCategoryId id)
        {
            return id switch
            {
                SettingsMajorCategoryId.General => LocalizationManager.GetUiText("settings.major.general", "HUD & controls"),
                SettingsMajorCategoryId.TacticalHud => LocalizationManager.GetUiText("settings.major.tactical_hud", "Health & ammo"),
                SettingsMajorCategoryId.Equipment => LocalizationManager.GetUiText("settings.major.equipment", "Equipment"),
                SettingsMajorCategoryId.Crosshair => LocalizationManager.GetUiText("settings.major.crosshair", "Crosshair"),
                SettingsMajorCategoryId.Combat => LocalizationManager.GetUiText("settings.major.combat", "Hit & damage"),
                SettingsMajorCategoryId.KillFeed => LocalizationManager.GetUiText("settings.major.kill_feed", "Kill feed"),
                SettingsMajorCategoryId.Audio => LocalizationManager.GetUiText("settings.major.audio", "Sound"),
                SettingsMajorCategoryId.Compass => LocalizationManager.GetUiText("settings.major.compass", "Compass"),
                SettingsMajorCategoryId.Raid => LocalizationManager.GetUiText("settings.major.raid", "Raid info"),
                SettingsMajorCategoryId.Advanced => LocalizationManager.GetUiText("settings.major.advanced", "Advanced"),
                SettingsMajorCategoryId.Favorites => LocalizationManager.GetUiText("settings.major.favorites", "Favorites"),
                SettingsMajorCategoryId.Developer => "DEV",
                _ => string.Empty
            };
        }
    }
}
