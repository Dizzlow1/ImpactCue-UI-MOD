using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static GUIStyle _currentWeaponHudNameStyle;
        private static string _currentWeaponCachedTemplateId = string.Empty;
        private static string _currentWeaponCachedWeaponName = string.Empty;
        private static Texture2D _currentWeaponCachedTexture;
        private static float _currentWeaponCachedAspect = 1f;
        private static Rect _currentWeaponCachedUv = new Rect(0f, 0f, 1f, 1f);
        private static bool _currentWeaponIconCacheValid;
        private static string _currentWeaponLabelLanguage = string.Empty;
        private static string _currentWeaponLabel = "CURRENT WEAPON";

        private static void DrawCurrentWeaponHud(bool editing, bool previewing)
        {
            if (!previewing && !HudTelemetryRuntime.CanRenderTacticalHudNow)
                return;

            var data = HudTelemetryRuntime.Snapshot;
            if (!previewing && !data.Valid)
                return;

            var weaponName = previewing ? "AKM" : data.CurrentHeldItemName;
            var templateId = previewing ? "59d6088586f774275f37482f" : data.CurrentHeldItemTemplateId;

            float weaponAspect;
            Rect weaponUv;
            var texture = ResolveCurrentWeaponHudTexture(templateId, weaponName, out weaponAspect, out weaponUv);

            var showName = Plugin.CurrentWeaponHudShowName != null && Plugin.CurrentWeaponHudShowName.Value;
            var showIcon = Plugin.CurrentWeaponHudShowIcon == null || Plugin.CurrentWeaponHudShowIcon.Value;
            if ((!showIcon && !showName || texture == null && (!showName || string.IsNullOrWhiteSpace(weaponName))) && !editing)
                return;

            var screenScale = GetScreenScale() * Mathf.Max(0.1f, Plugin.GlobalHudScale.Value);
            var localScale = Plugin.CurrentWeaponHudScale != null
                ? HudScaleLimits.Clamp(Plugin.CurrentWeaponHudScale.Value, HudScaleLimits.CurrentWeaponMin, HudScaleLimits.CurrentWeaponMax)
                : 1.00f;
            var scale = screenScale * localScale;
            var opacity = (Plugin.CurrentWeaponHudOpacity != null
                ? Mathf.Clamp01(Plugin.CurrentWeaponHudOpacity.Value)
                : 0.92f) * _frameGlobalOpacity;
            var color = Plugin.CurrentWeaponHudColor != null
                ? Plugin.CurrentWeaponHudColor.Value
                : Color.white;

            var iconHeight = showIcon ? 44f * scale : 0f;
            var iconWidth = 132f * scale;
            if (showIcon && texture != null && texture.width > 0 && texture.height > 0)
                iconWidth = Mathf.Clamp(iconHeight * weaponAspect, 34f * scale, 178f * scale);

            var showLabel = showName;
            var nameHeight = showLabel ? 18f * scale : 0f;
            var gap = showLabel && showIcon ? 3f * scale : 0f;
            var totalHeight = Mathf.Max(editing ? 18f * scale : 0f, iconHeight + gap + nameHeight);

            var x = Mathf.Clamp01(Plugin.CurrentWeaponHudX != null ? Plugin.CurrentWeaponHudX.Value : 0.775f) * Screen.width;
            var y = Mathf.Clamp01(Plugin.CurrentWeaponHudY != null ? Plugin.CurrentWeaponHudY.Value : 0.800f) * Screen.height;
            x = Mathf.Clamp(x, 0f, Mathf.Max(0f, Screen.width - iconWidth));
            y = Mathf.Clamp(y, 0f, Mathf.Max(0f, Screen.height - totalHeight));

            var iconRect = new Rect(x, y, iconWidth, iconHeight);
            var bounds = new Rect(x, y, iconWidth, totalHeight);

            if (showIcon && texture != null)
                DrawCurrentWeaponTexture(iconRect, texture, weaponUv, WithAlpha(color, opacity));
            else if (showIcon && editing)
                DrawOutlineRect(iconRect, Mathf.Max(1f, scale), WithAlpha(Color.white, 0.28f));

            if (showLabel)
            {
                EnsureCurrentWeaponHudNameStyle();
                _currentWeaponHudNameStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(10f * scale));
                _currentWeaponHudNameStyle.alignment = TextAnchor.MiddleCenter;
                var label = string.IsNullOrWhiteSpace(weaponName) ? GetCurrentWeaponHudLabel() : weaponName;
                DrawLabelWithShadow(
                    new Rect(x - 10f * scale, y + iconHeight + gap, iconWidth + 20f * scale, Mathf.Max(nameHeight, 16f * scale)),
                    label,
                    _currentWeaponHudNameStyle,
                    WithAlpha(Color.white, opacity),
                    opacity,
                    Mathf.Max(1f, scale));
            }

            if (editing)
            {
                DrawEditOutline(bounds, scale);
                DrawElementLabel(new Vector2(bounds.center.x, bounds.y - 9f * scale), GetCurrentWeaponHudLabel(), scale);
                HandleCurrentWeaponHudDrag(bounds);
            }
        }


        private static string GetCurrentWeaponHudLabel()
        {
            var language = LocalizationManager.ActiveLanguageCode ?? string.Empty;
            if (!string.Equals(_currentWeaponLabelLanguage, language, System.StringComparison.Ordinal))
            {
                _currentWeaponLabelLanguage = language;
                _currentWeaponLabel = LocalizationManager.GetUiText("hud.current_weapon.label", "CURRENT WEAPON");
            }
            return _currentWeaponLabel;
        }

        private static Texture2D ResolveCurrentWeaponHudTexture(string templateId, string weaponName, out float aspect, out Rect uv)
        {
            var normalizedTemplate = templateId ?? string.Empty;
            var normalizedName = weaponName ?? string.Empty;
            if (_currentWeaponIconCacheValid &&
                string.Equals(_currentWeaponCachedTemplateId, normalizedTemplate, System.StringComparison.Ordinal) &&
                string.Equals(_currentWeaponCachedWeaponName, normalizedName, System.StringComparison.Ordinal))
            {
                aspect = _currentWeaponCachedAspect;
                uv = _currentWeaponCachedUv;
                return _currentWeaponCachedTexture;
            }

            _currentWeaponCachedTemplateId = normalizedTemplate;
            _currentWeaponCachedWeaponName = normalizedName;
            _currentWeaponCachedTexture = null;
            _currentWeaponCachedAspect = 1f;
            _currentWeaponCachedUv = new Rect(0f, 0f, 1f, 1f);
            _currentWeaponIconCacheValid = true;

            try
            {
                _currentWeaponCachedTexture = WeaponIconRegistry.Resolve(normalizedTemplate, normalizedName);
                if (_currentWeaponCachedTexture != null)
                {
                    _currentWeaponCachedAspect = Mathf.Clamp(WeaponIconRegistry.GetVisibleAspect(_currentWeaponCachedTexture), 0.35f, 8.0f);
                    _currentWeaponCachedUv = WeaponIconRegistry.GetVisibleUv(_currentWeaponCachedTexture);
                }
            }
            catch
            {
                _currentWeaponCachedTexture = null;
                _currentWeaponCachedAspect = 1f;
                _currentWeaponCachedUv = new Rect(0f, 0f, 1f, 1f);
            }

            aspect = _currentWeaponCachedAspect;
            uv = _currentWeaponCachedUv;
            return _currentWeaponCachedTexture;
        }

        private static void EnsureCurrentWeaponHudNameStyle()
        {
            if (_currentWeaponHudNameStyle != null)
                return;

            _currentWeaponHudNameStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip
            };
        }
        private static void DrawCurrentWeaponTexture(Rect rect, Texture2D texture, Color color)
        {
            DrawCurrentWeaponTexture(rect, texture, WeaponIconRegistry.GetVisibleUv(texture), color);
        }

        private static void DrawCurrentWeaponTexture(Rect rect, Texture2D texture, Rect uv, Color color)
        {
            if (texture == null)
                return;

            rect = RoundRectToPixels(rect);
            if (IsHudImageOutlineEnabled())
            {
                DrawHudImageWithOutline(rect, texture, uv, true, color);
                return;
            }

            var previousGuiColor = GUI.color;
            try
            {
                var outlineColor = GetIdentityOutlineColor(color);
                var outlineOffset = GetIdentityOutlineOffset(rect.height);
                if (outlineColor.a > 0.001f)
                {
                    GUI.color = outlineColor;
                    GUI.DrawTextureWithTexCoords(RoundRectToPixels(new Rect(rect.x - outlineOffset, rect.y, rect.width, rect.height)), texture, uv, true);
                    GUI.DrawTextureWithTexCoords(RoundRectToPixels(new Rect(rect.x + outlineOffset, rect.y, rect.width, rect.height)), texture, uv, true);
                    GUI.DrawTextureWithTexCoords(RoundRectToPixels(new Rect(rect.x, rect.y - outlineOffset, rect.width, rect.height)), texture, uv, true);
                    GUI.DrawTextureWithTexCoords(RoundRectToPixels(new Rect(rect.x, rect.y + outlineOffset, rect.width, rect.height)), texture, uv, true);
                }

                GUI.color = color;
                GUI.DrawTextureWithTexCoords(rect, texture, uv, true);
            }
            finally
            {
                GUI.color = previousGuiColor;
            }
        }

    }
}
