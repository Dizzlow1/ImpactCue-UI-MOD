using System;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static string _combatStripCachedTemplateId = string.Empty;
        private static string _combatStripCachedWeaponName = string.Empty;
        private static Texture2D _combatStripWeaponTexture;
        private static float _combatStripWeaponAspect = 1f;
        private static string _combatStripCachedAmmoLabelSource = string.Empty;
        private static string _combatStripAmmoHeader = string.Empty;
        private static string _combatStripCachedFireModeSource = string.Empty;
        private static string _combatStripFireModeText = string.Empty;
        private static int _combatStripCachedMagazineAmmo = int.MinValue;
        private static int _combatStripCachedMagazineCapacity = int.MinValue;
        private static bool _combatStripCachedLeadingZeros;
        private static bool _combatStripCachedCounterCarriedMode;
        private static string _combatStripMagazineAmmoText = "0";
        private static string _combatStripMagazineCapacityText = "--";
        private static string _combatStripMagazineCapacityDisplayText = "/ --";

        private static void DrawCombatStripHud(
            bool editing,
            Rect bounds,
            float scale,
            float opacity,
            bool showAmmoInfo,
            bool showAmmoElement,
            bool showAmmoType,
            bool leadingZeros,
            int magazineAmmo,
            int magazineCapacity,
            string fireMode,
            bool showFireModeElement,
            bool showGrenadeElement,
            GrenadeHudIconKind grenadeIconKind,
            bool showWeaponNameElement,
            string weaponName,
            string templateId,
            Color white,
            Color muted)
        {
            Array.Clear(_stripRects, 0, _stripRects.Length);
            RefreshCombatStripTextCache(_cachedStatusAmmoLabel, fireMode, magazineAmmo, magazineCapacity, leadingZeros);
            EnsureStripTextures();
            var accent = Plugin.StripAccent.Value;
            var panel = new Rect(bounds.x, bounds.y, 360f * scale, 94f * scale);
            Rect r;
            float s, a;
            if (StripRect(10, panel, scale, opacity, 0, 10, 356, 60, out r, out s, out a))
                DrawStripGradient(r, _stripFadeTexture, WithAlpha(accent, a * 0.23f));
            if (StripRect(9, panel, scale, opacity, 0, 69, 356, 2, out r, out s, out a))
                DrawStripGradient(r, _stripLineTexture, WithAlpha(accent, a));
            var texture = ResolveCombatStripWeaponTexture(templateId, weaponName);
            if (StripRect(0, panel, scale, opacity, 12, 9, 120, 49, out r, out s, out a) && texture != null)
            {
                var h = Mathf.Min(r.height, r.width / _combatStripWeaponAspect);
                var w = h * _combatStripWeaponAspect;
                DrawCurrentWeaponTexture(new Rect(r.center.x - w / 2, r.center.y - h / 2, w, h), texture, WithAlpha(Color.white, a));
            }
            if (showWeaponNameElement && StripRect(1, panel, scale, opacity, 146, 12, 146, 18, out r, out s, out a))
                StripText(r, weaponName, 13, s, a, TextAnchor.MiddleRight, _statusSmallStyle);
            if (showAmmoInfo && showAmmoElement)
            {
                if (StripRect(2, panel, scale, opacity, 194, 34, 49, 34, out r, out s, out a))
                    StripText(r, _combatStripMagazineAmmoText, 29, s, a, TextAnchor.MiddleRight, _statusBoxValueStyle,
                        GetAmmoCountTextColor(WithAlpha(Color.white, a)));
                if (StripRect(3, panel, scale, opacity, 244, 42, 48, 25, out r, out s, out a))
                    StripText(r, _combatStripMagazineCapacityDisplayText, 16, s, a, TextAnchor.MiddleRight, _statusSmallStyle);
                if (showAmmoType && StripRect(4, panel, scale, opacity, 132, 0, 160, 11, out r, out s, out a))
                    StripText(r, _combatStripAmmoHeader, 8, s, a * 0.65f, TextAnchor.MiddleRight, _statusTinyStyle);
            }
            if (showAmmoInfo && showFireModeElement && StripRect(5, panel, scale, opacity, 216, 78, 76, 16, out r, out s, out a))
            {
                DrawBulletIcon(new Rect(r.x, r.y, 20 * s, r.height), WithAlpha(Color.white, a), IsAutomaticFireMode(fireMode));
                StripText(new Rect(r.x + 25 * s, r.y, 51 * s, r.height), _combatStripFireModeText, 9, s, a, TextAnchor.MiddleLeft, _statusTinyStyle);
            }
            if (showGrenadeElement)
            {
                if (StripRect(6, panel, scale, opacity, 309, 32, 24, 32, out r, out s, out a))
                    DrawGrenadeIcon(r, WithAlpha(Color.white, a), grenadeIconKind);
                if (StripRect(7, panel, scale, opacity, 331, 15, 25, 20, out r, out s, out a))
                    StripText(r, _cachedStatusGrenadeText, 17, s, a, TextAnchor.MiddleCenter, _statusSmallStyle);
                if (StripRect(8, panel, scale, opacity, 303, 77, 55, 14, out r, out s, out a))
                    StripText(r, _cachedStatusGrenadeLabel, 8, s, a * 0.85f, TextAnchor.MiddleCenter, _statusTinyStyle);
            }
            if (editing)
            {
                if (Plugin.StatusIndependentElementLayout.Value)
                {
                    for (var i = 0; i < _stripRects.Length; i++)
                    {
                        var part = Plugin.StripParts[i];
                        var hit = _stripRects[i];
                        if (hit.width <= 0f) continue;
                        DrawEditOutline(hit, scale);
                        if (i == 9) { hit.yMin -= 4f * scale; hit.yMax += 4f * scale; }
                        HandleFeedElementDrag(hit, (DragTarget)((int)DragTarget.StripWeapon + i),
                            part.X, part.Y, part.Scale, scale, "13.6 Combat Strip", 0.25f, 4f);
                    }
                }
                else
                {
                    DrawEditOutline(panel, scale);
                    HandlePlayerStatusDrag(panel);
                }
            }
        }

        private static readonly Rect[] _stripRects = new Rect[11];
        private static Texture2D _stripFadeTexture, _stripLineTexture;
        private static bool StripRect(int index, Rect panel, float scale, float opacity,
            float x, float y, float w, float h, out Rect rect, out float elementScale, out float alpha)
        {
            var part = Plugin.StripParts[index];
            elementScale = scale * Mathf.Clamp(part.Scale.Value, 0.25f, 4f);
            alpha = opacity * Mathf.Clamp01(part.Opacity.Value);
            rect = new Rect(panel.x + (x + part.X.Value) * scale, panel.y + (y + part.Y.Value) * scale,
                w * elementScale, h * elementScale);
            _stripRects[index] = part.Visible.Value ? rect : new Rect();
            return part.Visible.Value;
        }

        private static void StripText(Rect rect, string text, int size, float scale, float alpha, TextAnchor alignment, GUIStyle style, Color? textColor = null)
        {
            var oldAlignment = style.alignment;
            var oldFontSize = style.fontSize;
            style.fontSize = Mathf.Max(1, Mathf.RoundToInt(size * scale));
            style.alignment = alignment;
            DrawLabelWithShadow(rect, text ?? string.Empty, style, textColor ?? WithAlpha(Color.white, alpha), alpha, scale);
            style.alignment = oldAlignment;
            style.fontSize = oldFontSize;
        }

        private static void EnsureStripTextures()
        {
            if (_stripFadeTexture != null) return;
            const int width = 128, height = 32;
            var pixels = new Color32[width * height];
            for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
            {
                var horizontal = StripGradientAlpha(x / (float)(width - 1));
                var vertical = 1f - y / (float)(height - 1);
                pixels[y * width + x] = new Color32(255, 255, 255, (byte)(255 * horizontal * vertical * vertical));
            }
            _stripFadeTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            _stripFadeTexture.SetPixels32(pixels);
            _stripFadeTexture.wrapMode = TextureWrapMode.Clamp;
            _stripFadeTexture.filterMode = FilterMode.Bilinear;
            _stripFadeTexture.hideFlags = HideFlags.HideAndDontSave;
            _stripFadeTexture.Apply(false, true);
            var line = new Color32[width];
            for (var x = 0; x < width; x++)
                line[x] = new Color32(255, 255, 255, (byte)(255 * StripGradientAlpha(x / (float)(width - 1))));
            _stripLineTexture = new Texture2D(width, 1, TextureFormat.RGBA32, false);
            _stripLineTexture.SetPixels32(line);
            _stripLineTexture.wrapMode = TextureWrapMode.Clamp;
            _stripLineTexture.filterMode = FilterMode.Bilinear;
            _stripLineTexture.hideFlags = HideFlags.HideAndDontSave;
            _stripLineTexture.Apply(false, true);
        }

        private static float StripGradientAlpha(float position)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(position / 0.82f)) *
                   (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((position - 0.92f) / 0.08f)));
        }

        internal static void ReleaseStripTextures()
        {
            if (_stripFadeTexture != null) UnityEngine.Object.Destroy(_stripFadeTexture);
            if (_stripLineTexture != null) UnityEngine.Object.Destroy(_stripLineTexture);
            _stripFadeTexture = null;
            _stripLineTexture = null;
        }

        private static void DrawStripGradient(Rect rect, Texture2D texture, Color color)
        {
            var previous = GUI.color;
            try
            {
                GUI.color = color;
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
            }
            finally { GUI.color = previous; }
        }

        private static Texture2D ResolveCombatStripWeaponTexture(string templateId, string weaponName)
        {
            var normalizedTemplate = templateId ?? string.Empty;
            var normalizedName = weaponName ?? string.Empty;
            if (_combatStripWeaponTexture != null &&
                string.Equals(_combatStripCachedTemplateId, normalizedTemplate, StringComparison.Ordinal) &&
                string.Equals(_combatStripCachedWeaponName, normalizedName, StringComparison.Ordinal))
                return _combatStripWeaponTexture;

            if (_combatStripWeaponTexture == null && object.ReferenceEquals(_combatStripWeaponTexture, null) &&
                string.Equals(_combatStripCachedTemplateId, normalizedTemplate, StringComparison.Ordinal) &&
                string.Equals(_combatStripCachedWeaponName, normalizedName, StringComparison.Ordinal))
                return null;

            _combatStripCachedTemplateId = normalizedTemplate;
            _combatStripCachedWeaponName = normalizedName;
            _combatStripWeaponTexture = null;
            _combatStripWeaponAspect = 1f;

            try
            {
                _combatStripWeaponTexture = WeaponIconRegistry.Resolve(normalizedTemplate, normalizedName);
                if (_combatStripWeaponTexture != null)
                    _combatStripWeaponAspect = Mathf.Clamp(WeaponIconRegistry.GetVisibleAspect(_combatStripWeaponTexture), 0.35f, 8f);
            }
            catch
            {
                _combatStripWeaponTexture = null;
                _combatStripWeaponAspect = 1f;
            }

            return _combatStripWeaponTexture;
        }

        private static void RefreshCombatStripTextCache(string ammoLabel, string fireMode, int magazineAmmo, int magazineCapacity, bool leadingZeros)
        {
            var ammoSource = ammoLabel ?? string.Empty;
            if (!string.Equals(_combatStripCachedAmmoLabelSource, ammoSource, StringComparison.Ordinal))
            {
                _combatStripCachedAmmoLabelSource = ammoSource;
                var value = ammoSource.Trim().ToUpperInvariant();
                if (value.Length > 16)
                    value = value.Substring(0, 16);
                _combatStripAmmoHeader = value;
            }

            var modeSource = fireMode ?? string.Empty;
            if (!string.Equals(_combatStripCachedFireModeSource, modeSource, StringComparison.Ordinal))
            {
                _combatStripCachedFireModeSource = modeSource;
                var value = modeSource.Trim().ToUpperInvariant();
                _combatStripFireModeText = string.IsNullOrEmpty(value) ? "--" : value;
            }

            if (_combatStripCachedMagazineAmmo != magazineAmmo ||
                _combatStripCachedMagazineCapacity != magazineCapacity ||
                _combatStripCachedLeadingZeros != leadingZeros ||
                _combatStripCachedCounterCarriedMode != IsCarriedAmmoCounterMode())
            {
                _combatStripCachedMagazineAmmo = magazineAmmo;
                _combatStripCachedMagazineCapacity = magazineCapacity;
                _combatStripCachedCounterCarriedMode = IsCarriedAmmoCounterMode();
                _combatStripCachedLeadingZeros = leadingZeros;
                _combatStripMagazineAmmoText = FormatCompactAmmoCount(magazineAmmo, leadingZeros);
                _combatStripMagazineCapacityText = magazineCapacity > 0 || _combatStripCachedCounterCarriedMode
                    ? FormatCompactAmmoCount(magazineCapacity, leadingZeros)
                    : "--";
                _combatStripMagazineCapacityDisplayText = "/ " + _combatStripMagazineCapacityText;
            }
        }
    }
}
