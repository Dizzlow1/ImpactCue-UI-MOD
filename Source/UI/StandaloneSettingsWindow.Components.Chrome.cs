using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static Texture2D _impactCueHeaderTexture, _configFileTexture;
        private static bool _impactCueHeaderLoadAttempted;

        private static void DrawHeader(Rect rect)
        {
            EnsureImpactCueHeader();

            var brandRect = new Rect(OuterPadding + 8f, 9f, 236f, 44f);
            if (rect.width >= 646f && _impactCueHeaderTexture != null)
                GUI.DrawTexture(brandRect, _impactCueHeaderTexture, ScaleMode.ScaleToFit, true);

            GetHeaderActionRects(rect.width, out var configRect, out var preferencesRect, out var closeRect);
            if (rect.width >= 390f)
            {
                DrawFittedMenuLabel(new Rect(brandRect.x + 4f, 8f, 136f, 25f), "ImpactCue", _titleStyle);
                GUI.Label(new Rect(brandRect.x + 4f, 33f, 136f, 18f), "v" + Plugin.PluginVersion, _subtitleStyle);
            }
            else
                DrawFittedMenuLabel(new Rect(OuterPadding, 15f, configRect.x - OuterPadding - 6, 32f), "ImpactCue", _subtitleStyle);

            var search = HeaderSearchRect(rect.width, configRect.x);
            if (search.width > 0f) DrawSearchBar(search);
            else _searchBarRectValid = false;

            _interfacePreferencesButtonRect = preferencesRect;
            _interfacePreferencesButtonRectValid = true;
            DrawHeaderIcon(configRect, MenuAction.Profiles, _profilesOpen);
            DrawHeaderIcon(preferencesRect, MenuAction.Settings, _interfacePreferencesOpen);
            if (DrawWindowCloseButton(closeRect))
                _nextMenuHit = MenuAction.Close;
        }

        private static void GetHeaderActionRects(float width, out Rect config, out Rect prefs, out Rect close)
        {
            float size = width < 552f ? 30f : 32f;
            float y = (HeaderHeight - size) * .5f;
            close = new Rect(width - OuterPadding - size, y, size, size);
            prefs = new Rect(close.x - size - 8f, y, size, size);
            config = new Rect(prefs.x - size - 8f, y, size, size);
        }

        private static Rect HeaderSearchRect(float width, float configX)
        {
            var left = width < 646f ? 172f : 272f;
            var right = configX - 16f;
            var w = Mathf.Min(440f, right - left);
            if (w < 160f) return default;
            var x = Mathf.Clamp(Mathf.Floor((width - w) * .5f), left, right - w);
            return new Rect(x, (HeaderHeight - SearchHeight) * .5f, w, SearchHeight);
        }

        private static void EnsureImpactCueHeader()
        {
            if (_impactCueHeaderLoadAttempted)
                return;

            _impactCueHeaderLoadAttempted = true;
            _impactCueHeaderTexture = ImpactGui.LoadEmbeddedRgba(
                "ImpactCue.Settings.ImpactCueHeader.rgba",
                "ImpactCue Settings Header");
            _configFileTexture = ImpactGui.LoadEmbeddedRgba(
                "ImpactCue.Settings.Controls.ConfigFile.rgba",
                "ImpactCue Config");
        }

        private static void DrawHeaderIcon(Rect rect, MenuAction action, bool active)
        {
            bool file = action == MenuAction.Profiles;
            bool hovered = GUI.enabled && rect.Contains(Event.current.mousePosition);
            var hover = GetAnimatedButtonValue(ButtonHoverAnimations, file ? "header:config" : "header:gear",
                hovered ? 1f : 0f, SettingsUiTheme.Motion.Hover);
            if (Event.current.type == EventType.Repaint)
            {
                var accent = GetInterfaceAccentColor();
                var fill = Color.Lerp(SettingsUiTheme.Colors.ControlSurface, SettingsUiTheme.Colors.ControlSurfaceHover, hover);
                if (active) fill = Color.Lerp(fill, accent, .18f);
                DrawRoundedPanelApprox(rect, fill, SettingsUiTheme.Colors.BorderSubtle, SettingsUiTheme.Metrics.RadiusControl);
                var tint = active ? accent : Color.Lerp(new Color(.79f, .82f, .87f), Color.white, hover);
                var center = rect.center;
                if (file && _configFileTexture != null)
                {
                    var old = GUI.color;
                    try
                    {
                        GUI.color = tint;
                        GUI.DrawTexture(new Rect(center.x - 10f, center.y - 10f, 20f, 20f), _configFileTexture, ScaleMode.ScaleToFit, true);
                    }
                    finally { GUI.color = old; }
                }
                else if (!file && MenuTexture() != null)
                    MenuGlyph(MenuIcon.Settings, new Rect(center.x - 9f, center.y - 9f, 18f, 18f), tint);
                else
                    DrawFittedMenuLabel(rect, file ? "CFG" : "…", _tabCenteredTextStyle);
            }
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) _nextMenuHit = action;
            if (hovered) DrawSettingHint(rect, file ? "CONFIG" : MenuLabel("Settings", "設定"));
        }

        private static bool DrawWindowCloseButton(Rect rect)
        {
            bool hovered = GUI.enabled && rect.Contains(Event.current.mousePosition);
            var hover = GetAnimatedButtonValue(ButtonHoverAnimations, "window:close", hovered ? 1f : 0f, SettingsUiTheme.Motion.HoverFast);
            if (Event.current.type == EventType.Repaint)
            {
                var c = rect.center;
                var red = Color.Lerp(new Color(1f, .36f, .39f), new Color(1f, .45f, .46f), hover);
                GUI.DrawTexture(new Rect(c.x - 9f, c.y - 9f, 18f, 18f), Texture2D.whiteTexture,
                    ScaleMode.StretchToFill, true, 1f, red, 0f, 9f);
                if (hover > .01f)
                {
                    var cross = new Rect(c.x - 6f, c.y - 6f, 12f, 12f);
                    if (MenuTexture() != null) MenuGlyph(MenuIcon.Close, cross, new Color(.33f, .038f, .06f, hover));
                    else DrawCloseGlyph(cross);
                }
            }
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private static bool DrawCloseButton(Rect rect)
        {
            if (Event.current.type == EventType.Repaint && GUI.enabled && rect.Contains(Event.current.mousePosition))
                DrawRoundedFillApprox(rect, SettingsUiTheme.Colors.DangerSurfaceHover, 7f);
            DrawCloseGlyph(rect);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private static void DrawCloseGlyph(Rect rect)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (MenuTexture() != null)
            {
                var size = Mathf.Min(17, Mathf.Min(rect.width, rect.height) - 6);
                MenuGlyph(MenuIcon.Close, new Rect(rect.center.x - size * .5f, rect.center.y - size * .5f, size, size), Color.white);
                return;
            }
            var oldColor = GUI.color;
            var oldMatrix = GUI.matrix;
            try
            {
                var hovered = rect.Contains(Event.current.mousePosition);
                GUI.color = hovered ? Color.white : new Color(0.95f, 0.95f, 0.97f, 0.96f);

                var center = new Vector2(rect.x + rect.width * 0.5f, rect.y + rect.height * 0.5f + 0.5f);
                var length = Mathf.Max(9f, Mathf.Min(rect.width, rect.height) - 11f);
                var thickness = Mathf.Max(1.6f, Mathf.Round(Mathf.Min(rect.width, rect.height) * 0.085f));

                GUIUtility.RotateAroundPivot(45f, center);
                GUI.DrawTexture(new Rect(center.x - length * 0.5f, center.y - thickness * 0.5f, length, thickness), Texture2D.whiteTexture, ScaleMode.StretchToFill);

                GUI.matrix = oldMatrix;
                GUIUtility.RotateAroundPivot(-45f, center);
                GUI.DrawTexture(new Rect(center.x - length * 0.5f, center.y - thickness * 0.5f, length, thickness), Texture2D.whiteTexture, ScaleMode.StretchToFill);
            }
            finally
            {
                GUI.matrix = oldMatrix;
                GUI.color = oldColor;
            }
        }

        private static bool DrawFooterButton(Rect rect, string text, MenuIcon icon, bool primary, bool shortcut)
        {
            var hover = GetAnimatedButtonValue(ButtonHoverAnimations, primary ? "footer:preview" : "footer:edit",
                GUI.enabled && rect.Contains(Event.current.mousePosition) ? 1f : 0f, SettingsUiTheme.Motion.Hover);
            if (Event.current.type == EventType.Repaint)
            {
                var fill = primary ? GetInterfaceAccentColor() : SettingsUiTheme.Colors.ControlSurface;
                var darkText = primary && fill.r * .3f + fill.g * .59f + fill.b * .11f > .44f;
                var ink = darkText ? new Color(.045f, .05f, .065f) : Color.white;
                DrawRoundedFillApprox(rect, Color.Lerp(fill, Color.white, .09f * hover), 7f);
                var style = _tabCenteredTextStyle;
                float chip = shortcut ? 34f : 0f;
                var labelWidth = Mathf.Min(rect.width - 33f - chip, MeasureGuiTextWidth(style, text) + 2f);
                var x = Mathf.Round(rect.center.x - (labelWidth + 21f + chip) * .5f);
                MenuGlyph(icon, new Rect(x, rect.center.y - 7.5f, 15f, 15f), ink);
                var old = style.normal.textColor;
                try
                {
                    style.normal.textColor = ink;
                    DrawFittedMenuLabel(new Rect(x + 21f, rect.y, labelWidth, rect.height), text, style);
                    if (shortcut)
                    {
                        var key = new Rect(x + 29f + labelWidth, rect.center.y - 10f, 26f, 20f);
                        DrawRoundedFillApprox(key, new Color(ink.r, ink.g, ink.b, .13f), 4f);
                        DrawFittedMenuLabel(key, "F8", style);
                    }
                }
                finally { style.normal.textColor = old; }
            }
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private static void DrawFooter(Rect rect)
        {
            bool compact = rect.width < 462f;
            bool editing = Plugin.HudPositionEditMode?.Value == true;
            var previewLabel = compact ? "F8" : MenuLabel("Preview", "プレビュー");
            var editLabel = editing ? MenuLabel("Exit edit", "編集終了") : MenuLabel("Edit HUD", "HUD編集");
            float previewWidth = compact ? 60f : Mathf.Ceil(MeasureGuiTextWidth(_tabCenteredTextStyle, previewLabel)) + 79f;
            float editWidth = Mathf.Clamp(Mathf.Ceil(MeasureGuiTextWidth(_tabCenteredTextStyle, editLabel)) + 44f,
                90f, compact ? 110f : 158f);
            var preview = new Rect(rect.xMax - previewWidth, rect.y, previewWidth, rect.height);
            var edit = new Rect(preview.x - 8f - editWidth, rect.y, editWidth, rect.height);
            bool canReset = string.IsNullOrWhiteSpace(_search) && !string.IsNullOrWhiteSpace(_selectedCategory) &&
                _selectedMajorCategory != SettingsMajorCategoryId.Favorites && _selectedMajorCategory != SettingsMajorCategoryId.Developer;
            if (!canReset) _resetSectionArmed = false;
            if (canReset)
            {
                var label = _resetSectionArmed
                    ? compact ? MenuLabel("Reset?", "初期化？") : MenuLabel("Confirm reset", "初期化しますか？")
                    : compact ? MenuLabel("Reset", "初期化") : MenuLabel("Reset category", "カテゴリー初期化");
                var w = Mathf.Min(edit.x - rect.x - 12f, Mathf.Ceil(MeasureGuiTextWidth(_gameButtonTextStyle, label)) + 24f);
                var reset = new Rect(rect.x, rect.y, w, rect.height);
                if (w >= 54f && DrawActionButtonRect(reset, label,
                    _resetSectionArmed ? ActionButtonKind.Danger : ActionButtonKind.Standard, "footer:reset", true))
                {
                    if (_resetSectionArmed)
                    {
                        ResetCurrentCategory();
                        ClearResetConfirmation();
                    }
                    else
                    {
                        _resetSectionArmed = true;
                        _resetAllArmed = false;
                        _resetArmExpiresAt = Time.realtimeSinceStartup + 4f;
                    }
                }
            }
            if (DrawFooterButton(edit, editLabel, MenuIcon.Edit, false, false)) _nextMenuHit = MenuAction.HudEdit;
            if (DrawFooterButton(preview, previewLabel, MenuIcon.Eye, true, !compact)) _nextMenuHit = MenuAction.Preview;
        }
    }
}
