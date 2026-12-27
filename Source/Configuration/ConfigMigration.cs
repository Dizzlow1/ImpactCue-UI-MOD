using System;
using System.IO;
using SettingKeys = System.Collections.Generic.HashSet<(string Section, string Key)>;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        internal static string ReadUpgradeSnapshot(string path)
        {
            if (!File.Exists(path)) return string.Empty;
            var raw = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(raw)) return raw;
            const string header = "## Settings file was created by plugin " + PluginName + " v";
            if (raw.StartsWith(header, StringComparison.Ordinal))
            {
                var line = raw.AsSpan(header.Length);
                var end = line.IndexOfAny('\r', '\n');
                if (end >= 0) line = line[..end];
                if (Version.TryParse(line.Trim(), out var version) && version >= new Version(2, 0, 4))
                    return raw;
            }
            var backup = path + ".pre-spt5.bak";
            if (!File.Exists(backup)) File.Copy(path, backup);
            return raw;
        }

        internal static void NormalizeLegacyPresets(ConfigFile config, string raw)
        {
            using var reader = new StringReader(raw);
            var section = string.Empty;
            while (reader.ReadLine() is { } original)
            {
                var trimmed = original.Trim();
                if (trimmed.Length == 0 || trimmed[0] == '#') continue;
                if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
                {
                    section = trimmed.Substring(1, trimmed.Length - 2).Trim();
                    continue;
                }

                var equals = trimmed.IndexOf('=');
                if (equals <= 0)
                    continue;

                var key = trimmed.Substring(0, equals).Trim();
                var oldValue = trimmed.Substring(equals + 1).Trim();
                string newValue = null;

                if (string.Equals(section, "11. Kill Sound", StringComparison.Ordinal) &&
                    (string.Equals(key, "Preset", StringComparison.Ordinal) ||
                     string.Equals(key, "Normal Kill Preset", StringComparison.Ordinal) ||
                     string.Equals(key, "Headshot Kill Preset", StringComparison.Ordinal) ||
                     string.Equals(key, "Boss Kill Preset", StringComparison.Ordinal)))
                {
                    switch (oldValue)
                    {
                        case "CODStyle": newValue = "Heavy Confirm"; break;
                        case "ApexStyle": newValue = "Pulse Strike"; break;
                        case "ValorantStyle": newValue = "Sharp Confirm"; break;
                        case "FortniteStyle": newValue = "Bright Pop"; break;
                    }
                }
                else if (string.Equals(section, "12. Kill Effect", StringComparison.Ordinal) &&
                         string.Equals(key, "Effect Preset", StringComparison.Ordinal))
                {
                    switch (oldValue)
                    {
                        case "CODStyle": newValue = "CrossSnap"; break;
                        case "ApexStyle": newValue = "RadialBurst"; break;
                        case "ValorantStyle": newValue = "DiamondBurst"; break;
                        case "FortniteStyle": newValue = "StarBurst"; break;
                    }
                }
                else if (string.Equals(section, "07. Kill Feed Animation", StringComparison.Ordinal) &&
                         string.Equals(key, "Animation Preset", StringComparison.Ordinal))
                {
                    switch (oldValue)
                    {
                        case "Clean": newValue = "None"; break;
                        case "SlidePulse": newValue = "Slide"; break;
                        case "Lift": newValue = "Slide"; break;
                        case "Snap": newValue = "ImpactStamp"; break;
                        case "ReverseSlide": newValue = "Slide"; break;
                        case "Drop": newValue = "ImpactStamp"; break;
                        case "Shock": newValue = "ImpactStamp"; break;
                        case "Stagger": newValue = "SlideType"; break;
                        case "DigitalScan": newValue = "ScrambleResolve"; break;
                        case "SegmentPop": newValue = "ImpactStamp"; break;
                        case "MechanicalTick": newValue = "KeyboardBurst"; break;
                        case "DirectionalSplit": newValue = "SlideType"; break;
                        case "CharacterCascade": newValue = "Typewriter"; break;
                    }
                }

                if (newValue == null)
                    continue;

                var definition = new ConfigDefinition(section, key);
                if (config.ContainsKey(definition))
                    config[definition].SetSerializedValue(newValue);
                else if (key == "Preset" && section == "11. Kill Sound")
                    config.Bind(section, key, newValue, new ConfigDescription("Legacy preset", null,
                        new ConfigurationManagerAttributes { Browsable = false, StandaloneBrowsable = false })).Value = newValue;
            }
        }

        private static SettingKeys ReadSettingKeys(string config)
        {
            var keys = new SettingKeys();
            var section = string.Empty;
            using var reader = new StringReader(config ?? string.Empty);
            while (reader.ReadLine() is { } row)
            {
                var line = row.AsSpan().Trim();
                if (line.IsEmpty || line[0] == '#') continue;
                if (line[0] == '[' && line[^1] == ']')
                {
                    section = line[1..^1].Trim().ToString();
                    continue;
                }
                int equals = line.IndexOf('=');
                if (equals > 0) keys.Add((section, line[..equals].Trim().ToString()));
            }
            return keys;
        }

        private void MigrateLegacy<T>(SettingKeys keys, string oldSection, string oldKey, string newSection, string newKey, ConfigEntry<T> target)
        {
            if (keys.Contains((newSection, newKey)) || !keys.Contains((oldSection, oldKey)))
                return;

            var legacy = Config.Bind(oldSection, oldKey, target.Value,
                new ConfigDescription("Legacy ImpactCue setting retained only for automatic migration.", null,
                    new ConfigurationManagerAttributes { Browsable = false, StandaloneBrowsable = false }));
            target.Value = legacy.Value;
        }

        private static void MigrateBuiltInFactionFileName(ConfigEntry<string> entry, CustomFactionIconKind kind)
        {
            if (entry != null && CustomFactionIconManager.IsLegacyBuiltInSelection(kind, entry.Value))
                entry.Value = string.Empty;
        }

        private void MigrateLegacyConfig(string raw)
        {
            var keys = ReadSettingKeys(raw);
            var fresh = keys.Count == 0;
            NormalizeLegacyPresets(Config, raw);

            var customFactionDefaultMigration = Config.Bind("99. Internal", "Custom Faction Default Selection V1 Applied", fresh,
                new ConfigDescription("Internal ImpactCue migration flag.", null,
                    new ConfigurationManagerAttributes { Browsable = false, StandaloneBrowsable = false }));
            if (!customFactionDefaultMigration.Value)
            {
                if (CustomFactionIconsEnabled != null && !CustomFactionIconsEnabled.Value &&
                    string.Equals(CustomPmcIconFile?.Value, "pmc.png", StringComparison.OrdinalIgnoreCase) &&
                    CustomFactionIconManager.IsLegacyBuiltInSelection(CustomFactionIconKind.PMC, CustomPmcIconFile?.Value) &&
                    string.IsNullOrEmpty(CustomUsecIconFile?.Value) &&
                    string.IsNullOrEmpty(CustomBearIconFile?.Value) &&
                    string.Equals(CustomScavIconFile?.Value, "scav.png", StringComparison.OrdinalIgnoreCase) &&
                    CustomFactionIconManager.IsLegacyBuiltInSelection(CustomFactionIconKind.Scav, CustomScavIconFile?.Value) &&
                    string.Equals(CustomGuardIconFile?.Value, "guard.png", StringComparison.OrdinalIgnoreCase) &&
                    CustomFactionIconManager.IsLegacyBuiltInSelection(CustomFactionIconKind.Guard, CustomGuardIconFile?.Value) &&
                    string.Equals(CustomBossIconFile?.Value, "boss.png", StringComparison.OrdinalIgnoreCase) &&
                    CustomFactionIconManager.IsLegacyBuiltInSelection(CustomFactionIconKind.Boss, CustomBossIconFile?.Value))
                {
                    CustomPmcIconFile.Value = string.Empty;
                    CustomUsecIconFile.Value = string.Empty;
                    CustomBearIconFile.Value = string.Empty;
                    CustomScavIconFile.Value = string.Empty;
                    CustomGuardIconFile.Value = string.Empty;
                    CustomBossIconFile.Value = string.Empty;
                }
                customFactionDefaultMigration.Value = true;
            }

            var legacyFactionSelectionsV2 = Config.Bind("99. Internal", "Custom Faction Default Selection V2 Applied", fresh,
                new ConfigDescription("Internal ImpactCue migration flag.", null,
                    new ConfigurationManagerAttributes { Browsable = false, StandaloneBrowsable = false }));
            if (!legacyFactionSelectionsV2.Value)
            {
                if (string.Equals(CustomPmcIconFile?.Value, "pmc.png", StringComparison.OrdinalIgnoreCase) &&
                    CustomFactionIconManager.IsLegacyBuiltInSelection(CustomFactionIconKind.PMC, CustomPmcIconFile?.Value) &&
                    string.IsNullOrEmpty(CustomUsecIconFile?.Value) &&
                    string.IsNullOrEmpty(CustomBearIconFile?.Value) &&
                    string.Equals(CustomScavIconFile?.Value, "scav.png", StringComparison.OrdinalIgnoreCase) &&
                    CustomFactionIconManager.IsLegacyBuiltInSelection(CustomFactionIconKind.Scav, CustomScavIconFile?.Value) &&
                    string.Equals(CustomGuardIconFile?.Value, "guard.png", StringComparison.OrdinalIgnoreCase) &&
                    CustomFactionIconManager.IsLegacyBuiltInSelection(CustomFactionIconKind.Guard, CustomGuardIconFile?.Value) &&
                    string.Equals(CustomBossIconFile?.Value, "boss.png", StringComparison.OrdinalIgnoreCase) &&
                    CustomFactionIconManager.IsLegacyBuiltInSelection(CustomFactionIconKind.Boss, CustomBossIconFile?.Value))
                {
                    CustomPmcIconFile.Value = string.Empty;
                    CustomUsecIconFile.Value = string.Empty;
                    CustomBearIconFile.Value = string.Empty;
                    CustomScavIconFile.Value = string.Empty;
                    CustomGuardIconFile.Value = string.Empty;
                    CustomBossIconFile.Value = string.Empty;
                }
                legacyFactionSelectionsV2.Value = true;
            }

            var legacyFactionSelectionsV3 = Config.Bind("99. Internal", "Custom Faction Default Selection V3 Applied", fresh,
                new ConfigDescription("Internal ImpactCue migration flag.", null,
                    new ConfigurationManagerAttributes { Browsable = false, StandaloneBrowsable = false }));
            if (!legacyFactionSelectionsV3.Value)
            {
                MigrateBuiltInFactionFileName(CustomPmcIconFile, CustomFactionIconKind.PMC);
                MigrateBuiltInFactionFileName(CustomUsecIconFile, CustomFactionIconKind.USEC);
                MigrateBuiltInFactionFileName(CustomBearIconFile, CustomFactionIconKind.BEAR);
                MigrateBuiltInFactionFileName(CustomScavIconFile, CustomFactionIconKind.Scav);
                MigrateBuiltInFactionFileName(CustomGuardIconFile, CustomFactionIconKind.Guard);
                MigrateBuiltInFactionFileName(CustomBossIconFile, CustomFactionIconKind.Boss);
                legacyFactionSelectionsV3.Value = true;
            }

            MigrateLegacy(keys, "Hit Marker", "Enabled", "02. Hit Marker", "Hit Marker Enabled", EnableHitMarker);
            MigrateLegacy(keys, "Hit Marker", "Show While Aiming / Scoped", "02. Hit Marker", "Show Hit Marker While Scoped", ShowHitMarkerWhileAiming);
            MigrateLegacy(keys, "Hit Marker", "Show Floating Damage", "03. Floating Damage", "Floating Damage Enabled", ShowDamageNumber);
            MigrateLegacy(keys, "Hit Marker", "Marker Duration", "02. Hit Marker", "Duration", HitDuration);
            MigrateLegacy(keys, "Hit Marker", "Marker Scale", "02. Hit Marker", "Size", MarkerScale);
            MigrateLegacy(keys, "Hit Marker Position", "Position X", "09. HUD Position", "Hit Marker X", HitMarkerX);
            MigrateLegacy(keys, "Hit Marker Position", "Position Y", "09. HUD Position", "Hit Marker Y", HitMarkerY);
            MigrateLegacy(keys, "06. HUD Position", "Hit Marker X", "09. HUD Position", "Hit Marker X", HitMarkerX);
            MigrateLegacy(keys, "06. HUD Position", "Hit Marker Y", "09. HUD Position", "Hit Marker Y", HitMarkerY);

            var armorHitIconPositionMigration = Config.Bind("99. Internal", "Armor Hit Icon Lower Position V2 Applied", fresh,
                new ConfigDescription("Internal ImpactCue migration flag.", null,
                    new ConfigurationManagerAttributes { Browsable = false, StandaloneBrowsable = false }));
            if (!armorHitIconPositionMigration.Value) armorHitIconPositionMigration.Value = true;

            var raidLocationBannerLowerDefaultMigration = Config.Bind("99. Internal", "Raid Location Banner Lower Default V1 Applied", fresh,
                new ConfigDescription("Internal ImpactCue migration flag.", null,
                    new ConfigurationManagerAttributes { Browsable = false, StandaloneBrowsable = false }));
            if (!raidLocationBannerLowerDefaultMigration.Value) raidLocationBannerLowerDefaultMigration.Value = true;

            MigrateLegacy(keys, "Floating Damage", "Duration", "03. Floating Damage", "Duration", DamageFloatDuration);
            MigrateLegacy(keys, "Floating Damage", "Rise", "03. Floating Damage", "Float Distance", DamageFloatRise);
            MigrateLegacy(keys, "Floating Damage", "Scale", "03. Floating Damage", "Font Size", DamageScale);
            MigrateLegacy(keys, "03. Floating Damage", "Minimum Separation", "03. Floating Damage", "Minimum Damage Separation", DamageMinimumSeparation);
            MigrateLegacy(keys, "Floating Damage Position", "Position X", "09. HUD Position", "Floating Damage X", DamageAnchorX);
            MigrateLegacy(keys, "Floating Damage Position", "Position Y", "09. HUD Position", "Floating Damage Y", DamageAnchorY);
            MigrateLegacy(keys, "06. HUD Position", "Floating Damage X", "09. HUD Position", "Floating Damage X", DamageAnchorX);
            MigrateLegacy(keys, "06. HUD Position", "Floating Damage Y", "09. HUD Position", "Floating Damage Y", DamageAnchorY);

            MigrateLegacy(keys, "Kill Feed", "Enabled", "04. Kill Feed", "Kill Feed Enabled", EnableKillFeed);
            MigrateLegacy(keys, "Kill Feed", "Own Kills Only", "04. Kill Feed", "Own Kills Only", OwnKillsOnly);
            MigrateLegacy(keys, "Kill Feed", "Duration", "04. Kill Feed", "Display Duration", FeedDuration);
            MigrateLegacy(keys, "Kill Feed", "Max Entries", "04. Kill Feed", "Max Entries", MaxFeedEntries);
            MigrateLegacy(keys, "Kill Feed", "Scale", "04. Kill Feed", "Font / UI Size", FeedScale);
            MigrateLegacy(keys, "04. Kill Feed", "Entry Spacing", "05. Kill Feed Layout", "Kill Feed Entry Spacing", FeedEntrySpacing);
            MigrateLegacy(keys, "04. Kill Feed", "Animation Preset", "07. Kill Feed Animation", "Animation Preset", FeedAnimationPreset);
            MigrateLegacy(keys, "04. Kill Feed", "Animation Speed", "07. Kill Feed Animation", "Animation Speed", FeedAnimationSpeed);
            MigrateLegacy(keys, "04. Kill Feed", "Victim Pulse Strength", "07. Kill Feed Animation", "Victim Pulse Strength", VictimPulseStrength);
            MigrateLegacy(keys, "04. Kill Feed", "Victim Pulse Count", "07. Kill Feed Animation", "Victim Pulse Count", VictimPulseCount);

            if (!keys.Contains(("07. Kill Feed Animation", "Victim Pulse Strength"))
                && keys.Contains(("04. Kill Feed", "Victim Pulse Strength"))
                && Math.Abs(VictimPulseStrength.Value - 0.55f) < 0.001f)
                VictimPulseStrength.Value = 0.75f;

            if (!keys.Contains(("03. Floating Damage", "Minimum Damage Separation"))
                && keys.Contains(("03. Floating Damage", "Minimum Separation"))
                && Math.Abs(DamageMinimumSeparation.Value - 6f) < 0.001f)
                DamageMinimumSeparation.Value = 18f;

            if (keys.Contains(("08. Kill Feed Elements", "Show Weapon Name")))
            {
                MigrateLegacy(keys, "08. Kill Feed Elements", "Show Weapon Name", "08.5 Weapon Icons", "Show Weapon Name", ShowWeaponName);
            }
            else
            {
                MigrateLegacy(keys, "Kill Feed", "Show Weapon Category Icon", "08.5 Weapon Icons", "Show Weapon Name", ShowWeaponName);
                MigrateLegacy(keys, "05. Kill Feed Elements", "Show Weapon Icon", "08.5 Weapon Icons", "Show Weapon Name", ShowWeaponName);
                MigrateLegacy(keys, "05. Kill Feed Elements", "Show Weapon Name", "08.5 Weapon Icons", "Show Weapon Name", ShowWeaponName);
            }
            MigrateLegacy(keys, "05. Kill Feed Elements", "Show Killer Name", "08. Kill Feed Elements", "Show Killer Name", ShowKillerName);
            MigrateLegacy(keys, "05. Kill Feed Elements", "Show Victim Name", "08. Kill Feed Elements", "Show Victim Name", ShowVictimName);
            MigrateLegacy(keys, "Kill Feed", "Show Distance", "08. Kill Feed Elements", "Show Distance", ShowDistance);
            MigrateLegacy(keys, "05. Kill Feed Elements", "Show Distance", "08. Kill Feed Elements", "Show Distance", ShowDistance);
            MigrateLegacy(keys, "05. Kill Feed Elements", "Show Headshot Marker", "08. Kill Feed Elements", "Show Headshot Marker", ShowFeedHeadshotMarker);

            MigrateLegacy(keys, "Kill Feed Position", "Position X", "09. HUD Position", "Custom Kill Feed X", FeedAnchorX);
            MigrateLegacy(keys, "Kill Feed Position", "Position Y", "09. HUD Position", "Custom Kill Feed Y", FeedAnchorY);
            MigrateLegacy(keys, "06. HUD Position", "Kill Feed X", "09. HUD Position", "Custom Kill Feed X", FeedAnchorX);
            MigrateLegacy(keys, "06. HUD Position", "Kill Feed Y", "09. HUD Position", "Custom Kill Feed Y", FeedAnchorY);
            MigrateLegacy(keys, "06. HUD Position", "Center Snap", "09. HUD Position", "Center Snap", HudCenterSnap);
            MigrateLegacy(keys, "06. HUD Position", "Center Snap Distance", "09. HUD Position", "Center Snap Distance", HudSnapDistance);

            MigrateLegacy(keys, "Colors", "Hit Marker", "02. Hit Marker", "Color", HitMarkerColor);
            MigrateLegacy(keys, "Colors", "Floating Damage", "03. Floating Damage", "Color", DamageColor);
            MigrateLegacy(keys, "Colors", "Killer Name", "04. Kill Feed", "Killer Name Color", KillerNameColor);
            MigrateLegacy(keys, "Colors", "Victim Name", "04. Kill Feed", "Victim Name Color", VictimNameColor);
            MigrateLegacy(keys, "Colors", "Distance", "04. Kill Feed", "Distance Color", DistanceColor);
            MigrateLegacy(keys, "Colors", "Weapon Icon", "04. Kill Feed", "Weapon Name Color", WeaponNameColor);
            MigrateLegacy(keys, "04. Kill Feed", "Weapon Icon Color", "04. Kill Feed", "Weapon Name Color", WeaponNameColor);
            MigrateLegacy(keys, "Colors", "Headshot Marker", "04. Kill Feed", "Headshot Marker Color", HeadshotColor);
            MigrateLegacy(keys, "HUD Position Editor", "HUD Position Edit Mode", "01. General", "HUD Position Edit Mode", HudPositionEditMode);
            MigrateLegacy(keys, "08. Advanced", "Maximum Damage Numbers", "10. Advanced", "Maximum Damage Numbers", MaxActiveDamageNumbers);
            MigrateLegacy(keys, "08. Advanced", "Debug Logging", "10. Advanced", "Debug Logging", DebugLogging);

            MigrateLegacy(keys, "11. Kill Sound", "Preset", "11. Kill Sound", "Normal Kill Preset", KillSoundNormalPresetEntry);
            MigrateLegacy(keys, "11. Kill Sound", "Preset", "11. Kill Sound", "Headshot Kill Preset", KillSoundHeadshotPresetEntry);
            MigrateLegacy(keys, "11. Kill Sound", "Preset", "11. Kill Sound", "Boss Kill Preset", KillSoundBossPresetEntry);
            MigrateLegacy(keys, "11. Kill Sound", "Headshot Variant Enabled", "11. Kill Sound", "Headshot Kill Sound Enabled", KillSoundHeadshotEnabled);
            MigrateLegacy(keys, "11. Kill Sound", "Boss Variant Enabled", "11. Kill Sound", "Boss Kill Sound Enabled", KillSoundBossEnabled);
            MigrateLegacy(keys, "11. Kill Sound", "Headshot Volume", "11. Kill Sound", "Headshot Kill Volume", KillSoundHeadshotVolume);

            MigrateLegacy(keys, "13. Player Status HUD", "Player Status HUD Enabled", "13. Compact HUD", "Compact HUD Enabled", PlayerStatusHudEnabled);
            MigrateLegacy(keys, "13. Player Status HUD", "Scale", "13. Compact HUD", "Scale", PlayerStatusHudScale);
            MigrateLegacy(keys, "13. Player Status HUD", "Opacity", "13. Compact HUD", "Opacity", PlayerStatusHudOpacity);
            MigrateLegacy(keys, "13. Player Status HUD", "Show Maximum Health", "13. Compact HUD", "Show Maximum Health", StatusShowMaxHealth);
            MigrateLegacy(keys, "13. Player Status HUD", "Show Weight", "13. Compact HUD", "Show Weight", StatusShowWeight);
            MigrateLegacy(keys, "13. Player Status HUD", "Show Hydration", "13. Compact HUD", "Show Hydration", StatusShowHydration);
            MigrateLegacy(keys, "13. Player Status HUD", "Show Energy", "13. Compact HUD", "Show Energy", StatusShowEnergy);
            MigrateLegacy(keys, "13. Compact HUD", "Show Reserve Ammo", "13. Compact HUD", "Show Magazine Capacity", WeaponShowMagazineCapacity);
            MigrateLegacy(keys, "14. Weapon HUD", "Show Reserve Ammo", "13. Compact HUD", "Show Magazine Capacity", WeaponShowMagazineCapacity);
            MigrateLegacy(keys, "14. Weapon HUD", "Show Ammo Type", "13. Compact HUD", "Show Ammo Type", WeaponShowAmmoType);
            MigrateLegacy(keys, "14. Weapon HUD", "Include Chambered Round", "13. Compact HUD", "Include Chambered Round", WeaponShowChamberAmmo);
            MigrateLegacy(keys, "14. Weapon HUD", "Leading Zeros", "13. Compact HUD", "Ammo Leading Zeros", WeaponUseLeadingZeros);

            var compactHudColorMigration = Config.Bind("99. Internal", "Compact HUD Color Defaults V2 Applied", fresh,
                new ConfigDescription("Internal ImpactCue migration flag.", null,
                    new ConfigurationManagerAttributes { Browsable = false, StandaloneBrowsable = false }));
            if (!compactHudColorMigration.Value) compactHudColorMigration.Value = true;

            var hadOldFeedX = keys.Contains(("06. HUD Position", "Kill Feed X")) || keys.Contains(("Kill Feed Position", "Position X"));
            var hadOldFeedY = keys.Contains(("06. HUD Position", "Kill Feed Y")) || keys.Contains(("Kill Feed Position", "Position Y"));
            if ((hadOldFeedX || hadOldFeedY) && !keys.Contains(("05. Kill Feed Layout", "Kill Feed Anchor")))
            {
                var oldLooksDefault = Math.Abs(FeedAnchorX.Value - 0.985f) < 0.002f && Math.Abs(FeedAnchorY.Value - 0.045f) < 0.002f;
                if (oldLooksDefault)
                {
                    FeedAnchorPreset.Value = KillFeedAnchorPreset.TopCenter;
                    FeedOffsetX.Value = 0f;
                    FeedOffsetY.Value = 32f;
                }
                else
                {
                    FeedAnchorPreset.Value = KillFeedAnchorPreset.Custom;
                    FeedAnchorY.Value = Mathf.Clamp01(FeedAnchorY.Value + 32f / 1080f);
                }
            }
        }
    }
}
