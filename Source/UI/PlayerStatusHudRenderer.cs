using System;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static GUIStyle _statusValueStyle;
        private static GUIStyle _statusSmallStyle;
        private static GUIStyle _statusTinyStyle;
        private static GUIStyle _statusBoxValueStyle;

        private static int _cachedHpCurrent = int.MinValue;
        private static int _cachedHpMaximum = int.MinValue;
        private static int _cachedHydration = int.MinValue;
        private static int _cachedEnergy = int.MinValue;
        private static int _cachedWeightTenths = int.MinValue;
        private static bool _cachedShowMaxHealth;
        private static string _cachedHpText = "000";
        private static string _cachedHydrationText = "000%";
        private static string _cachedEnergyText = "000%";
        private static string _cachedWeightText = "0.0 kg";
        private static string _cachedHealthCompactText = "000";
        private static int _cachedStatusGrenadeCount = int.MinValue;
        private static string _cachedStatusGrenadeText = "0";
        private static string _cachedStatusGrenadeRawLabel = string.Empty;
        private static string _cachedStatusGrenadeLabel = string.Empty;
        private static int _cachedStatusMag = int.MinValue;
        private static int _cachedStatusCapacity = int.MinValue;
        private static string _cachedStatusAmmoText = "000 / 000";
        private static string _cachedStatusMagText = "000";
        private static string _cachedStatusCapacityText = "000";
        private static string _cachedStatusAmmoLabel = string.Empty;
        private static string _cachedStatusAmmoLabelUpper = string.Empty;
        private static string _cachedFireModeSource = string.Empty;
        private static string _cachedFireModeText = "AUTO";
        private static bool _cachedWeaponLeadingZeros;
        private static bool _cachedWeaponShowCapacity = true;
        private static bool _cachedAmmoCounterCarriedMode;
        private static bool _statusLowAmmoWarningActive;

        private enum HealthIconVisualState
        {
            Normal,
            Healing,
            Damaged
        }

        private static float _lastObservedHealthForIcon = float.NaN;
        private static float _healthIconStateUntil;
        private static HealthIconVisualState _healthIconState = HealthIconVisualState.Normal;

        private static bool IsCarriedAmmoCounterMode()
        {
            return Plugin.AmmoCounterMode != null &&
                   string.Equals(Plugin.AmmoCounterMode.Value, "Carried Ammo", StringComparison.Ordinal);
        }

        private static void DrawPlayerStatusHud(bool editing, bool previewing, bool settingsPreview = false)
        {

            if (!previewing && !HudTelemetryRuntime.CanRenderTacticalHudNow)
            {
                ResetHealthIconState();
                return;
            }

            var data = HudTelemetryRuntime.Snapshot;
            if (!previewing && !data.Valid)
            {
                ResetHealthIconState();
                return;
            }

            var usePreviewData = previewing &&
                                 (settingsPreview || !HudTelemetryRuntime.CanRenderTacticalHudNow || !data.Valid);

            EnsureStatusStyles();
            var scale = GetScreenScale() * Mathf.Max(0.1f, Plugin.GlobalHudScale.Value) *
                        HudScaleLimits.Clamp(Plugin.PlayerStatusHudScale.Value, HudScaleLimits.TacticalOverallMin, HudScaleLimits.TacticalOverallMax);
            var opacity = Mathf.Clamp01(Plugin.PlayerStatusHudOpacity.Value);
            var x = Mathf.Clamp01(Plugin.PlayerStatusHudX.Value) * Screen.width;
            var y = Mathf.Clamp01(Plugin.PlayerStatusHudY.Value) * Screen.height;

            var width = 368f * scale;
            var height = 92f * scale;
            var bounds = new Rect(x, y, width, height);

            var hp = usePreviewData ? 379f : data.HealthCurrent;
            var hpMax = usePreviewData ? 440f : Math.Max(1f, data.HealthMaximum);
            var hydration = usePreviewData ? 60f : data.HydrationCurrent;
            var energy = usePreviewData ? 86f : data.EnergyCurrent;
            var weight = usePreviewData ? 36.7f : data.WeightKg;
            var grenadeCount = usePreviewData ? 4 : Math.Max(0, data.GrenadeCount);
            var grenadeLabel = usePreviewData ? "RGD5" : data.GrenadeLabel;
            var grenadeIconKind = usePreviewData ? GrenadeHudIconKind.Frag : data.GrenadeIconKind;
            var includeChamber = Plugin.WeaponShowChamberAmmo != null && Plugin.WeaponShowChamberAmmo.Value;
            var useAmmoPreviewData = usePreviewData || (previewing && !data.WeaponValid);
            var magazineAmmo = useAmmoPreviewData ? 30 : Math.Max(0, data.MagazineAmmo);
            var mag = useAmmoPreviewData ? 30 : Math.Max(0, magazineAmmo + (includeChamber ? data.ChamberAmmo : 0));
            var magazineCapacity = useAmmoPreviewData
                ? 30
                : Math.Max(0, data.MagazineCapacity);
            var ammoCounterDenominator = IsCarriedAmmoCounterMode()
                ? (useAmmoPreviewData ? 100 : Math.Max(0, data.ReserveAmmo))
                : magazineCapacity;
            _statusLowAmmoWarningActive = Plugin.StatusLowAmmoWarningEnabled != null &&
                Plugin.StatusLowAmmoWarningEnabled.Value && LowAmmoWarningPolicy.IsBelowThreshold(
                    magazineAmmo,
                    magazineCapacity,
                    Plugin.StatusLowAmmoWarningThresholdPercent != null
                        ? Plugin.StatusLowAmmoWarningThresholdPercent.Value
                        : 25f);
            var ammoLabel = (usePreviewData || (previewing && !data.WeaponValid)) ? "5.45x39 PS" : data.AmmoLabel;
            var weaponName = (usePreviewData || (previewing && string.IsNullOrWhiteSpace(data.WeaponName))) ? "M4A1" : data.WeaponName;
            var showWeaponIdentity = previewing || !string.IsNullOrWhiteSpace(weaponName);
            var showAmmoInfo = previewing || data.WeaponValid;
            var showCapacity = Plugin.WeaponShowMagazineCapacity == null || Plugin.WeaponShowMagazineCapacity.Value;
            var showAmmoType = Plugin.WeaponShowAmmoType == null || Plugin.WeaponShowAmmoType.Value;
            var leadingZeros = Plugin.WeaponUseLeadingZeros != null && Plugin.WeaponUseLeadingZeros.Value;
            var fireMode = (usePreviewData || (previewing && string.IsNullOrWhiteSpace(data.FireMode))) ? "AUTO" : data.FireMode;
            var normalizedFireMode = GetCachedFireModeText(fireMode);
            var automaticFire = IsAutomaticFireMode(normalizedFireMode);
            var statusPreset = Plugin.PlayerStatusHudPreset != null ? Plugin.PlayerStatusHudPreset.Value : CompactHudPreset.Default;

            var showHealthElement = Plugin.StatusShowHealth == null || Plugin.StatusShowHealth.Value;
            if (showHealthElement && !editing && !previewing &&
                Plugin.StatusHealthOnlyWhenReduced != null && Plugin.StatusHealthOnlyWhenReduced.Value)
            {
                showHealthElement = hp < hpMax - 0.01f;
            }
            var showHealthBar = showHealthElement && (Plugin.StatusShowHealthBar == null || Plugin.StatusShowHealthBar.Value);
            var showHealthIcon = showHealthElement && (Plugin.StatusShowHealthIcon == null || Plugin.StatusShowHealthIcon.Value);
            var showHealthValue = showHealthElement && (Plugin.StatusShowHealthValue == null || Plugin.StatusShowHealthValue.Value);
            var showHealthDetails = showHealthIcon || showHealthValue;
            var showEnergyElement = Plugin.StatusShowEnergy == null || Plugin.StatusShowEnergy.Value;
            var showHydrationElement = Plugin.StatusShowHydration == null || Plugin.StatusShowHydration.Value;
            var showWeightElement = Plugin.StatusShowWeight == null || Plugin.StatusShowWeight.Value;
            var showAmmoElement = Plugin.StatusShowAmmo == null || Plugin.StatusShowAmmo.Value;
            var showFireModeElement = Plugin.StatusShowFireMode == null || Plugin.StatusShowFireMode.Value;
            var showGrenadeElement = Plugin.StatusShowGrenade == null || Plugin.StatusShowGrenade.Value;
            var showHoldBreathElement = Plugin.StatusShowHoldBreath == null || Plugin.StatusShowHoldBreath.Value;
            var showWeaponNameElement = Plugin.StatusShowWeaponName == null || Plugin.StatusShowWeaponName.Value;

            if (statusPreset == CompactHudPreset.CombatStrip || statusPreset == CompactHudPreset.TacticalGlass)
            {
                RefreshCombatHudTextCache(grenadeCount, grenadeLabel, mag, ammoCounterDenominator, ammoLabel, showCapacity, leadingZeros);
            }
            else
            {
                RefreshStatusTextCache(hp, hpMax, weight, hydration, energy,
                    Plugin.StatusShowMaxHealth != null && Plugin.StatusShowMaxHealth.Value,
                    grenadeCount, grenadeLabel, mag, ammoCounterDenominator, ammoLabel, showCapacity, leadingZeros);
            }

            var white = WithAlpha(Color.white, opacity);
            var muted = WithAlpha(new Color(0.76f, 0.78f, 0.80f, 1f), opacity * 0.90f);

            if (statusPreset == CompactHudPreset.CombatStrip)
            {
                var stripWeaponName = previewing
                    ? "AKM"
                    : (!string.IsNullOrWhiteSpace(data.CurrentHeldItemName) ? data.CurrentHeldItemName : weaponName);
                var stripTemplateId = previewing
                    ? "59d6088586f774275f37482f"
                    : data.CurrentHeldItemTemplateId;

                DrawCombatStripHud(
                    editing, bounds, scale, opacity,
                    showAmmoInfo, true, true, leadingZeros, mag, ammoCounterDenominator,
                    normalizedFireMode, true,
                    true, grenadeIconKind,
                    true, stripWeaponName, stripTemplateId,
                    white, muted);
                if (showHoldBreathElement)
                    DrawHoldBreathBar(editing, usePreviewData, data.HoldingBreath, data.OxygenCurrent, data.OxygenMaximum, scale, opacity);
                ResetHealthIconState();
                return;
            }

            if (statusPreset == CompactHudPreset.TacticalGlass)
            {
                var glassParts = Plugin.TacticalGlassParts;
                var glassShowAmmoCount = glassParts == null || glassParts.Length < 1 || glassParts[0] == null || glassParts[0].Visible == null || glassParts[0].Visible.Value;
                var glassShowAmmoType = glassParts == null || glassParts.Length < 2 || glassParts[1] == null || glassParts[1].Visible == null || glassParts[1].Visible.Value;
                var glassShowFireMode = glassParts == null || glassParts.Length < 3 || glassParts[2] == null || glassParts[2].Visible == null || glassParts[2].Visible.Value;
                var glassShowGrenade = glassParts == null || glassParts.Length < 4 || glassParts[3] == null || glassParts[3].Visible == null || glassParts[3].Visible.Value;
                var glassShowCapacity = Plugin.TacticalGlassShowMagazineCapacity == null || Plugin.TacticalGlassShowMagazineCapacity.Value;
                var independentGlass = Plugin.StatusIndependentElementLayout != null && Plugin.StatusIndependentElementLayout.Value;
                if (independentGlass)
                {
                    DrawIndependentTacticalGlassHud(
                        editing, scale, opacity,
                        showAmmoInfo, glassShowAmmoCount, glassShowAmmoType, glassShowCapacity, leadingZeros, mag, magazineCapacity,
                        normalizedFireMode, glassShowFireMode,
                        glassShowGrenade, grenadeIconKind,
                        white, muted);
                }
                else
                {
                    DrawTacticalGlassUnifiedHud(
                        editing, bounds, scale, opacity,
                        showAmmoInfo, glassShowAmmoCount, glassShowAmmoType, glassShowCapacity, leadingZeros, mag, magazineCapacity,
                        normalizedFireMode, glassShowFireMode,
                        glassShowGrenade, grenadeIconKind,
                        white, muted);
                }
                if (showHoldBreathElement)
                    DrawHoldBreathBar(editing, usePreviewData, data.HoldingBreath, data.OxygenCurrent, data.OxygenMaximum, scale, opacity);
                ResetHealthIconState();
                return;
            }

            UpdateHealthIconState(hp);
            var dim = WithAlpha(Color.white, opacity * 0.15f);
            var divider = WithAlpha(Color.white, opacity * 0.13f);
            var hpRatio = Mathf.Clamp01(hp / hpMax);
            var lowHealth = hpRatio <= Plugin.StatusHealthWarningPercent.Value;
            var hpLineBase = lowHealth ? Plugin.StatusHealthWarningColor.Value : Plugin.StatusHealthColor.Value;
            var hpLineColor = WithAlpha(hpLineBase, opacity);
            var healthIconColor = WithAlpha(Plugin.StatusHealthIconColor != null
                ? Plugin.StatusHealthIconColor.Value
                : new Color(0.95f, 0.16f, 0.12f, 1f), opacity);
            var healthValueColor = lowHealth ? WithAlpha(Plugin.StatusHealthWarningColor.Value, opacity) : white;
            var waterBase = hydration <= Plugin.StatusHydrationWarningValue.Value
                ? (Plugin.StatusHydrationWarningColor != null ? Plugin.StatusHydrationWarningColor.Value : Plugin.StatusHealthWarningColor.Value)
                : Plugin.StatusHydrationColor.Value;
            var waterColor = WithAlpha(waterBase, opacity);
            var energyBase = energy <= Plugin.StatusEnergyWarningValue.Value
                ? (Plugin.StatusEnergyWarningColor != null ? Plugin.StatusEnergyWarningColor.Value : Plugin.StatusHealthWarningColor.Value)
                : Plugin.StatusEnergyColor.Value;
            var energyColor = WithAlpha(energyBase, opacity);

            if (Plugin.StatusIndependentElementLayout != null && Plugin.StatusIndependentElementLayout.Value)
            {
                DrawIndependentPlayerStatusHud(
                    editing, scale, opacity,
                    showWeightElement, weight, showWeaponIdentity, showWeaponNameElement, weaponName,
                    showHealthElement, showHealthBar, showHealthIcon, showHealthValue, hpRatio, hpLineColor, healthIconColor, healthValueColor, dim,
                    showEnergyElement, energy, energyColor,
                    showHydrationElement, hydration, waterColor,
                    showAmmoInfo, showAmmoElement, showAmmoType, showCapacity, leadingZeros, mag, magazineCapacity,
                    showFireModeElement, fireMode, automaticFire,
                    showGrenadeElement, grenadeIconKind, white, muted);
                if (showHoldBreathElement)
                    DrawHoldBreathBar(editing, usePreviewData, data.HoldingBreath, data.OxygenCurrent, data.OxygenMaximum, scale, opacity);
                return;
            }

            _statusValueStyle.fontSize = Mathf.RoundToInt(13f * scale);
            _statusSmallStyle.fontSize = Mathf.RoundToInt(11f * scale);
            _statusTinyStyle.fontSize = Mathf.RoundToInt(9f * scale);
            _statusBoxValueStyle.fontSize = Mathf.RoundToInt(23f * scale);

            var weightFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultWeightOpacity);
            var weaponNameFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultWeaponNameOpacity);
            var healthBarFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultHealthBarOpacity);
            var healthValueFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultHealthValueOpacity);
            var energyFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultEnergyOpacity);
            var hydrationFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultHydrationOpacity);
            var ammoCountFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultAmmoCountOpacity);
            var ammoTypeFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultAmmoTypeOpacity);
            var fireModeFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultFireModeOpacity);
            var grenadeFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultGrenadeOpacity);

            if (showWeightElement)
            {
                var elementOpacity = opacity * weightFactor;
                var elementWhite = ScaleStatusColorAlpha(white, weightFactor);
                var weightArea = new Rect(x, y + 23f * scale, 50f * scale, 62f * scale);
                DrawWeightFillIcon(new Rect(weightArea.x + 10f * scale, weightArea.y + 2f * scale, 30f * scale, 30f * scale), weight, elementOpacity);
                _statusSmallStyle.alignment = TextAnchor.MiddleCenter;
                DrawLabelWithShadow(new Rect(weightArea.x - 2f * scale, weightArea.y + 34f * scale, weightArea.width + 4f * scale, 17f * scale), _cachedWeightText, _statusSmallStyle, elementWhite, elementOpacity, 1f * scale);
                _statusSmallStyle.alignment = TextAnchor.MiddleLeft;
            }

            if (showWeaponIdentity && showWeaponNameElement)
            {
                var elementOpacity = opacity * weaponNameFactor;
                var elementWhite = ScaleStatusColorAlpha(white, weaponNameFactor);
                var identityX = x + 56f * scale;
                var identityY = y;
                _statusSmallStyle.fontSize = Mathf.RoundToInt(11f * scale);
                var previousClipping = _statusSmallStyle.clipping;
                _statusSmallStyle.clipping = TextClipping.Clip;
                DrawLabelWithShadow(new Rect(identityX, identityY - 1f * scale, 244f * scale, 20f * scale),
                    string.IsNullOrWhiteSpace(weaponName) ? "WEAPON" : weaponName, _statusSmallStyle, elementWhite, elementOpacity, 1f * scale);
                _statusSmallStyle.clipping = previousClipping;
            }

            var track = new Rect(x + 56f * scale, y + 26f * scale, 244f * scale, Mathf.Max(2f, 2.5f * scale));
            if (showHealthBar)
            {
                var barOpacity = opacity * healthBarFactor;
                DrawSolid(track, ScaleStatusColorAlpha(dim, healthBarFactor));
                if (hpRatio > 0f)
                    DrawSolid(new Rect(track.x, track.y, track.width * hpRatio, track.height), ScaleStatusColorAlpha(hpLineColor, healthBarFactor));
                for (var i = 1; i < 5; i++)
                {
                    var tickX = track.x + track.width * (i / 5f);
                    DrawSolid(new Rect(tickX, track.y - 0.5f * scale, Mathf.Max(1f, 0.8f * scale), track.height + 1f * scale), WithAlpha(Color.black, barOpacity * 0.48f));
                }
            }

            var statsY = y + 36f * scale;
            if (showEnergyElement)
            {
                var elementOpacity = opacity * energyFactor;
                DrawCompactFilledStatusStat(x + 57f * scale, statsY, 64f * scale, scale, energy,
                    ScaleStatusColorAlpha(energyColor, energyFactor), _cachedEnergyText, true, elementOpacity);
            }
            if (showEnergyElement && showHydrationElement)
            {
                var dividerFactor = Mathf.Min(energyFactor, hydrationFactor);
                DrawSolid(new Rect(x + 124f * scale, y + 36f * scale, Mathf.Max(1f, scale), 18f * scale), ScaleStatusColorAlpha(divider, dividerFactor));
            }
            if (showHydrationElement)
            {
                var elementOpacity = opacity * hydrationFactor;
                DrawCompactFilledStatusStat(x + 131f * scale, statsY, 64f * scale, scale, hydration,
                    ScaleStatusColorAlpha(waterColor, hydrationFactor), _cachedHydrationText, false, elementOpacity);
            }
            if (showHydrationElement && showHealthDetails)
            {
                var dividerFactor = Mathf.Min(hydrationFactor, healthValueFactor);
                DrawSolid(new Rect(x + 198f * scale, y + 36f * scale, Mathf.Max(1f, scale), 18f * scale), ScaleStatusColorAlpha(divider, dividerFactor));
            }
            if (showHealthDetails)
            {
                DrawCompactStatusStat(x + 205f * scale, statsY, 92f * scale, scale,
                    ScaleStatusColorAlpha(healthIconColor, healthValueFactor),
                    ScaleStatusColorAlpha(healthValueColor, healthValueFactor),
                    _cachedHealthCompactText, _healthIconState, showHealthIcon, showHealthValue);
            }

            if (showAmmoInfo && (showAmmoElement || showFireModeElement))
            {
                var ammoY = y + 61f * scale;

                if (showAmmoElement)
                {
                    var countOpacity = opacity * ammoCountFactor;
                    var countWhite = ScaleStatusColorAlpha(white, ammoCountFactor);
                    var countTextColor = GetAmmoCountTextColor(countWhite);
                    var countRect = new Rect(x + 79f * scale, ammoY - 2f * scale, 66f * scale, 18f * scale);
                    DrawAmmoIcon(new Rect(x + 57f * scale, ammoY, 17f * scale, 17f * scale), countWhite);
                    DrawLabelWithShadow(countRect, _cachedStatusAmmoText, _statusSmallStyle, countTextColor, countOpacity, 1f * scale);

                    if (showAmmoType)
                    {
                        var typeOpacity = opacity * ammoTypeFactor;
                        var typeMuted = ScaleStatusColorAlpha(muted, ammoTypeFactor);
                        DrawLabelWithShadow(new Rect(x + 180f * scale, ammoY - 2f * scale, 119f * scale, 18f * scale),
                            string.IsNullOrWhiteSpace(_cachedStatusAmmoLabel) ? "AMMO" : _cachedStatusAmmoLabel,
                            _statusTinyStyle, typeMuted, typeOpacity, 1f * scale);
                    }
                }

                if (showFireModeElement)
                {
                    var bulletRect = new Rect(x + 148f * scale, ammoY, 26f * scale, 16f * scale);
                    DrawBulletIcon(bulletRect, ScaleStatusColorAlpha(white, fireModeFactor), automaticFire);
                }
            }

            var grenadeBox = new Rect(x + 310f * scale, y + 21f * scale, 50f * scale, 56f * scale);
            if (showGrenadeElement)
            {
                var elementOpacity = opacity * grenadeFactor;
                var elementWhite = ScaleStatusColorAlpha(white, grenadeFactor);
                var elementMuted = ScaleStatusColorAlpha(muted, grenadeFactor);
                DrawSolid(grenadeBox, WithAlpha(new Color(0.08f, 0.09f, 0.10f, 1f), elementOpacity * 0.78f));
                DrawOutlineRect(grenadeBox, Mathf.Max(1f, scale), WithAlpha(Color.white, elementOpacity * 0.08f));
                DrawGrenadeIcon(new Rect(grenadeBox.x + 4f * scale, grenadeBox.y + 4f * scale, 18f * scale, 18f * scale), elementWhite, grenadeIconKind);

                _statusBoxValueStyle.alignment = TextAnchor.MiddleCenter;
                DrawLabelWithShadow(new Rect(grenadeBox.x, grenadeBox.y + 2f * scale, grenadeBox.width, grenadeBox.height - 16f * scale), _cachedStatusGrenadeText, _statusBoxValueStyle, elementWhite, elementOpacity, 1f * scale);
                DrawSolid(new Rect(grenadeBox.x, grenadeBox.yMax - 14f * scale, grenadeBox.width, 14f * scale), WithAlpha(Color.white, elementOpacity * 0.07f));
                _statusTinyStyle.alignment = TextAnchor.MiddleCenter;
                DrawLabelWithShadow(new Rect(grenadeBox.x, grenadeBox.yMax - 14f * scale, grenadeBox.width, 13f * scale), _cachedStatusGrenadeLabel, _statusTinyStyle, elementMuted, elementOpacity, 1f * scale);
                _statusTinyStyle.alignment = TextAnchor.MiddleLeft;
            }

            if (showHoldBreathElement)
                DrawHoldBreathBar(editing, usePreviewData, data.HoldingBreath, data.OxygenCurrent, data.OxygenMaximum, scale, opacity);

            if (editing)
            {
                DrawEditOutline(bounds, scale);
                HandlePlayerStatusDrag(bounds);
                DrawElementLabel(new Vector2(bounds.center.x, bounds.y - 10f * scale), "COMPACT HUD", scale);
            }
        }

        private static void DrawTacticalGlassUnifiedHud(
            bool editing,
            Rect bounds,
            float scale,
            float opacity,
            bool showAmmoInfo,
            bool showAmmoElement,
            bool showAmmoType,
            bool showMagazineCapacity,
            bool leadingZeros,
            int magazineAmmo,
            int magazineCapacity,
            string fireMode,
            bool showFireModeElement,
            bool showGrenadeElement,
            GrenadeHudIconKind grenadeIconKind,
            Color white,
            Color muted)
        {
            var panel = new Rect(bounds.x, bounds.y, 216f * scale, 58f * scale);
            var backgroundVisible = Plugin.TacticalGlassBackgroundVisible == null || Plugin.TacticalGlassBackgroundVisible.Value;
            var backgroundOpacity = opacity * (Plugin.TacticalGlassBackgroundOpacity != null
                ? Mathf.Clamp01(Plugin.TacticalGlassBackgroundOpacity.Value)
                : 1f);

            if (backgroundVisible)
            {
                var surface = WithAlpha(new Color(0.045f, 0.050f, 0.055f, 1f), backgroundOpacity * 0.36f);
                var separator = WithAlpha(Color.white, backgroundOpacity * 0.055f);
                DrawSolid(panel, surface);
                DrawSolid(new Rect(panel.x + 9f * scale, panel.y + 39f * scale, panel.width - 18f * scale, Mathf.Max(1f, 1f * scale)), separator);
            }

            if (showAmmoInfo && showAmmoElement)
            {
                var countOpacity = opacity * Plugin.GetTacticalGlassElementOpacity(0);
                var capacityColor = WithAlpha(new Color(0.90f, 0.91f, 0.92f, 1f), countOpacity * 0.92f);
                var countSecondary = WithAlpha(new Color(0.72f, 0.74f, 0.77f, 1f), countOpacity * 0.86f);
                var currentAmmoColor = WithAlpha(Color.white, countOpacity);

                if (Plugin.StatusLowAmmoWarningEnabled != null && Plugin.StatusLowAmmoWarningEnabled.Value)
                {
                    currentAmmoColor = GetAmmoCountTextColor(currentAmmoColor);
                }
                else if (magazineCapacity > 0)
                {
                    var ratio = Mathf.Clamp01(magazineAmmo / (float)Mathf.Max(1, magazineCapacity));
                    if (ratio <= 0.10f)
                        currentAmmoColor = WithAlpha(new Color(1.00f, 0.30f, 0.24f, 1f), countOpacity);
                    else if (ratio <= 0.30f)
                        currentAmmoColor = WithAlpha(new Color(1.00f, 0.72f, 0.22f, 1f), countOpacity);
                }

                var currentText = _cachedStatusMagText;
                _statusBoxValueStyle.fontSize = Mathf.RoundToInt(27f * scale);
                _statusBoxValueStyle.alignment = TextAnchor.MiddleLeft;
                DrawLabelWithShadow(new Rect(panel.x + 10f * scale, panel.y + 1f * scale, 55f * scale, 27f * scale), currentText, _statusBoxValueStyle, currentAmmoColor, countOpacity, 1.15f * scale);

                if (showMagazineCapacity)
                {
                    var capacityText = _cachedStatusCapacityText;
                    _statusSmallStyle.fontSize = Mathf.RoundToInt(11f * scale);
                    _statusSmallStyle.alignment = TextAnchor.MiddleLeft;
                    DrawLabelWithShadow(new Rect(panel.x + 64f * scale, panel.y + 8f * scale, 12f * scale, 14f * scale), "/", _statusSmallStyle, countSecondary, countOpacity, 1.0f * scale);

                    _statusSmallStyle.fontSize = Mathf.RoundToInt(14f * scale);
                    DrawLabelWithShadow(new Rect(panel.x + 78f * scale, panel.y + 5f * scale, 54f * scale, 18f * scale), capacityText, _statusSmallStyle, capacityColor, countOpacity, 1.0f * scale);
                }
            }

            if (showAmmoInfo && showAmmoType)
            {
                var typeOpacity = opacity * Plugin.GetTacticalGlassElementOpacity(1);
                var typeSecondary = WithAlpha(new Color(0.72f, 0.74f, 0.77f, 1f), typeOpacity * 0.86f);
                _statusTinyStyle.fontSize = Mathf.RoundToInt(8f * scale);
                _statusTinyStyle.alignment = TextAnchor.MiddleLeft;
                var ammoTypeText = _cachedStatusAmmoLabelUpper;
                DrawLabelWithShadow(new Rect(panel.x + 11f * scale, panel.y + 27f * scale, 126f * scale, 10f * scale), ammoTypeText, _statusTinyStyle, typeSecondary, typeOpacity, 1.0f * scale);
            }

            if (showFireModeElement)
            {
                var fireOpacity = opacity * Plugin.GetTacticalGlassElementOpacity(2);
                var fireSecondary = WithAlpha(new Color(0.72f, 0.74f, 0.77f, 1f), fireOpacity * 0.86f);
                _statusTinyStyle.fontSize = Mathf.RoundToInt(9f * scale);
                _statusTinyStyle.alignment = TextAnchor.MiddleRight;
                var modeText = string.IsNullOrEmpty(fireMode) ? "AUTO" : fireMode;
                DrawLabelWithShadow(new Rect(panel.x + 143f * scale, panel.y + 9f * scale, 62f * scale, 13f * scale), modeText, _statusTinyStyle, fireSecondary, fireOpacity, 1.0f * scale);
                _statusTinyStyle.alignment = TextAnchor.MiddleLeft;
            }

            if (showGrenadeElement)
            {
                var grenadeOpacity = opacity * Plugin.GetTacticalGlassElementOpacity(3);
                var grenadeWhite = WithAlpha(Color.white, grenadeOpacity);
                var grenadeSecondary = WithAlpha(new Color(0.72f, 0.74f, 0.77f, 1f), grenadeOpacity * 0.86f);
                DrawGrenadeIcon(new Rect(panel.x + 11f * scale, panel.y + 44f * scale, 10f * scale, 10f * scale), grenadeWhite, grenadeIconKind);
                _statusSmallStyle.fontSize = Mathf.RoundToInt(10f * scale);
                _statusSmallStyle.alignment = TextAnchor.MiddleLeft;
                DrawLabelWithShadow(new Rect(panel.x + 25f * scale, panel.y + 41f * scale, 25f * scale, 15f * scale), _cachedStatusGrenadeText, _statusSmallStyle, grenadeWhite, grenadeOpacity, 1.0f * scale);

                _statusTinyStyle.fontSize = Mathf.RoundToInt(7f * scale);
                _statusTinyStyle.alignment = TextAnchor.MiddleLeft;
                var grenadeLabel = _cachedStatusGrenadeLabel;
                DrawLabelWithShadow(new Rect(panel.x + 48f * scale, panel.y + 43f * scale, 154f * scale, 11f * scale), grenadeLabel, _statusTinyStyle, grenadeSecondary, grenadeOpacity, 1.0f * scale);
            }

            if (editing)
            {
                DrawEditOutline(panel, scale);
                HandlePlayerStatusDrag(panel);
                DrawElementLabel(new Vector2(panel.center.x, panel.y - 10f * scale), "TACTICAL GLASS", scale);
            }
        }

        private static void DrawCompactFilledStatusStat(float x, float y, float width, float scale, float currentValue, Color fillColor, string value, bool energy, float opacity)
        {
            const float iconSize = 18f;
            var iconRect = new Rect(x, y - 1f * scale, iconSize * scale, iconSize * scale);
            if (energy)
                DrawEnergyFillIcon(iconRect, currentValue, fillColor, opacity);
            else
                DrawHydrationFillIcon(iconRect, currentValue, fillColor, opacity);
            DrawLabelWithShadow(new Rect(x + 22f * scale, y - 3f * scale, width - 22f * scale, 18f * scale), value, _statusValueStyle, fillColor, 1f, 1f * scale);
        }

        private static void DrawCompactStatusStat(float x, float y, float width, float scale, Color iconColor, Color valueColor, string value, HealthIconVisualState healthState, bool showIcon = true, bool showValue = true)
        {
            const float iconSize = 18f;
            if (showIcon)
                DrawHealthIcon(new Rect(x, y - 1f * scale, iconSize * scale, iconSize * scale), iconColor, healthState);
            if (showValue)
                DrawLabelWithShadow(new Rect(x + 22f * scale, y - 3f * scale, width - 22f * scale, 18f * scale), value, _statusValueStyle, valueColor, 1f, 1f * scale);
        }

        private static Color GetAmmoCountTextColor(Color normalColor)
        {
            if (!_statusLowAmmoWarningActive)
                return normalColor;

            var color = Plugin.StatusLowAmmoWarningColor != null
                ? Plugin.StatusLowAmmoWarningColor.Value
                : new Color(1f, 0.22f, 0.18f, 1f);
            color.a *= normalColor.a;
            return color;
        }

        private static bool IsAutomaticFireMode(string fireMode)
        {
            if (string.IsNullOrEmpty(fireMode))
                return false;
            return fireMode.IndexOf("AUTO", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   fireMode.IndexOf("FULL", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string GetCachedFireModeText(string fireMode)
        {
            var source = fireMode ?? string.Empty;
            if (!string.Equals(_cachedFireModeSource, source, StringComparison.Ordinal))
            {
                _cachedFireModeSource = source;
                var value = source.Trim().ToUpperInvariant();
                _cachedFireModeText = string.IsNullOrEmpty(value) ? "AUTO" : value;
            }
            return _cachedFireModeText;
        }

        private static void UpdateHealthIconState(float hpCurrent)
        {
            var now = Time.unscaledTime;
            if (!float.IsNaN(_lastObservedHealthForIcon))
            {
                var delta = hpCurrent - _lastObservedHealthForIcon;

                if (delta > 0.05f)
                {
                    _healthIconState = HealthIconVisualState.Healing;
                    _healthIconStateUntil = now + 0.90f;
                }
                else if (delta < -0.05f)
                {
                    _healthIconState = HealthIconVisualState.Damaged;
                    _healthIconStateUntil = now + 1.10f;
                }
            }

            _lastObservedHealthForIcon = hpCurrent;
            if (_healthIconState != HealthIconVisualState.Normal && now > _healthIconStateUntil)
                _healthIconState = HealthIconVisualState.Normal;
        }

        private static void ResetHealthIconState()
        {
            _lastObservedHealthForIcon = float.NaN;
            _healthIconStateUntil = 0f;
            _healthIconState = HealthIconVisualState.Normal;
        }

        private static void EnsureStatusStyles()
        {
            if (_statusValueStyle != null)
                return;
            _statusValueStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
            _statusSmallStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
            _statusTinyStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
            _statusBoxValueStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
        }

        private static void RefreshStatusTextCache(float hp, float hpMax, float weight, float hydration, float energy,
            bool showMaxHealth, int grenadeCount, string grenadeLabel, int mag, int magazineCapacity, string ammoLabel, bool showCapacity, bool leadingZeros)
        {
            var hpCurrent = Mathf.RoundToInt(hp);
            var hpMaximum = Mathf.RoundToInt(hpMax);
            var water = Mathf.RoundToInt(hydration);
            var food = Mathf.RoundToInt(energy);
            var weightTenths = Mathf.RoundToInt(weight * 10f);

            if (_cachedHpCurrent != hpCurrent || _cachedHpMaximum != hpMaximum || _cachedShowMaxHealth != showMaxHealth)
            {
                _cachedHpCurrent = hpCurrent;
                _cachedHpMaximum = hpMaximum;
                _cachedShowMaxHealth = showMaxHealth;
                _cachedHpText = showMaxHealth
                    ? HudNumericTextCache.Plain(hpCurrent) + "/" + HudNumericTextCache.Plain(hpMaximum)
                    : HudNumericTextCache.Plain(hpCurrent);
                _cachedHealthCompactText = _cachedHpText;
            }

            if (_cachedHydration != water)
            {
                _cachedHydration = water;
                _cachedHydrationText = HudNumericTextCache.Plain(Math.Max(0, water));
            }

            if (_cachedEnergy != food)
            {
                _cachedEnergy = food;
                _cachedEnergyText = HudNumericTextCache.Plain(Math.Max(0, food));
            }

            if (_cachedWeightTenths != weightTenths)
            {
                _cachedWeightTenths = weightTenths;
                _cachedWeightText = (weightTenths / 10f).ToString("0.0") + " kg";
            }

            RefreshCombatHudTextCache(grenadeCount, grenadeLabel, mag, magazineCapacity, ammoLabel, showCapacity, leadingZeros);
        }

        private static void RefreshCombatHudTextCache(int grenadeCount, string grenadeLabel, int mag, int magazineCapacity, string ammoLabel, bool showCapacity, bool leadingZeros)
        {
            if (_cachedStatusGrenadeCount != grenadeCount)
            {
                _cachedStatusGrenadeCount = grenadeCount;
                _cachedStatusGrenadeText = HudNumericTextCache.Plain(Math.Max(0, grenadeCount));
            }

            var rawGrenadeLabel = grenadeLabel ?? string.Empty;
            if (!string.Equals(_cachedStatusGrenadeRawLabel, rawGrenadeLabel, StringComparison.Ordinal))
            {
                _cachedStatusGrenadeRawLabel = rawGrenadeLabel;
                var compactGrenadeLabel = !string.IsNullOrWhiteSpace(rawGrenadeLabel)
                    ? rawGrenadeLabel.Trim().ToUpperInvariant()
                    : string.Empty;
                if (compactGrenadeLabel.Length > 4)
                    compactGrenadeLabel = compactGrenadeLabel.Substring(0, 4);
                _cachedStatusGrenadeLabel = compactGrenadeLabel;
            }

            var carriedMode = IsCarriedAmmoCounterMode();
            if (_cachedStatusMag != mag || _cachedStatusCapacity != magazineCapacity || _cachedWeaponLeadingZeros != leadingZeros || _cachedWeaponShowCapacity != showCapacity || _cachedAmmoCounterCarriedMode != carriedMode)
            {
                _cachedAmmoCounterCarriedMode = carriedMode;
                _cachedStatusMag = mag;
                _cachedStatusCapacity = magazineCapacity;
                _cachedWeaponLeadingZeros = leadingZeros;
                _cachedWeaponShowCapacity = showCapacity;
                var magText = FormatCompactAmmoCount(mag, leadingZeros);
                var capacityText = magazineCapacity > 0 || carriedMode ? FormatCompactAmmoCount(magazineCapacity, leadingZeros) : "--";
                _cachedStatusMagText = magText;
                _cachedStatusCapacityText = capacityText;
                _cachedStatusAmmoText = showCapacity ? magText + " / " + capacityText : magText;
            }

            var rawAmmoLabel = ammoLabel ?? string.Empty;
            if (!string.Equals(_cachedStatusAmmoLabel, rawAmmoLabel, StringComparison.Ordinal))
            {
                _cachedStatusAmmoLabel = rawAmmoLabel;
                _cachedStatusAmmoLabelUpper = string.IsNullOrWhiteSpace(rawAmmoLabel)
                    ? string.Empty
                    : rawAmmoLabel.Trim().ToUpperInvariant();
            }
        }

        private static string FormatCompactAmmoCount(int value, bool leadingZeros)
        {
            value = Math.Max(0, value);
            return HudNumericTextCache.Ammo(value, leadingZeros);
        }

        private static void DrawEditOutline(Rect rect, float scale)
        {
            var color = WithAlpha(Color.white, 0.35f);
            DrawOutlineRect(rect, Mathf.Max(1f, scale), color);
        }
    }
}
