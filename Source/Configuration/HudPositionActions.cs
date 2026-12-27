using System;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        private static bool _hudClockInitialized;
        private static bool _hudClockUsesUnscaled;
        private static float _hudClockOffset;
        private static float _hudClockLast;
        private static bool _suppressKillFeedAbsolutePositionSync;
        private static int _configWriteBatchDepth;
        private static bool _configWriteBatchPreviousSaveOnSet;
        private static bool _configWriteBatchDirty;

        internal static bool IsConfigWriteBatchActive => _configWriteBatchDepth > 0;

        private static void DrawHudPositionEditButton(ConfigEntryBase entry)
        {
            var enabled = entry.BoxedValue is bool value && value;
            var label = enabled
                ? LocalizationManager.GetUiText("hud_edit.disable", "EXIT HUD POSITION EDIT MODE")
                : LocalizationManager.GetUiText("hud_edit.enable", "ENTER HUD POSITION EDIT MODE");
            if (!StandaloneSettingsWindow.DrawActionButton(
                    label,
                    enabled ? StandaloneSettingsWindow.ActionButtonKind.HudEditActive : StandaloneSettingsWindow.ActionButtonKind.Primary,
                    44f,
                    "hud-edit:toggle"))
                return;

            entry.BoxedValue = !enabled;
            SaveConfig();
            if (!enabled)
                StandaloneSettingsWindow.CloseForHudEdit();
        }

        private static void DrawResetKillFeedPositionButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("reset.kill_feed", "RESET KILL FEED POSITION"),
                    StandaloneSettingsWindow.ActionButtonKind.Danger, 36f, "reset:kill-feed"))
                return;

            ResetKillFeedPosition();
            entry.BoxedValue = false;
        }

        private static void DrawResetKillFeedElementLayoutButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("reset.kill_feed_elements", "RESET KILL FEED ELEMENT LAYOUT"),
                    StandaloneSettingsWindow.ActionButtonKind.Danger, 36f, "reset:kill-feed-elements"))
                return;

            ResetKillFeedElementLayout();
            entry.BoxedValue = false;
        }

        private static void DrawResetHitMarkerPositionButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("reset.hit_marker", "RESET HIT MARKER POSITION"),
                    StandaloneSettingsWindow.ActionButtonKind.Danger, 36f, "reset:hit-marker"))
                return;

            ResetHitMarkerPosition();
            entry.BoxedValue = false;
        }

        private static void DrawResetDamagePositionButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("reset.floating_damage", "RESET FLOATING DAMAGE POSITION"),
                    StandaloneSettingsWindow.ActionButtonKind.Danger, 36f, "reset:floating-damage"))
                return;

            ResetDamagePosition();
            entry.BoxedValue = false;
        }

        private static void DrawResetPlayerStatusPositionButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("reset.compact_hud", "RESET COMPACT HUD POSITION"),
                    StandaloneSettingsWindow.ActionButtonKind.Danger, 36f, "reset:compact-hud"))
                return;

            ResetPlayerStatusPosition();
            entry.BoxedValue = false;
        }

        private static void DrawResetStatusElementLayoutButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("reset.tactical_hud_elements", "RESET TACTICAL HUD ELEMENT LAYOUT"),
                    StandaloneSettingsWindow.ActionButtonKind.Danger, 36f, "reset:tactical-hud-elements"))
                return;

            ResetStatusElementLayout();
            entry.BoxedValue = false;
        }

        private static void DrawResetRaidCompassPositionButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("reset.raid_compass", "RESET RAID COMPASS POSITION"),
                    StandaloneSettingsWindow.ActionButtonKind.Danger, 36f, "reset:raid-compass"))
                return;

            ResetRaidCompassPosition();
            entry.BoxedValue = false;
        }

        private static void DrawResetMagazineHudLayoutButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("reset.magazine_hud", "RESET MAGAZINE HUD LAYOUT"),
                    StandaloneSettingsWindow.ActionButtonKind.Danger, 36f, "reset:magazine-hud"))
                return;

            ResetMagazineHudLayout();
            entry.BoxedValue = false;
        }

        private static void DrawResetHudPositionsButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("reset.all_hud", "RESET ALL HUD POSITIONS"),
                    StandaloneSettingsWindow.ActionButtonKind.Danger, 36f, "reset:all-hud"))
                return;

            ResetHudPositions();
            entry.BoxedValue = false;
        }

        private static void OnKillFeedAbsolutePositionChanged(object sender, EventArgs args)
        {
            if (_suppressKillFeedAbsolutePositionSync)
                return;

            if (FeedAnchorPreset != null && FeedAnchorPreset.Value != KillFeedAnchorPreset.Custom)
                FeedAnchorPreset.Value = KillFeedAnchorPreset.Custom;

            if (FeedOffsetX != null && Math.Abs(FeedOffsetX.Value) > 0.001f)
                FeedOffsetX.Value = 0f;
            if (FeedOffsetY != null && Math.Abs(FeedOffsetY.Value) > 0.001f)
                FeedOffsetY.Value = 0f;
        }

        internal static void ResetKillFeedPosition()
        {
            _suppressKillFeedAbsolutePositionSync = true;
            try
            {
                if (FeedAnchorPreset != null) FeedAnchorPreset.Value = KillFeedAnchorPreset.TopCenter;
                if (FeedOffsetX != null) FeedOffsetX.Value = 0f;
                if (FeedOffsetY != null) FeedOffsetY.Value = 32f;
                if (FeedAnchorX != null) FeedAnchorX.Value = 0.50f;
                if (FeedAnchorY != null) FeedAnchorY.Value = 0.075f;
            }
            finally
            {
                _suppressKillFeedAbsolutePositionSync = false;
            }
            SaveConfig();
        }

        internal static void ResetKillFeedElementLayout()
        {
            BeginConfigWriteBatch();
            try
            {
                if (FeedKillerIconOffsetX != null) FeedKillerIconOffsetX.Value = 0f;
                if (FeedKillerIconOffsetY != null) FeedKillerIconOffsetY.Value = 0f;
                if (FeedKillerIconScale != null) FeedKillerIconScale.Value = 1.00f;
                if (FeedKillerNameOffsetX != null) FeedKillerNameOffsetX.Value = 0f;
                if (FeedKillerNameOffsetY != null) FeedKillerNameOffsetY.Value = 0f;
                if (FeedKillerNameScale != null) FeedKillerNameScale.Value = 1.00f;
                if (FeedWeaponOffsetX != null) FeedWeaponOffsetX.Value = 0f;
                if (FeedWeaponOffsetY != null) FeedWeaponOffsetY.Value = 0f;
                if (FeedWeaponScale != null) FeedWeaponScale.Value = 1.00f;
                if (FeedVictimIconOffsetX != null) FeedVictimIconOffsetX.Value = 0f;
                if (FeedVictimIconOffsetY != null) FeedVictimIconOffsetY.Value = 0f;
                if (FeedVictimIconScale != null) FeedVictimIconScale.Value = 1.00f;
                if (FeedVictimNameOffsetX != null) FeedVictimNameOffsetX.Value = 0f;
                if (FeedVictimNameOffsetY != null) FeedVictimNameOffsetY.Value = 0f;
                if (FeedVictimNameScale != null) FeedVictimNameScale.Value = 1.00f;
                if (FeedDistanceOffsetX != null) FeedDistanceOffsetX.Value = 0f;
                if (FeedDistanceOffsetY != null) FeedDistanceOffsetY.Value = 0f;
                if (FeedDistanceScale != null) FeedDistanceScale.Value = 1.00f;
                if (FeedHeadshotOffsetX != null) FeedHeadshotOffsetX.Value = 0f;
                if (FeedHeadshotOffsetY != null) FeedHeadshotOffsetY.Value = 0f;
                if (FeedHeadshotScale != null) FeedHeadshotScale.Value = 1.00f;
            }
            finally
            {
                EndConfigWriteBatch(true);
            }
        }

        internal static void ResetHitMarkerPosition()
        {
            if (HitMarkerX != null) HitMarkerX.Value = 0.50f;
            if (HitMarkerY != null) HitMarkerY.Value = 0.50f;
            SaveConfig();
        }

        internal static void ResetArmorHitIconLayout()
        {
            if (ArmorHitIconOffsetX != null) ArmorHitIconOffsetX.Value = 0f;
            if (ArmorHitIconOffsetY != null) ArmorHitIconOffsetY.Value = 12f;
            if (ArmorHitIconScale != null) ArmorHitIconScale.Value = 1.00f;
            SaveConfig();
        }

        internal static void ResetDamagePosition()
        {
            if (DamageAnchorX != null) DamageAnchorX.Value = 0.50f;
            if (DamageAnchorY != null) DamageAnchorY.Value = 0.528f;
            SaveConfig();
        }

        internal static void ResetPlayerStatusPosition()
        {
            if (PlayerStatusHudX != null) PlayerStatusHudX.Value = 0.012f;
            if (PlayerStatusHudY != null) PlayerStatusHudY.Value = 0.882f;
            SaveConfig();
        }

        internal static void ResetStatusElementLayout()
        {
            BeginConfigWriteBatch();
            try
            {
                var preset = PlayerStatusHudPreset != null ? PlayerStatusHudPreset.Value : CompactHudPreset.Default;

                if (StatusHoldBreathX != null) StatusHoldBreathX.Value = 0.2020f;
                if (StatusHoldBreathY != null) StatusHoldBreathY.Value = 0.8830f;
                if (StatusHoldBreathScale != null) StatusHoldBreathScale.Value = 1.00f;
                if (StatusHoldBreathOpacity != null) StatusHoldBreathOpacity.Value = 1.00f;

                if (preset == CompactHudPreset.CombatStrip && StripParts != null)
                {
                    foreach (var part in StripParts)
                    {
                        if (part == null) continue;
                        if (part.X != null) part.X.Value = 0f;
                        if (part.Y != null) part.Y.Value = 0f;
                        if (part.Scale != null) part.Scale.Value = 1f;
                        if (part.Opacity != null) part.Opacity.Value = 1f;
                    }
                    SaveConfig();
                    return;
                }

                if (preset == CompactHudPreset.TacticalGlass && TacticalGlassParts != null)
                {
                    var defaultX = new[] { 0.8510f, 0.8980f, 0.9050f, 0.9180f };
                    var defaultY = new[] { 0.8530f, 0.8750f, 0.8920f, 0.9050f };
                    var defaultScale = new[] { 1.00f, 0.95f, 0.92f, 0.94f };
                    for (var i = 0; i < TacticalGlassParts.Length && i < defaultX.Length; i++)
                    {
                        var part = TacticalGlassParts[i];
                        if (part == null) continue;
                        if (part.X != null) part.X.Value = defaultX[i];
                        if (part.Y != null) part.Y.Value = defaultY[i];
                        if (part.Scale != null) part.Scale.Value = defaultScale[i];
                        if (part.Opacity != null) part.Opacity.Value = 1f;
                    }
                    if (TacticalGlassBackgroundOpacity != null) TacticalGlassBackgroundOpacity.Value = 1f;
                    SaveConfig();
                    return;
                }

                if (StatusHealthX != null) StatusHealthX.Value = 0.0441f;
                if (StatusHealthY != null) StatusHealthY.Value = 0.9085f;
                if (StatusHealthScale != null) StatusHealthScale.Value = 1.00f;
                if (StatusHealthBarX != null) StatusHealthBarX.Value = 0.0441f;
                if (StatusHealthBarY != null) StatusHealthBarY.Value = 0.9085f;
                if (StatusHealthBarScale != null) StatusHealthBarScale.Value = 1.00f;
                if (StatusHealthValueX != null) StatusHealthValueX.Value = 0.1217f;
                if (StatusHealthValueY != null) StatusHealthValueY.Value = 0.9170f;
                if (StatusHealthValueScale != null) StatusHealthValueScale.Value = 1.00f;
                if (StatusEnergyX != null) StatusEnergyX.Value = 0.0447f;
                if (StatusEnergyY != null) StatusEnergyY.Value = 0.9187f;
                if (StatusEnergyScale != null) StatusEnergyScale.Value = 1.00f;
                if (StatusHydrationX != null) StatusHydrationX.Value = 0.0871f;
                if (StatusHydrationY != null) StatusHydrationY.Value = 0.9187f;
                if (StatusHydrationScale != null) StatusHydrationScale.Value = 1.00f;
                if (StatusWeightX != null) StatusWeightX.Value = 0.0120f;
                if (StatusWeightY != null) StatusWeightY.Value = 0.9054f;
                if (StatusWeightScale != null) StatusWeightScale.Value = 1.00f;
                if (StatusAmmoX != null) StatusAmmoX.Value = 0.0447f;
                if (StatusAmmoY != null) StatusAmmoY.Value = 0.9441f;
                if (StatusAmmoScale != null) StatusAmmoScale.Value = 1.00f;
                if (StatusAmmoCountX != null) StatusAmmoCountX.Value = 0.0447f;
                if (StatusAmmoCountY != null) StatusAmmoCountY.Value = 0.9441f;
                if (StatusAmmoCountScale != null) StatusAmmoCountScale.Value = 1.00f;
                if (StatusAmmoTypeX != null) StatusAmmoTypeX.Value = 0.1088f;
                if (StatusAmmoTypeY != null) StatusAmmoTypeY.Value = 0.9441f;
                if (StatusAmmoTypeScale != null) StatusAmmoTypeScale.Value = 1.00f;
                if (StatusFireModeX != null) StatusFireModeX.Value = 0.0968f;
                if (StatusFireModeY != null) StatusFireModeY.Value = 0.9441f;
                if (StatusFireModeScale != null) StatusFireModeScale.Value = 1.00f;
                if (StatusGrenadeX != null) StatusGrenadeX.Value = 0.1896f;
                if (StatusGrenadeY != null) StatusGrenadeY.Value = 0.9034f;
                if (StatusGrenadeScale != null) StatusGrenadeScale.Value = 1.00f;
                if (StatusWeaponNameX != null) StatusWeaponNameX.Value = 0.0441f;
                if (StatusWeaponNameY != null) StatusWeaponNameY.Value = 0.8810f;
                if (StatusWeaponNameScale != null) StatusWeaponNameScale.Value = 1.00f;

                if (DefaultHealthBarOpacity != null) DefaultHealthBarOpacity.Value = 1f;
                if (DefaultHealthValueOpacity != null) DefaultHealthValueOpacity.Value = 1f;
                if (DefaultEnergyOpacity != null) DefaultEnergyOpacity.Value = 1f;
                if (DefaultHydrationOpacity != null) DefaultHydrationOpacity.Value = 1f;
                if (DefaultWeightOpacity != null) DefaultWeightOpacity.Value = 1f;
                if (DefaultAmmoCountOpacity != null) DefaultAmmoCountOpacity.Value = 1f;
                if (DefaultAmmoTypeOpacity != null) DefaultAmmoTypeOpacity.Value = 1f;
                if (DefaultFireModeOpacity != null) DefaultFireModeOpacity.Value = 1f;
                if (DefaultGrenadeOpacity != null) DefaultGrenadeOpacity.Value = 1f;
                if (DefaultWeaponNameOpacity != null) DefaultWeaponNameOpacity.Value = 1f;
                SaveConfig();
            }
            finally
            {
                EndConfigWriteBatch(true);
            }
        }

        internal static void ApplyPlayerStatusHudPreset(CompactHudPreset preset)
        {
            SaveConfig();
        }

        internal static void ResetCurrentWeaponHudPosition()
        {
            if (CurrentWeaponHudX != null) CurrentWeaponHudX.Value = 0.775f;
            if (CurrentWeaponHudY != null) CurrentWeaponHudY.Value = 0.800f;
            if (CurrentWeaponHudScale != null) CurrentWeaponHudScale.Value = 1.00f;
            SaveConfig();
        }

        internal static void ResetRaidCompassPosition()
        {
            if (RaidCompassX != null) RaidCompassX.Value = 0.50f;
            if (RaidCompassY != null) RaidCompassY.Value = 0.075f;
            SaveConfig();
        }

        internal static void ResetRaidLocationBannerLayout()
        {
            if (RaidLocationBannerX != null) RaidLocationBannerX.Value = 0.50f;
            if (RaidLocationBannerY != null) RaidLocationBannerY.Value = 0.050f;
            if (RaidLocationBannerScale != null) RaidLocationBannerScale.Value = 1.00f;
            SaveConfig();
        }

        internal static void ResetMagazineHudLayout()
        {
            if (MagazineHudX != null) MagazineHudX.Value = 0.887f;
            if (MagazineHudY != null) MagazineHudY.Value = 0.735f;
            if (MagazineHudScale != null) MagazineHudScale.Value = 1.00f;
            if (MagazineHudEquippedX != null) MagazineHudEquippedX.Value = 0.840f;
            if (MagazineHudEquippedY != null) MagazineHudEquippedY.Value = 0.735f;
            if (MagazineHudEquippedScale != null) MagazineHudEquippedScale.Value = 1f;
            if (MagazineHudLooseX != null) MagazineHudLooseX.Value = 0.965f;
            if (MagazineHudLooseY != null) MagazineHudLooseY.Value = 0.735f;
            if (MagazineHudLooseScale != null) MagazineHudLooseScale.Value = 1f;
            if (MagazineHudTitleOffsetX != null) MagazineHudTitleOffsetX.Value = 0f;
            if (MagazineHudTitleOffsetY != null) MagazineHudTitleOffsetY.Value = 0f;
            if (MagazineHudNumbersOffsetX != null) MagazineHudNumbersOffsetX.Value = 0f;
            if (MagazineHudNumbersOffsetY != null) MagazineHudNumbersOffsetY.Value = 0f;
            SaveConfig();
        }

        internal static void ResetHudPositions()
        {
            BeginConfigWriteBatch();
            try
            {
                ResetKillFeedPosition();
                static void Reset(ConfigEntry<float> x, ConfigEntry<float> y)
                {
                    if (x != null) x.Value = (float)x.DefaultValue;
                    if (y != null) y.Value = (float)y.DefaultValue;
                }

                Reset(FeedKillerIconOffsetX, FeedKillerIconOffsetY);
                Reset(FeedKillerNameOffsetX, FeedKillerNameOffsetY);
                Reset(FeedWeaponOffsetX, FeedWeaponOffsetY);
                Reset(FeedVictimIconOffsetX, FeedVictimIconOffsetY);
                Reset(FeedVictimNameOffsetX, FeedVictimNameOffsetY);
                Reset(FeedDistanceOffsetX, FeedDistanceOffsetY);
                Reset(FeedHeadshotOffsetX, FeedHeadshotOffsetY);
                Reset(HitMarkerX, HitMarkerY);
                Reset(ArmorHitIconOffsetX, ArmorHitIconOffsetY);
                Reset(DamageAnchorX, DamageAnchorY);
                Reset(KillEffectX, KillEffectY);
                Reset(CrosshairOffsetX, CrosshairOffsetY);
                Reset(PlayerStatusHudX, PlayerStatusHudY);
                Reset(StatusHoldBreathX, StatusHoldBreathY);
                Reset(StatusHealthX, StatusHealthY);
                Reset(StatusHealthBarX, StatusHealthBarY);
                Reset(StatusHealthValueX, StatusHealthValueY);
                Reset(StatusEnergyX, StatusEnergyY);
                Reset(StatusHydrationX, StatusHydrationY);
                Reset(StatusWeightX, StatusWeightY);
                Reset(StatusAmmoX, StatusAmmoY);
                Reset(StatusAmmoCountX, StatusAmmoCountY);
                Reset(StatusAmmoTypeX, StatusAmmoTypeY);
                Reset(StatusFireModeX, StatusFireModeY);
                Reset(StatusGrenadeX, StatusGrenadeY);
                Reset(StatusWeaponNameX, StatusWeaponNameY);
                if (StripParts != null)
                    foreach (var part in StripParts) if (part != null) Reset(part.X, part.Y);
                if (TacticalGlassParts != null)
                    foreach (var part in TacticalGlassParts) if (part != null) Reset(part.X, part.Y);
                Reset(CurrentWeaponHudX, CurrentWeaponHudY);
                Reset(MagazineHudX, MagazineHudY);
                Reset(MagazineHudEquippedX, MagazineHudEquippedY);
                Reset(MagazineHudLooseX, MagazineHudLooseY);
                Reset(MagazineHudTitleOffsetX, MagazineHudTitleOffsetY);
                Reset(MagazineHudNumbersOffsetX, MagazineHudNumbersOffsetY);
                Reset(ArmorZonesX, ArmorZonesY);
                Reset(ArmorZonesFrontX, ArmorZonesFrontY);
                Reset(ArmorZonesBackX, ArmorZonesBackY);
                Reset(StaminaHudX, StaminaHudY);
                Reset(RaidCompassX, RaidCompassY);
                Reset(RaidLocationBannerX, RaidLocationBannerY);
                Reset(StatsX, StatsY);
                Reset(BtrPassengerHudX, BtrPassengerHudY);
            }
            finally
            {
                EndConfigWriteBatch(true);
            }
        }

        internal static void BeginConfigWriteBatch()
        {
            var config = Instance != null ? Instance.Config : null;
            if (config == null)
                return;

            if (_configWriteBatchDepth == 0)
            {
                _configWriteBatchPreviousSaveOnSet = config.SaveOnConfigSet;
                _configWriteBatchDirty = false;
                config.SaveOnConfigSet = false;
            }

            _configWriteBatchDepth++;
        }

        internal static void EndConfigWriteBatch(bool save)
        {
            var config = Instance != null ? Instance.Config : null;
            if (config == null)
            {
                _configWriteBatchDepth = 0;
                _configWriteBatchDirty = false;
                return;
            }

            if (_configWriteBatchDepth <= 0)
                return;

            if (save)
                _configWriteBatchDirty = true;

            _configWriteBatchDepth--;
            if (_configWriteBatchDepth > 0)
                return;

            try
            {
                config.SaveOnConfigSet = _configWriteBatchPreviousSaveOnSet;
                if (_configWriteBatchDirty)
                {
                    try
                    {
                        Instance.WriteSettings();
                    }
                    catch (Exception ex)
                    {
                        Log?.LogWarning("Config save failed: " + ex.GetType().Name + ": " + ex.Message);
                    }
                }
            }
            finally
            {
                _configWriteBatchDirty = false;
            }
        }

        internal static void SaveConfig()
        {
            var config = Instance != null ? Instance.Config : null;
            if (config == null)
                return;

            if (_configWriteBatchDepth > 0)
            {
                _configWriteBatchDirty = true;
                return;
            }

            try
            {
                Instance.WriteSettings();
            }
            catch (Exception ex)
            {
                Log?.LogWarning("Config save failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        internal static bool IsDebugLoggingEnabled =>
            DeveloperToolsEnabled != null && DeveloperToolsEnabled.Value &&
            DebugLogging != null && DebugLogging.Value;

        internal static void Debug(string message)
        {
            if (IsDebugLoggingEnabled)
                Log?.LogInfo("[Debug] " + message);
        }

        internal static float HudTime
        {
            get
            {
                var useUnscaled = UiAnimationFpsIndependent == null || UiAnimationFpsIndependent.Value;
                var raw = useUnscaled ? Time.unscaledTime : Time.time;

                if (!_hudClockInitialized)
                {
                    _hudClockInitialized = true;
                    _hudClockUsesUnscaled = useUnscaled;
                    _hudClockOffset = 0f;
                    _hudClockLast = raw;
                    return _hudClockLast;
                }

                if (_hudClockUsesUnscaled != useUnscaled)
                {
                    _hudClockOffset = _hudClockLast - raw;
                    _hudClockUsesUnscaled = useUnscaled;
                }

                var value = raw + _hudClockOffset;
                if (value < _hudClockLast)
                    value = _hudClockLast;

                _hudClockLast = value;
                return value;
            }
        }
    }
}
