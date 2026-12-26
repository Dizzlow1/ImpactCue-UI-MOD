using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static void DrawHeader(Rect rect)
        {
            EnsureImpactCueHeader();

            var brandRect = new Rect(OuterPadding, 8f, 300f, 56f);

            if (_impactCueHeaderTexture != null)
            {
                var oldColor = GUI.color;
                try
                {
                    GUI.color = Color.white;
                    var imageRect = new Rect(brandRect.x + 10f, brandRect.y, brandRect.width, brandRect.height);
                    GUI.DrawTexture(imageRect, _impactCueHeaderTexture, ScaleMode.StretchToFill, true);
                }
                finally
                {
                    GUI.color = oldColor;
                }
            }


            GUI.Label(
                new Rect(brandRect.x + 12f, brandRect.y + 5f, 156f, 30f),
                "ImpactCue",
                _titleStyle);
            GUI.Label(
                new Rect(brandRect.x + 12f, brandRect.y + 32f, 164f, 20f),
                "HUD MOD  ·  2.0.3",
                _subtitleStyle);

            Rect whatsNewRect;
            Rect preferencesRect;
            Rect closeRect;
            GetHeaderActionRects(rect.width, out whatsNewRect, out preferencesRect, out closeRect);

            var searchLeft = Mathf.Max(
                brandRect.xMax + 16f,
                GetNavigationPlacement() == NavigationDock.Left
                    ? OuterPadding + _sidebarWidth + 22f
                    : 0f);
            var searchRight = whatsNewRect.x - 14f;
            if (searchRight - searchLeft >= 220f)
                DrawSearchBar(new Rect(searchLeft, 20f, searchRight - searchLeft, SearchHeight));
            else
                _searchBarRectValid = false;

            DrawWhatsNewButton(whatsNewRect, rect.width);
            DrawInterfacePreferencesButton(preferencesRect);

            if (DrawCloseButton(closeRect))
            {
                Close();
                return;
            }

            DrawSolidRect(
                new Rect(OuterPadding, rect.height - 1f, rect.width - OuterPadding * 2f, 1f),
                new Color(1f, 1f, 1f, 0.055f));
        }

        private static void GetHeaderActionRects(float width, out Rect whatsNewRect, out Rect preferencesRect, out Rect closeRect)
        {
            closeRect = new Rect(width - OuterPadding - 26f, 23f, 26f, 26f);
            preferencesRect = new Rect(closeRect.x - 38f, 23f, 30f, 26f);

            var whatsNewWidth = width >= 1020f ? 98f : 50f;
            whatsNewRect = new Rect(preferencesRect.x - whatsNewWidth - 8f, 23f, whatsNewWidth, 26f);
        }

        private static bool DrawCloseButton(Rect rect)
        {
            var clicked = GUI.Button(rect, GUIContent.none, _closeButtonStyle);
            DrawCloseGlyph(rect);
            return clicked;
        }

        private static void DrawCloseGlyph(Rect rect)
        {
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

        private static void EnsureImpactCueHeader()
        {
            if (_impactCueHeaderLoadAttempted)
                return;

            _impactCueHeaderLoadAttempted = true;
            _impactCueHeaderTexture = ImpactGui.LoadEmbeddedRgba(
                "ImpactCue.Settings.ImpactCueHeader.rgba",
                "ImpactCue Settings Header");
        }

        private static void DrawFooter()
        {
            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.Space(4f);

                var canResetCurrentCategory =
                    string.IsNullOrWhiteSpace(_search) &&
                    _selectedMajorCategory != SettingsMajorCategoryId.Favorites &&
                    _selectedMajorCategory != SettingsMajorCategoryId.Developer &&
                    !string.IsNullOrWhiteSpace(_selectedCategory);
                if (!canResetCurrentCategory && _resetSectionArmed)
                {
                    _resetSectionArmed = false;
                    _resetArmExpiresAt = _resetAllArmed ? _resetArmExpiresAt : 0f;
                }

                var sectionLabel = _resetSectionArmed
                    ? LocalizationManager.GetUiText("settings.footer.confirm_reset_category", "CONFIRM RESET CATEGORY")
                    : LocalizationManager.GetUiText("settings.footer.reset_category", "Reset Category");
                var previousEnabled = GUI.enabled;
                try
                {
                    GUI.enabled = previousEnabled && canResetCurrentCategory;
                    if (DrawCompactActionButton(
                            sectionLabel,
                            _resetSectionArmed ? ActionButtonKind.Danger : ActionButtonKind.Standard,
                            178f,
                            34f,
                            "footer:reset-category"))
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
                finally
                {
                    GUI.enabled = previousEnabled;
                }

                GUILayout.Space(10f);
                var allLabel = _resetAllArmed
                    ? LocalizationManager.GetUiText("settings.footer.confirm_reset_all", "CONFIRM RESET ALL")
                    : LocalizationManager.GetUiText("settings.footer.reset_all", "Reset All");
                if (DrawCompactActionButton(
                        allLabel,
                        ActionButtonKind.Danger,
                        150f,
                        34f,
                        "footer:reset-all"))
                {
                    if (_resetAllArmed)
                    {
                        ResetAllSettings();
                        ClearResetConfirmation();
                    }
                    else
                    {
                        _resetAllArmed = true;
                        _resetSectionArmed = false;
                        _resetArmExpiresAt = Time.realtimeSinceStartup + 4f;
                    }
                }

                GUILayout.FlexibleSpace();
                GUILayout.Label(LocalizationManager.GetUiText("settings.footer.hint", "R  Reset      ENTER  Select      ESC  Close"), _footerHintStyle, GUILayout.ExpandWidth(false));
                GUILayout.Space(8f);
            }
            finally
            {
                GUILayout.EndHorizontal();
            }
        }
    }
}
