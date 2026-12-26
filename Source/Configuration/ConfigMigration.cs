using System;
using System.IO;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {

        private string NormalizeLegacyPresetNamesAndReadConfigSnapshot()
        {
            try
            {
                if (!File.Exists(Config.ConfigFilePath))
                    return string.Empty;

                var lines = File.ReadAllLines(Config.ConfigFilePath);
                var section = string.Empty;
                var changed = false;

                for (var i = 0; i < lines.Length; i++)
                {
                    var original = lines[i] ?? string.Empty;
                    var trimmed = original.Trim();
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

                    var leadingLength = original.Length - original.TrimStart().Length;
                    var leading = leadingLength > 0 ? original.Substring(0, leadingLength) : string.Empty;
                    lines[i] = leading + key + " = " + newValue;
                    changed = true;
                }

                if (changed)
                    File.WriteAllLines(Config.ConfigFilePath, lines);

                return string.Join(Environment.NewLine, lines);
            }
            catch (Exception ex)
            {
                Logger.LogWarning("ImpactCue could not normalize legacy preset names: " + ex.Message);
                return ReadConfigSnapshot();
            }
        }

        private string ReadConfigSnapshot()
        {
            try
            {
                return File.Exists(Config.ConfigFilePath) ? File.ReadAllText(Config.ConfigFilePath) : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static bool ContainsSetting(string raw, string section, string key)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            var currentSection = string.Empty;
            var lines = raw.Replace("\r", string.Empty).Split('\n');
            foreach (var rawLine in lines)
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#"))
                    continue;

                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    currentSection = line.Substring(1, line.Length - 2).Trim();
                    continue;
                }

                if (!string.Equals(currentSection, section, StringComparison.Ordinal))
                    continue;

                var equals = line.IndexOf('=');
                if (equals <= 0)
                    continue;

                var foundKey = line.Substring(0, equals).Trim();
                if (string.Equals(foundKey, key, StringComparison.Ordinal))
                    return true;
            }

            return false;
        }

        private void MigrateLegacy<T>(string raw, string oldSection, string oldKey, string newSection, string newKey, ConfigEntry<T> target)
        {
            if (ContainsSetting(raw, newSection, newKey) || !ContainsSetting(raw, oldSection, oldKey))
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
            if (string.IsNullOrWhiteSpace(raw))
                return;

            var customFactionDefaultMigration = Config.Bind("99. Internal", "Custom Faction Default Selection V1 Applied", false,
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

            var legacyFactionSelectionsV2 = Config.Bind("99. Internal", "Custom Faction Default Selection V2 Applied", false,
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

            var legacyFactionSelectionsV3 = Config.Bind("99. Internal", "Custom Faction Default Selection V3 Applied", false,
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

            MigrateLegacy(raw, "Hit Marker", "Enabled", "02. Hit Marker", "Hit Marker Enabled", EnableHitMarker);
            MigrateLegacy(raw, "Hit Marker", "Show While Aiming / Scoped", "02. Hit Marker", "Show Hit Marker While Scoped", ShowHitMarkerWhileAiming);
            MigrateLegacy(raw, "Hit Marker", "Show Floating Damage", "03. Floating Damage", "Floating Damage Enabled", ShowDamageNumber);
            MigrateLegacy(raw, "Hit Marker", "Marker Duration", "02. Hit Marker", "Duration", HitDuration);
            MigrateLegacy(raw, "Hit Marker", "Marker Scale", "02. Hit Marker", "Size", MarkerScale);
            MigrateLegacy(raw, "Hit Marker Position", "Position X", "09. HUD Position", "Hit Marker X", HitMarkerX);
            MigrateLegacy(raw, "Hit Marker Position", "Position Y", "09. HUD Position", "Hit Marker Y", HitMarkerY);
            MigrateLegacy(raw, "06. HUD Position", "Hit Marker X", "09. HUD Position", "Hit Marker X", HitMarkerX);
            MigrateLegacy(raw, "06. HUD Position", "Hit Marker Y", "09. HUD Position", "Hit Marker Y", HitMarkerY);

            if (!ContainsSetting(raw, "02. Hit Marker", "Armor Hit Icon Motion Strength"))
            {
                if (ArmorHitIconOpacity != null && Math.Abs(ArmorHitIconOpacity.Value - 0.95f) < 0.001f)
                    ArmorHitIconOpacity.Value = 0.84f;
                if (ArmorHitIconDuration != null && Math.Abs(ArmorHitIconDuration.Value - 0.20f) < 0.001f)
                    ArmorHitIconDuration.Value = 0.16f;
                if (ArmorHitIconOffsetY != null && Math.Abs(ArmorHitIconOffsetY.Value - 30f) < 0.001f)
                    ArmorHitIconOffsetY.Value = 6f;
            }

            var armorHitIconPositionMigration = Config.Bind("99. Internal", "Armor Hit Icon Lower Position V2 Applied", false,
                new ConfigDescription("Internal ImpactCue migration flag.", null,
                    new ConfigurationManagerAttributes { Browsable = false, StandaloneBrowsable = false }));
            if (!armorHitIconPositionMigration.Value)
            {
                if (ArmorHitIconOffsetY != null && Math.Abs(ArmorHitIconOffsetY.Value - 6f) < 0.001f)
                    ArmorHitIconOffsetY.Value = 12f;
                armorHitIconPositionMigration.Value = true;
            }

            var raidLocationBannerLowerDefaultMigration = Config.Bind("99. Internal", "Raid Location Banner Lower Default V1 Applied", false,
                new ConfigDescription("Internal ImpactCue migration flag.", null,
                    new ConfigurationManagerAttributes { Browsable = false, StandaloneBrowsable = false }));
            if (!raidLocationBannerLowerDefaultMigration.Value)
            {
                if (RaidLocationBannerY != null && Math.Abs(RaidLocationBannerY.Value - 0.013f) < 0.0005f)
                    RaidLocationBannerY.Value = 0.050f;
                raidLocationBannerLowerDefaultMigration.Value = true;
            }

            MigrateLegacy(raw, "Floating Damage", "Duration", "03. Floating Damage", "Duration", DamageFloatDuration);
            MigrateLegacy(raw, "Floating Damage", "Rise", "03. Floating Damage", "Float Distance", DamageFloatRise);
            MigrateLegacy(raw, "Floating Damage", "Scale", "03. Floating Damage", "Font Size", DamageScale);
            MigrateLegacy(raw, "03. Floating Damage", "Minimum Separation", "03. Floating Damage", "Minimum Damage Separation", DamageMinimumSeparation);
            MigrateLegacy(raw, "Floating Damage Position", "Position X", "09. HUD Position", "Floating Damage X", DamageAnchorX);
            MigrateLegacy(raw, "Floating Damage Position", "Position Y", "09. HUD Position", "Floating Damage Y", DamageAnchorY);
            MigrateLegacy(raw, "06. HUD Position", "Floating Damage X", "09. HUD Position", "Floating Damage X", DamageAnchorX);
            MigrateLegacy(raw, "06. HUD Position", "Floating Damage Y", "09. HUD Position", "Floating Damage Y", DamageAnchorY);

            MigrateLegacy(raw, "Kill Feed", "Enabled", "04. Kill Feed", "Kill Feed Enabled", EnableKillFeed);
            MigrateLegacy(raw, "Kill Feed", "Own Kills Only", "04. Kill Feed", "Own Kills Only", OwnKillsOnly);
            MigrateLegacy(raw, "Kill Feed", "Duration", "04. Kill Feed", "Display Duration", FeedDuration);
            MigrateLegacy(raw, "Kill Feed", "Max Entries", "04. Kill Feed", "Max Entries", MaxFeedEntries);
            MigrateLegacy(raw, "Kill Feed", "Scale", "04. Kill Feed", "Font / UI Size", FeedScale);
            MigrateLegacy(raw, "04. Kill Feed", "Entry Spacing", "05. Kill Feed Layout", "Kill Feed Entry Spacing", FeedEntrySpacing);
            MigrateLegacy(raw, "04. Kill Feed", "Animation Preset", "07. Kill Feed Animation", "Animation Preset", FeedAnimationPreset);
            MigrateLegacy(raw, "04. Kill Feed", "Animation Speed", "07. Kill Feed Animation", "Animation Speed", FeedAnimationSpeed);
            MigrateLegacy(raw, "04. Kill Feed", "Victim Pulse Strength", "07. Kill Feed Animation", "Victim Pulse Strength", VictimPulseStrength);
            MigrateLegacy(raw, "04. Kill Feed", "Victim Pulse Count", "07. Kill Feed Animation", "Victim Pulse Count", VictimPulseCount);

            if (!ContainsSetting(raw, "07. Kill Feed Animation", "Victim Pulse Strength")
                && ContainsSetting(raw, "04. Kill Feed", "Victim Pulse Strength")
                && Math.Abs(VictimPulseStrength.Value - 0.55f) < 0.001f)
                VictimPulseStrength.Value = 0.75f;

            if (!ContainsSetting(raw, "03. Floating Damage", "Minimum Damage Separation")
                && ContainsSetting(raw, "03. Floating Damage", "Minimum Separation")
                && Math.Abs(DamageMinimumSeparation.Value - 6f) < 0.001f)
                DamageMinimumSeparation.Value = 18f;

            if (ContainsSetting(raw, "08. Kill Feed Elements", "Show Weapon Name"))
            {
                MigrateLegacy(raw, "08. Kill Feed Elements", "Show Weapon Name", "08.5 Weapon Icons", "Show Weapon Name", ShowWeaponName);
            }
            else
            {
                MigrateLegacy(raw, "Kill Feed", "Show Weapon Category Icon", "08.5 Weapon Icons", "Show Weapon Name", ShowWeaponName);
                MigrateLegacy(raw, "05. Kill Feed Elements", "Show Weapon Icon", "08.5 Weapon Icons", "Show Weapon Name", ShowWeaponName);
                MigrateLegacy(raw, "05. Kill Feed Elements", "Show Weapon Name", "08.5 Weapon Icons", "Show Weapon Name", ShowWeaponName);
            }
            MigrateLegacy(raw, "05. Kill Feed Elements", "Show Killer Name", "08. Kill Feed Elements", "Show Killer Name", ShowKillerName);
            MigrateLegacy(raw, "05. Kill Feed Elements", "Show Victim Name", "08. Kill Feed Elements", "Show Victim Name", ShowVictimName);
            MigrateLegacy(raw, "Kill Feed", "Show Distance", "08. Kill Feed Elements", "Show Distance", ShowDistance);
            MigrateLegacy(raw, "05. Kill Feed Elements", "Show Distance", "08. Kill Feed Elements", "Show Distance", ShowDistance);
            MigrateLegacy(raw, "05. Kill Feed Elements", "Show Headshot Marker", "08. Kill Feed Elements", "Show Headshot Marker", ShowFeedHeadshotMarker);

            MigrateLegacy(raw, "Kill Feed Position", "Position X", "09. HUD Position", "Custom Kill Feed X", FeedAnchorX);
            MigrateLegacy(raw, "Kill Feed Position", "Position Y", "09. HUD Position", "Custom Kill Feed Y", FeedAnchorY);
            MigrateLegacy(raw, "06. HUD Position", "Kill Feed X", "09. HUD Position", "Custom Kill Feed X", FeedAnchorX);
            MigrateLegacy(raw, "06. HUD Position", "Kill Feed Y", "09. HUD Position", "Custom Kill Feed Y", FeedAnchorY);
            MigrateLegacy(raw, "06. HUD Position", "Center Snap", "09. HUD Position", "Center Snap", HudCenterSnap);
            MigrateLegacy(raw, "06. HUD Position", "Center Snap Distance", "09. HUD Position", "Center Snap Distance", HudSnapDistance);

            MigrateLegacy(raw, "Colors", "Hit Marker", "02. Hit Marker", "Color", HitMarkerColor);
            MigrateLegacy(raw, "Colors", "Floating Damage", "03. Floating Damage", "Color", DamageColor);
            MigrateLegacy(raw, "Colors", "Killer Name", "04. Kill Feed", "Killer Name Color", KillerNameColor);
            MigrateLegacy(raw, "Colors", "Victim Name", "04. Kill Feed", "Victim Name Color", VictimNameColor);
            MigrateLegacy(raw, "Colors", "Distance", "04. Kill Feed", "Distance Color", DistanceColor);
            MigrateLegacy(raw, "Colors", "Weapon Icon", "04. Kill Feed", "Weapon Name Color", WeaponNameColor);
            MigrateLegacy(raw, "04. Kill Feed", "Weapon Icon Color", "04. Kill Feed", "Weapon Name Color", WeaponNameColor);
            MigrateLegacy(raw, "Colors", "Headshot Marker", "04. Kill Feed", "Headshot Marker Color", HeadshotColor);
            MigrateLegacy(raw, "HUD Position Editor", "HUD Position Edit Mode", "01. General", "HUD Position Edit Mode", HudPositionEditMode);
            MigrateLegacy(raw, "08. Advanced", "Maximum Damage Numbers", "10. Advanced", "Maximum Damage Numbers", MaxActiveDamageNumbers);
            MigrateLegacy(raw, "08. Advanced", "Debug Logging", "10. Advanced", "Debug Logging", DebugLogging);

            MigrateLegacy(raw, "11. Kill Sound", "Preset", "11. Kill Sound", "Normal Kill Preset", KillSoundNormalPresetEntry);
            MigrateLegacy(raw, "11. Kill Sound", "Preset", "11. Kill Sound", "Headshot Kill Preset", KillSoundHeadshotPresetEntry);
            MigrateLegacy(raw, "11. Kill Sound", "Preset", "11. Kill Sound", "Boss Kill Preset", KillSoundBossPresetEntry);
            MigrateLegacy(raw, "11. Kill Sound", "Headshot Variant Enabled", "11. Kill Sound", "Headshot Kill Sound Enabled", KillSoundHeadshotEnabled);
            MigrateLegacy(raw, "11. Kill Sound", "Boss Variant Enabled", "11. Kill Sound", "Boss Kill Sound Enabled", KillSoundBossEnabled);
            MigrateLegacy(raw, "11. Kill Sound", "Headshot Volume", "11. Kill Sound", "Headshot Kill Volume", KillSoundHeadshotVolume);

            MigrateLegacy(raw, "13. Player Status HUD", "Player Status HUD Enabled", "13. Compact HUD", "Compact HUD Enabled", PlayerStatusHudEnabled);
            MigrateLegacy(raw, "13. Player Status HUD", "Scale", "13. Compact HUD", "Scale", PlayerStatusHudScale);
            MigrateLegacy(raw, "13. Player Status HUD", "Opacity", "13. Compact HUD", "Opacity", PlayerStatusHudOpacity);
            MigrateLegacy(raw, "13. Player Status HUD", "Show Maximum Health", "13. Compact HUD", "Show Maximum Health", StatusShowMaxHealth);
            MigrateLegacy(raw, "13. Player Status HUD", "Show Weight", "13. Compact HUD", "Show Weight", StatusShowWeight);
            MigrateLegacy(raw, "13. Player Status HUD", "Show Hydration", "13. Compact HUD", "Show Hydration", StatusShowHydration);
            MigrateLegacy(raw, "13. Player Status HUD", "Show Energy", "13. Compact HUD", "Show Energy", StatusShowEnergy);
            MigrateLegacy(raw, "13. Compact HUD", "Show Reserve Ammo", "13. Compact HUD", "Show Magazine Capacity", WeaponShowMagazineCapacity);
            MigrateLegacy(raw, "14. Weapon HUD", "Show Reserve Ammo", "13. Compact HUD", "Show Magazine Capacity", WeaponShowMagazineCapacity);
            MigrateLegacy(raw, "14. Weapon HUD", "Show Ammo Type", "13. Compact HUD", "Show Ammo Type", WeaponShowAmmoType);
            MigrateLegacy(raw, "14. Weapon HUD", "Include Chambered Round", "13. Compact HUD", "Include Chambered Round", WeaponShowChamberAmmo);
            MigrateLegacy(raw, "14. Weapon HUD", "Leading Zeros", "13. Compact HUD", "Ammo Leading Zeros", WeaponUseLeadingZeros);

            var compactHudColorMigration = Config.Bind("99. Internal", "Compact HUD Color Defaults V2 Applied", false,
                new ConfigDescription("Internal ImpactCue migration flag.", null,
                    new ConfigurationManagerAttributes { Browsable = false, StandaloneBrowsable = false }));
            if (!compactHudColorMigration.Value)
            {
                if (StatusHydrationColor != null &&
                    Math.Abs(StatusHydrationColor.Value.r - 1f) < 0.001f &&
                    Math.Abs(StatusHydrationColor.Value.g - 1f) < 0.001f &&
                    Math.Abs(StatusHydrationColor.Value.b - 1f) < 0.001f)
                {
                    StatusHydrationColor.Value = new Color(0.34f, 0.78f, 1.00f, 1f);
                }

                if (StatusEnergyColor != null &&
                    Math.Abs(StatusEnergyColor.Value.r - 1f) < 0.001f &&
                    Math.Abs(StatusEnergyColor.Value.g - 1f) < 0.001f &&
                    Math.Abs(StatusEnergyColor.Value.b - 1f) < 0.001f)
                {
                    StatusEnergyColor.Value = new Color(1.00f, 0.70f, 0.10f, 1f);
                }

                compactHudColorMigration.Value = true;
            }

            var hadOldFeedX = ContainsSetting(raw, "06. HUD Position", "Kill Feed X") || ContainsSetting(raw, "Kill Feed Position", "Position X");
            var hadOldFeedY = ContainsSetting(raw, "06. HUD Position", "Kill Feed Y") || ContainsSetting(raw, "Kill Feed Position", "Position Y");
            if ((hadOldFeedX || hadOldFeedY) && !ContainsSetting(raw, "05. Kill Feed Layout", "Kill Feed Anchor"))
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

            var oldStatusDefaults =
                Math.Abs(PlayerStatusHudX.Value - 0.025f) < 0.001f &&
                Math.Abs(PlayerStatusHudY.Value - 0.865f) < 0.001f &&
                Math.Abs(PlayerStatusHudScale.Value - 1.00f) < 0.001f;
            if (oldStatusDefaults)
            {
                PlayerStatusHudX.Value = 0.105f;
                PlayerStatusHudY.Value = 0.772f;
                PlayerStatusHudScale.Value = 1.10f;
            }

            var tacticalStatusDefaults =
                Math.Abs(PlayerStatusHudX.Value - 0.105f) < 0.001f &&
                Math.Abs(PlayerStatusHudY.Value - 0.772f) < 0.001f &&
                Math.Abs(PlayerStatusHudScale.Value - 1.10f) < 0.001f;
            if (tacticalStatusDefaults)
            {
                PlayerStatusHudX.Value = 0.012f;
                PlayerStatusHudY.Value = 0.882f;
                PlayerStatusHudScale.Value = 1.10f;
            }

            var oldCompassDefaults =
                Math.Abs(RaidCompassX.Value - 0.50f) < 0.001f &&
                Math.Abs(RaidCompassY.Value - 0.025f) < 0.001f &&
                Math.Abs(RaidCompassScale.Value - 1.00f) < 0.001f &&
                Math.Abs(CompassWidth.Value - 720f) < 0.1f;
            if (oldCompassDefaults)
            {
                RaidCompassX.Value = 0.50f;
                RaidCompassY.Value = 0.075f;
                RaidCompassScale.Value = 1.00f;
                CompassWidth.Value = 820f;
                CompassShowMarkerNames.Value = true;
            }

            Config.Save();
        }
    }
}
