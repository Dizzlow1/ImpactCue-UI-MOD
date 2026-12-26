using System;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static Rect _independentHealthBarBounds;
        private static Rect _independentHealthValueBounds;
        private static Rect _independentEnergyBounds;
        private static Rect _independentHydrationBounds;
        private static Rect _independentWeightBounds;
        private static Rect _independentAmmoCountBounds;
        private static Rect _independentAmmoTypeBounds;
        private static Rect _independentFireModeBounds;
        private static Rect _independentGrenadeBounds;
        private static Rect _independentWeaponNameBounds;

        private static void DrawIndependentPlayerStatusHud(
            bool editing,
            float baseScale,
            float opacity,
            bool showWeightElement,
            float weight,
            bool showWeaponIdentity,
            bool showWeaponNameElement,
            string weaponName,
            bool showHealthElement,
            bool showHealthBar,
            bool showHealthIcon,
            bool showHealthValue,
            float hpRatio,
            Color hpLineColor,
            Color healthIconColor,
            Color healthValueColor,
            Color dim,
            bool showEnergyElement,
            float energy,
            Color energyColor,
            bool showHydrationElement,
            float hydration,
            Color waterColor,
            bool showAmmoInfo,
            bool showAmmoElement,
            bool showAmmoType,
            bool showMagazineCapacity,
            bool leadingZeros,
            int magazineAmmo,
            int magazineCapacity,
            bool showFireModeElement,
            string fireMode,
            bool automaticFire,
            bool showGrenadeElement,
            GrenadeHudIconKind grenadeIconKind,
            Color white,
            Color muted)
        {
            if (showWeightElement)
                DrawIndependentWeight(editing, baseScale, opacity, white, weight);

            if (showWeaponIdentity && showWeaponNameElement)
                DrawIndependentWeaponName(editing, baseScale, opacity, white, weaponName);

            if (showHealthElement && (showHealthBar || showHealthIcon || showHealthValue))
                DrawIndependentHealth(editing, baseScale, opacity, hpRatio, hpLineColor, healthIconColor, healthValueColor, dim, showHealthBar, showHealthIcon, showHealthValue);

            if (showEnergyElement)
                DrawIndependentEnergy(editing, baseScale, opacity, energy, energyColor);

            if (showHydrationElement)
                DrawIndependentHydration(editing, baseScale, opacity, hydration, waterColor);

            if (showAmmoInfo && showAmmoElement)
                DrawIndependentAmmo(editing, baseScale, opacity, white, muted, showAmmoType, showMagazineCapacity, leadingZeros, magazineAmmo, magazineCapacity);

            if (showAmmoInfo && showFireModeElement)
                DrawIndependentFireMode(editing, baseScale, opacity, white, muted, fireMode, automaticFire);

            if (showGrenadeElement)
                DrawIndependentGrenade(editing, baseScale, opacity, white, muted, grenadeIconKind);

            if (editing)
            {
                if (showFireModeElement && showAmmoInfo)
                    HandlePlayerStatusElementDrag(_independentFireModeBounds, DragTarget.PlayerStatusFireMode,
                        Plugin.StatusFireModeX, Plugin.StatusFireModeY, Plugin.StatusFireModeScale, LocalizedCompactHudSetting("Show Fire Mode"));
                if (showEnergyElement)
                    HandlePlayerStatusElementDrag(_independentEnergyBounds, DragTarget.PlayerStatusEnergy,
                        Plugin.StatusEnergyX, Plugin.StatusEnergyY, Plugin.StatusEnergyScale, LocalizedCompactHudSetting("Show Energy"));
                if (showHydrationElement)
                    HandlePlayerStatusElementDrag(_independentHydrationBounds, DragTarget.PlayerStatusHydration,
                        Plugin.StatusHydrationX, Plugin.StatusHydrationY, Plugin.StatusHydrationScale, LocalizedCompactHudSetting("Show Hydration"));
                if (showGrenadeElement)
                    HandlePlayerStatusElementDrag(_independentGrenadeBounds, DragTarget.PlayerStatusGrenade,
                        Plugin.StatusGrenadeX, Plugin.StatusGrenadeY, Plugin.StatusGrenadeScale, LocalizedCompactHudSetting("Show Grenade"));
                if (showWeightElement)
                    HandlePlayerStatusElementDrag(_independentWeightBounds, DragTarget.PlayerStatusWeight,
                        Plugin.StatusWeightX, Plugin.StatusWeightY, Plugin.StatusWeightScale, LocalizedCompactHudSetting("Show Weight"));
                if (showWeaponIdentity && showWeaponNameElement)
                    HandlePlayerStatusElementDrag(_independentWeaponNameBounds, DragTarget.PlayerStatusWeaponName,
                        Plugin.StatusWeaponNameX, Plugin.StatusWeaponNameY, Plugin.StatusWeaponNameScale, LocalizedCompactHudSetting("Show Weapon Name"));
                if (showAmmoInfo && showAmmoElement)
                {
                    HandlePlayerStatusElementDrag(_independentAmmoCountBounds, DragTarget.PlayerStatusAmmoCount,
                        Plugin.StatusAmmoCountX, Plugin.StatusAmmoCountY, Plugin.StatusAmmoCountScale, LocalizedCompactHudSetting("Show Ammo"));
                    if (showAmmoType)
                        HandlePlayerStatusElementDrag(_independentAmmoTypeBounds, DragTarget.PlayerStatusAmmoType,
                            Plugin.StatusAmmoTypeX, Plugin.StatusAmmoTypeY, Plugin.StatusAmmoTypeScale, LocalizedCompactHudSetting("Show Ammo"));
                }
                if (showHealthElement)
                {
                    if (showHealthIcon || showHealthValue)
                        HandlePlayerStatusElementDrag(_independentHealthValueBounds, DragTarget.PlayerStatusHealthValue,
                            Plugin.StatusHealthValueX, Plugin.StatusHealthValueY, Plugin.StatusHealthValueScale, LocalizedCompactHudSetting("Show Health"));
                    if (showHealthBar)
                        HandlePlayerStatusElementDrag(_independentHealthBarBounds, DragTarget.PlayerStatusHealthBar,
                            Plugin.StatusHealthBarX, Plugin.StatusHealthBarY, Plugin.StatusHealthBarScale, LocalizedCompactHudSetting("Show Health Bar"));
                }
            }
        }

        private static void DrawIndependentTacticalGlassHud(
            bool editing,
            float baseScale,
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
            if (showAmmoInfo && (showAmmoElement || showAmmoType))
                DrawIndependentTacticalGlassAmmo(editing, baseScale, opacity, showAmmoElement, showAmmoType, showMagazineCapacity, leadingZeros, magazineAmmo, magazineCapacity);

            if (showAmmoInfo && showFireModeElement)
                DrawIndependentTacticalGlassFireMode(editing, baseScale, opacity, fireMode);

            if (showGrenadeElement)
                DrawIndependentTacticalGlassGrenade(editing, baseScale, opacity, grenadeIconKind);

            if (!editing)
                return;

            var parts = Plugin.TacticalGlassParts;
            if (parts == null || parts.Length < 4)
                return;

            if (showAmmoInfo && showAmmoElement)
                HandlePlayerStatusElementDrag(_independentAmmoCountBounds, DragTarget.PlayerStatusAmmoCount,
                    parts[0].X, parts[0].Y, parts[0].Scale, "13.4 Tactical Glass");

            if (showAmmoInfo && showAmmoType)
                HandlePlayerStatusElementDrag(_independentAmmoTypeBounds, DragTarget.PlayerStatusAmmoType,
                    parts[1].X, parts[1].Y, parts[1].Scale, "13.4 Tactical Glass");

            if (showAmmoInfo && showFireModeElement)
                HandlePlayerStatusElementDrag(_independentFireModeBounds, DragTarget.PlayerStatusFireMode,
                    parts[2].X, parts[2].Y, parts[2].Scale, "13.4 Tactical Glass");

            if (showGrenadeElement)
                HandlePlayerStatusElementDrag(_independentGrenadeBounds, DragTarget.PlayerStatusGrenade,
                    parts[3].X, parts[3].Y, parts[3].Scale, "13.4 Tactical Glass");
        }

        private static void DrawIndependentTacticalGlassAmmo(
            bool editing,
            float baseScale,
            float opacity,
            bool showAmmoCount,
            bool showAmmoType,
            bool showMagazineCapacity,
            bool leadingZeros,
            int magazineAmmo,
            int magazineCapacity)
        {
            var parts = Plugin.TacticalGlassParts;
            if (parts == null || parts.Length < 2)
                return;

            if (showAmmoCount)
            {
                var countPart = parts[0];
                var scale = GetStatusElementScale(baseScale, countPart.Scale);
                var p = GetStatusElementPosition(countPart.X, countPart.Y);
                var bounds = new Rect(p.x, p.y, 132f * scale, 31f * scale);
                _independentAmmoCountBounds = bounds;
                var elementOpacity = opacity * Plugin.GetTacticalGlassElementOpacity(0);

                var surface = WithAlpha(new Color(0.045f, 0.050f, 0.055f, 1f), elementOpacity * 0.28f);
                var secondary = WithAlpha(new Color(0.72f, 0.74f, 0.77f, 1f), elementOpacity * 0.86f);
                var capacityColor = WithAlpha(new Color(0.90f, 0.91f, 0.92f, 1f), elementOpacity * 0.92f);
                var currentAmmoColor = WithAlpha(Color.white, elementOpacity);

                if (Plugin.StatusLowAmmoWarningEnabled != null && Plugin.StatusLowAmmoWarningEnabled.Value)
                {
                    currentAmmoColor = GetAmmoCountTextColor(currentAmmoColor);
                }
                else if (magazineCapacity > 0)
                {
                    var ratio = Mathf.Clamp01(magazineAmmo / (float)Mathf.Max(1, magazineCapacity));
                    if (ratio <= 0.10f)
                        currentAmmoColor = WithAlpha(new Color(1.00f, 0.30f, 0.24f, 1f), elementOpacity);
                    else if (ratio <= 0.30f)
                        currentAmmoColor = WithAlpha(new Color(1.00f, 0.72f, 0.22f, 1f), elementOpacity);
                }

                DrawSolid(bounds, surface);

                var currentText = _cachedStatusMagText;
                _statusBoxValueStyle.fontSize = Mathf.RoundToInt(27f * scale);
                _statusBoxValueStyle.alignment = TextAnchor.MiddleLeft;
                DrawLabelWithShadow(new Rect(bounds.x + 7f * scale, bounds.y - 1f * scale, 52f * scale, 29f * scale), currentText, _statusBoxValueStyle, currentAmmoColor, elementOpacity, 1.15f * scale);

                if (showMagazineCapacity)
                {
                    var capacityText = _cachedStatusCapacityText;
                    _statusSmallStyle.fontSize = Mathf.RoundToInt(11f * scale);
                    _statusSmallStyle.alignment = TextAnchor.MiddleLeft;
                    DrawLabelWithShadow(new Rect(bounds.x + 58f * scale, bounds.y + 7f * scale, 12f * scale, 14f * scale), "/", _statusSmallStyle, secondary, elementOpacity, 1.0f * scale);

                    _statusSmallStyle.fontSize = Mathf.RoundToInt(14f * scale);
                    DrawLabelWithShadow(new Rect(bounds.x + 72f * scale, bounds.y + 4f * scale, 54f * scale, 18f * scale), capacityText, _statusSmallStyle, capacityColor, elementOpacity, 1.0f * scale);
                }

                DrawIndependentStatusEditVisual(editing, bounds, scale, "AMMO COUNT");
            }
            else
            {
                _independentAmmoCountBounds = new Rect();
            }

            if (showAmmoType)
            {
                var typePart = parts[1];
                var typeScale = GetStatusElementScale(baseScale, typePart.Scale);
                var typePosition = GetStatusElementPosition(typePart.X, typePart.Y);
                var typeOpacity = opacity * Plugin.GetTacticalGlassElementOpacity(1);
                var typeMuted = WithAlpha(new Color(0.72f, 0.74f, 0.77f, 1f), typeOpacity * 0.86f);
                _independentAmmoTypeBounds = new Rect(typePosition.x, typePosition.y, 132f * typeScale, 15f * typeScale);
                _statusTinyStyle.fontSize = Mathf.RoundToInt(8f * typeScale);
                _statusTinyStyle.alignment = TextAnchor.MiddleLeft;
                var ammoTypeText = _cachedStatusAmmoLabelUpper;
                DrawLabelWithShadow(_independentAmmoTypeBounds, ammoTypeText, _statusTinyStyle, typeMuted, typeOpacity, 1.0f * typeScale);
                DrawIndependentStatusEditVisual(editing, _independentAmmoTypeBounds, typeScale, "AMMO TYPE");
            }
            else
            {
                _independentAmmoTypeBounds = new Rect();
            }
        }

        private static void DrawIndependentTacticalGlassFireMode(bool editing, float baseScale, float opacity, string fireMode)
        {
            var parts = Plugin.TacticalGlassParts;
            if (parts == null || parts.Length < 3)
                return;

            var part = parts[2];
            var scale = GetStatusElementScale(baseScale, part.Scale);
            var p = GetStatusElementPosition(part.X, part.Y);
            var bounds = new Rect(p.x, p.y, 68f * scale, 16f * scale);
            _independentFireModeBounds = bounds;
            var elementOpacity = opacity * Plugin.GetTacticalGlassElementOpacity(2);
            var muted = WithAlpha(new Color(0.72f, 0.74f, 0.77f, 1f), elementOpacity * 0.86f);

            _statusTinyStyle.fontSize = Mathf.RoundToInt(9f * scale);
            _statusTinyStyle.alignment = TextAnchor.MiddleRight;
            var modeText = string.IsNullOrEmpty(fireMode) ? "AUTO" : fireMode;
            DrawLabelWithShadow(bounds, modeText, _statusTinyStyle, muted, elementOpacity, 1.0f * scale);
            _statusTinyStyle.alignment = TextAnchor.MiddleLeft;

            DrawIndependentStatusEditVisual(editing, bounds, scale, "FIRE MODE");
        }

        private static void DrawIndependentTacticalGlassGrenade(bool editing, float baseScale, float opacity, GrenadeHudIconKind grenadeIconKind)
        {
            var parts = Plugin.TacticalGlassParts;
            if (parts == null || parts.Length < 4)
                return;

            var part = parts[3];
            var scale = GetStatusElementScale(baseScale, part.Scale);
            var p = GetStatusElementPosition(part.X, part.Y);
            var bounds = new Rect(p.x, p.y, 122f * scale, 20f * scale);
            _independentGrenadeBounds = bounds;
            var elementOpacity = opacity * Plugin.GetTacticalGlassElementOpacity(3);

            var white = WithAlpha(Color.white, elementOpacity);
            var surface = WithAlpha(new Color(0.045f, 0.050f, 0.055f, 1f), elementOpacity * 0.20f);
            var secondary = WithAlpha(new Color(0.72f, 0.74f, 0.77f, 1f), elementOpacity * 0.86f);
            DrawSolid(bounds, surface);
            DrawGrenadeIcon(new Rect(bounds.x + 5f * scale, bounds.y + 5f * scale, 10f * scale, 10f * scale), white, grenadeIconKind);

            _statusSmallStyle.fontSize = Mathf.RoundToInt(10f * scale);
            _statusSmallStyle.alignment = TextAnchor.MiddleLeft;
            DrawLabelWithShadow(new Rect(bounds.x + 19f * scale, bounds.y + 2f * scale, 24f * scale, 16f * scale), _cachedStatusGrenadeText, _statusSmallStyle, white, elementOpacity, 1.0f * scale);

            _statusTinyStyle.fontSize = Mathf.RoundToInt(7f * scale);
            _statusTinyStyle.alignment = TextAnchor.MiddleLeft;
            var grenadeLabel = _cachedStatusGrenadeLabel;
            DrawLabelWithShadow(new Rect(bounds.x + 43f * scale, bounds.y + 3f * scale, bounds.width - 47f * scale, 14f * scale), grenadeLabel, _statusTinyStyle, secondary, elementOpacity, 1.0f * scale);

            DrawIndependentStatusEditVisual(editing, bounds, scale, "GRENADE");
        }

        private static float GetStatusElementScale(float baseScale, ConfigEntry<float> entry)
        {
            var local = entry != null ? HudScaleLimits.Clamp(entry.Value, HudScaleLimits.TacticalElementMin, HudScaleLimits.TacticalElementMax) : 1f;
            return baseScale * local;
        }

        private static Vector2 GetStatusElementPosition(ConfigEntry<float> xEntry, ConfigEntry<float> yEntry)
        {
            return new Vector2(
                Mathf.Clamp01(xEntry != null ? xEntry.Value : 0f) * Screen.width,
                Mathf.Clamp01(yEntry != null ? yEntry.Value : 0f) * Screen.height);
        }

        private static Color ScaleStatusColorAlpha(Color color, float multiplier)
        {
            color.a *= Mathf.Clamp01(multiplier);
            return color;
        }

        private static void DrawIndependentWeight(bool editing, float baseScale, float opacity, Color white, float weight)
        {
            var scale = GetStatusElementScale(baseScale, Plugin.StatusWeightScale);
            var p = GetStatusElementPosition(Plugin.StatusWeightX, Plugin.StatusWeightY);
            var bounds = new Rect(p.x, p.y, 50f * scale, 62f * scale);
            _independentWeightBounds = bounds;
            var factor = Plugin.GetDefaultElementOpacity(Plugin.DefaultWeightOpacity);
            var elementOpacity = opacity * factor;
            var elementWhite = ScaleStatusColorAlpha(white, factor);

            DrawWeightFillIcon(new Rect(bounds.x + 10f * scale, bounds.y + 2f * scale, 30f * scale, 30f * scale), weight, elementOpacity);
            _statusSmallStyle.fontSize = Mathf.RoundToInt(11f * scale);
            _statusSmallStyle.alignment = TextAnchor.MiddleCenter;
            DrawLabelWithShadow(new Rect(bounds.x - 2f * scale, bounds.y + 34f * scale, bounds.width + 4f * scale, 17f * scale), _cachedWeightText, _statusSmallStyle, elementWhite, elementOpacity, 1f * scale);
            _statusSmallStyle.alignment = TextAnchor.MiddleLeft;

            DrawIndependentStatusEditVisual(editing, bounds, scale, "WEIGHT");
        }

        private static void DrawIndependentWeaponName(bool editing, float baseScale, float opacity, Color white, string weaponName)
        {
            var scale = GetStatusElementScale(baseScale, Plugin.StatusWeaponNameScale);
            var p = GetStatusElementPosition(Plugin.StatusWeaponNameX, Plugin.StatusWeaponNameY);
            var bounds = new Rect(p.x, p.y, 244f * scale, 22f * scale);
            _independentWeaponNameBounds = bounds;
            var factor = Plugin.GetDefaultElementOpacity(Plugin.DefaultWeaponNameOpacity);
            var elementOpacity = opacity * factor;
            var elementWhite = ScaleStatusColorAlpha(white, factor);

            _statusSmallStyle.fontSize = Mathf.RoundToInt(11f * scale);
            var previousClipping = _statusSmallStyle.clipping;
            _statusSmallStyle.clipping = TextClipping.Clip;
            DrawLabelWithShadow(bounds, string.IsNullOrWhiteSpace(weaponName) ? "WEAPON" : weaponName, _statusSmallStyle, elementWhite, elementOpacity, 1f * scale);
            _statusSmallStyle.clipping = previousClipping;

            DrawIndependentStatusEditVisual(editing, bounds, scale, "WEAPON");
        }

        private static void DrawIndependentHealth(bool editing, float baseScale, float opacity, float hpRatio, Color hpLineColor, Color healthIconColor, Color healthValueColor, Color dim, bool showHealthBar, bool showHealthIcon, bool showHealthValue)
        {
            var barScale = GetStatusElementScale(baseScale, Plugin.StatusHealthBarScale);
            if (showHealthBar)
            {
                var barFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultHealthBarOpacity);
                var barOpacity = opacity * barFactor;
                var barPosition = GetStatusElementPosition(Plugin.StatusHealthBarX, Plugin.StatusHealthBarY);
                _independentHealthBarBounds = new Rect(barPosition.x, barPosition.y, 244f * barScale, Mathf.Max(8f, 8f * barScale));
                var track = new Rect(_independentHealthBarBounds.x, _independentHealthBarBounds.y, 244f * barScale, Mathf.Max(2f, 2.5f * barScale));

                DrawSolid(track, ScaleStatusColorAlpha(dim, barFactor));
                if (hpRatio > 0f)
                    DrawSolid(new Rect(track.x, track.y, track.width * hpRatio, track.height), ScaleStatusColorAlpha(hpLineColor, barFactor));
                for (var i = 1; i < 5; i++)
                {
                    var tickX = track.x + track.width * (i / 5f);
                    DrawSolid(new Rect(tickX, track.y - 0.5f * barScale, Mathf.Max(1f, 0.8f * barScale), track.height + 1f * barScale), WithAlpha(Color.black, barOpacity * 0.48f));
                }
            }

            var valueFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultHealthValueOpacity);
            var valueScale = GetStatusElementScale(baseScale, Plugin.StatusHealthValueScale);
            var valuePosition = GetStatusElementPosition(Plugin.StatusHealthValueX, Plugin.StatusHealthValueY);
            _independentHealthValueBounds = new Rect(valuePosition.x, valuePosition.y, 92f * valueScale, 20f * valueScale);
            _statusValueStyle.fontSize = Mathf.RoundToInt(13f * valueScale);
            if (showHealthIcon || showHealthValue)
            {
                DrawCompactStatusStat(valuePosition.x, valuePosition.y, 92f * valueScale, valueScale,
                    ScaleStatusColorAlpha(healthIconColor, valueFactor),
                    ScaleStatusColorAlpha(healthValueColor, valueFactor),
                    _cachedHealthCompactText, _healthIconState, showHealthIcon, showHealthValue);
            }

            if (showHealthBar)
                DrawIndependentStatusEditVisual(editing, _independentHealthBarBounds, barScale, "HEALTH BAR");
            if (showHealthIcon || showHealthValue)
                DrawIndependentStatusEditVisual(editing, _independentHealthValueBounds, valueScale, "HEALTH VALUE");
        }

        private static void DrawIndependentEnergy(bool editing, float baseScale, float opacity, float energy, Color energyColor)
        {
            var scale = GetStatusElementScale(baseScale, Plugin.StatusEnergyScale);
            var p = GetStatusElementPosition(Plugin.StatusEnergyX, Plugin.StatusEnergyY);
            var bounds = new Rect(p.x, p.y - 3f * scale, 70f * scale, 25f * scale);
            _independentEnergyBounds = bounds;
            var factor = Plugin.GetDefaultElementOpacity(Plugin.DefaultEnergyOpacity);
            var elementOpacity = opacity * factor;
            _statusValueStyle.fontSize = Mathf.RoundToInt(13f * scale);
            DrawCompactFilledStatusStat(p.x, p.y, 64f * scale, scale, energy, ScaleStatusColorAlpha(energyColor, factor), _cachedEnergyText, true, elementOpacity);

            DrawIndependentStatusEditVisual(editing, bounds, scale, "ENERGY");
        }

        private static void DrawIndependentHydration(bool editing, float baseScale, float opacity, float hydration, Color waterColor)
        {
            var scale = GetStatusElementScale(baseScale, Plugin.StatusHydrationScale);
            var p = GetStatusElementPosition(Plugin.StatusHydrationX, Plugin.StatusHydrationY);
            var bounds = new Rect(p.x, p.y - 3f * scale, 70f * scale, 25f * scale);
            _independentHydrationBounds = bounds;
            var factor = Plugin.GetDefaultElementOpacity(Plugin.DefaultHydrationOpacity);
            var elementOpacity = opacity * factor;
            _statusValueStyle.fontSize = Mathf.RoundToInt(13f * scale);
            DrawCompactFilledStatusStat(p.x, p.y, 64f * scale, scale, hydration, ScaleStatusColorAlpha(waterColor, factor), _cachedHydrationText, false, elementOpacity);

            DrawIndependentStatusEditVisual(editing, bounds, scale, "HYDRATION");
        }

        private static void DrawIndependentAmmo(bool editing, float baseScale, float opacity, Color white, Color muted, bool showAmmoType, bool showMagazineCapacity, bool leadingZeros, int magazineAmmo, int magazineCapacity)
        {
            var countFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultAmmoCountOpacity);
            var countOpacity = opacity * countFactor;
            var countWhite = ScaleStatusColorAlpha(white, countFactor);
            var countTextColor = GetAmmoCountTextColor(countWhite);
            var countScale = GetStatusElementScale(baseScale, Plugin.StatusAmmoCountScale);
            var countPosition = GetStatusElementPosition(Plugin.StatusAmmoCountX, Plugin.StatusAmmoCountY);
            _independentAmmoCountBounds = new Rect(countPosition.x, countPosition.y - 3f * countScale, 88f * countScale, 22f * countScale);
            _statusSmallStyle.fontSize = Mathf.RoundToInt(11f * countScale);
            DrawAmmoIcon(new Rect(countPosition.x, countPosition.y, 17f * countScale, 17f * countScale), countWhite);
            DrawLabelWithShadow(new Rect(countPosition.x + 22f * countScale, countPosition.y - 2f * countScale, 66f * countScale, 18f * countScale), _cachedStatusAmmoText, _statusSmallStyle, countTextColor, countOpacity, 1f * countScale);
            DrawIndependentStatusEditVisual(editing, _independentAmmoCountBounds, countScale, "AMMO COUNT");

            if (showAmmoType)
            {
                var typeFactor = Plugin.GetDefaultElementOpacity(Plugin.DefaultAmmoTypeOpacity);
                var typeOpacity = opacity * typeFactor;
                var typeMuted = ScaleStatusColorAlpha(muted, typeFactor);
                var typeScale = GetStatusElementScale(baseScale, Plugin.StatusAmmoTypeScale);
                var typePosition = GetStatusElementPosition(Plugin.StatusAmmoTypeX, Plugin.StatusAmmoTypeY);
                _independentAmmoTypeBounds = new Rect(typePosition.x, typePosition.y - 2f * typeScale, 119f * typeScale, 18f * typeScale);
                _statusTinyStyle.fontSize = Mathf.RoundToInt(9f * typeScale);
                DrawLabelWithShadow(new Rect(typePosition.x, typePosition.y - 2f * typeScale, 119f * typeScale, 18f * typeScale), string.IsNullOrWhiteSpace(_cachedStatusAmmoLabel) ? "AMMO" : _cachedStatusAmmoLabel, _statusTinyStyle, typeMuted, typeOpacity, 1f * typeScale);
                DrawIndependentStatusEditVisual(editing, _independentAmmoTypeBounds, typeScale, "AMMO TYPE");
            }
            else
            {
                _independentAmmoTypeBounds = new Rect();
            }
        }

        private static void DrawIndependentFireMode(bool editing, float baseScale, float opacity, Color white, Color muted, string fireMode, bool automaticFire)
        {
            var scale = GetStatusElementScale(baseScale, Plugin.StatusFireModeScale);
            var p = GetStatusElementPosition(Plugin.StatusFireModeX, Plugin.StatusFireModeY);
            var bounds = new Rect(p.x, p.y - 2f * scale, 30f * scale, 22f * scale);
            _independentFireModeBounds = bounds;
            var factor = Plugin.GetDefaultElementOpacity(Plugin.DefaultFireModeOpacity);
            DrawBulletIcon(new Rect(p.x + 2f * scale, p.y, 26f * scale, 16f * scale), ScaleStatusColorAlpha(white, factor), automaticFire);

            DrawIndependentStatusEditVisual(editing, bounds, scale, "FIRE MODE");
        }

        private static void DrawIndependentGrenade(bool editing, float baseScale, float opacity, Color white, Color muted, GrenadeHudIconKind grenadeIconKind)
        {
            var scale = GetStatusElementScale(baseScale, Plugin.StatusGrenadeScale);
            var p = GetStatusElementPosition(Plugin.StatusGrenadeX, Plugin.StatusGrenadeY);
            var bounds = new Rect(p.x, p.y, 50f * scale, 56f * scale);
            _independentGrenadeBounds = bounds;
            var factor = Plugin.GetDefaultElementOpacity(Plugin.DefaultGrenadeOpacity);
            var elementOpacity = opacity * factor;
            var elementWhite = ScaleStatusColorAlpha(white, factor);
            var elementMuted = ScaleStatusColorAlpha(muted, factor);

            DrawSolid(bounds, WithAlpha(new Color(0.08f, 0.09f, 0.10f, 1f), elementOpacity * 0.78f));
            DrawOutlineRect(bounds, Mathf.Max(1f, scale), WithAlpha(Color.white, elementOpacity * 0.08f));
            DrawGrenadeIcon(new Rect(bounds.x + 4f * scale, bounds.y + 4f * scale, 18f * scale, 18f * scale), elementWhite, grenadeIconKind);
            _statusBoxValueStyle.fontSize = Mathf.RoundToInt(23f * scale);
            _statusBoxValueStyle.alignment = TextAnchor.MiddleCenter;
            DrawLabelWithShadow(new Rect(bounds.x, bounds.y + 2f * scale, bounds.width, bounds.height - 16f * scale), _cachedStatusGrenadeText, _statusBoxValueStyle, elementWhite, elementOpacity, 1f * scale);
            DrawSolid(new Rect(bounds.x, bounds.yMax - 14f * scale, bounds.width, 14f * scale), WithAlpha(Color.white, elementOpacity * 0.07f));
            _statusTinyStyle.fontSize = Mathf.RoundToInt(9f * scale);
            _statusTinyStyle.alignment = TextAnchor.MiddleCenter;
            DrawLabelWithShadow(new Rect(bounds.x, bounds.yMax - 14f * scale, bounds.width, 13f * scale), _cachedStatusGrenadeLabel, _statusTinyStyle, elementMuted, elementOpacity, 1f * scale);
            _statusTinyStyle.alignment = TextAnchor.MiddleLeft;

            DrawIndependentStatusEditVisual(editing, bounds, scale, "GRENADE");
        }

        private static void DrawIndependentStatusEditVisual(bool editing, Rect bounds, float scale, string label)
        {
            if (!editing)
                return;

            DrawEditOutline(bounds, scale);
            DrawElementLabel(new Vector2(bounds.center.x, bounds.y - 9f * scale), label, scale);
        }
    }
}
