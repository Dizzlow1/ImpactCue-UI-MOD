using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static readonly List<SettingView> ResponsiveSettingsBuffer = new List<SettingView>(96);
        private static int _responsiveSettingsLayoutVersion = -1;
        private static SettingsMajorCategoryId _responsiveSettingsMajor = SettingsMajorCategoryId.None;
        private static string _responsiveSettingsCategory = string.Empty;
        private static readonly Dictionary<SettingView, float> CompactSettingCardHeightCache =
            new Dictionary<SettingView, float>(96);
        private static int _compactSettingCardHeightLayoutVersion = -1;
        private static float _compactSettingCardHeightWidth = -1f;
        private static float _compactSettingCardHeightFontScale = -1f;
        private static string _compactSettingCardHeightFontName = string.Empty;
        private static string _compactSettingCardHeightLanguage = string.Empty;

        private static void BuildResponsiveSettingsBuffer()
        {
            var category = _selectedCategory ?? string.Empty;
            if (_responsiveSettingsLayoutVersion == _settingsLayoutVersion &&
                _responsiveSettingsMajor == _selectedMajorCategory &&
                string.Equals(_responsiveSettingsCategory, category, StringComparison.Ordinal))
                return;

            ResponsiveSettingsBuffer.Clear();
            for (var i = 0; i < Settings.Count; i++)
            {
                var view = Settings[i];
                if (view.MajorCategoryId == _selectedMajorCategory &&
                    string.Equals(view.SubcategoryId, category, StringComparison.Ordinal))
                {
                    ResponsiveSettingsBuffer.Add(view);
                }
            }

            BuildSections(category);
            _responsiveSettingsLayoutVersion = _settingsLayoutVersion;
            _responsiveSettingsMajor = _selectedMajorCategory;
            _responsiveSettingsCategory = category;
        }

        private static bool ShouldUseTwoColumnSettings(float width)
        {
            return width >= 940f && GetInterfaceFontScale() <= 1.16f;
        }

        private static void DrawResponsiveSettingsList(float width, bool globalSearch)
        {
            if (globalSearch)
            {
                BuildSearchResults();
                DrawSingleColumnSettings(SearchResultSettings, true);
                return;
            }

            BuildResponsiveSettingsBuffer();
            SyncSectionState();
            DrawVitalsContext();
            if (VisibleSections.Count == 0)
            {
                DrawSingleColumnSettings(ResponsiveSettingsBuffer, false);
                return;
            }
            var grid = ShouldUseTwoColumnSettings(width);
            foreach (var section in VisibleSections)
            {
                if (section.Topic != SettingsTopic.Main) DrawSectionHeading(section);
                if (!section.IsOpen) continue;
                if (grid) DrawTwoColumnSettings(section.Items, width);
                else DrawSingleColumnSettings(section.Items, false);
            }
        }

        private static void DrawSingleColumnSettings(List<SettingView> source, bool globalSearch)
        {
            GUILayout.BeginVertical();
            try
            {
                var drawn = 0;
                string lastCategory = null;
                for (var i = 0; i < source.Count; i++)
                {
                    var view = source[i];

                    if (globalSearch && !string.Equals(lastCategory, view.SubcategoryId, StringComparison.Ordinal))
                    {
                        if (drawn > 0)
                            GUILayout.Space(10f);
                        GUILayout.Label(view.SearchHeading ?? string.Empty, _sectionCaptionStyle);
                        GUILayout.Space(4f);
                        lastCategory = view.SubcategoryId;
                    }

                    DrawSettingSafely(view, false);
                    FocusPaintedSetting(view);
                    drawn++;
                    GUILayout.Space(4f);
                }

                if (drawn == 0)
                {
                    GUILayout.Space(18f);
                    GUILayout.Label(LocalizationManager.GetUiText("settings.empty.no_matching", "No matching settings."), _descriptionStyle);
                }
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        private const float CompactCullingOverscan = 320f;
        private const int CompactCullingMinimumItems = 16;
        private static float _settingsViewportHeightForCulling;
        private static bool _compactCullingReady;
        private static bool _compactCullingEnabled;
        private static float _compactCullingStart;
        private static float _compactCullingEnd;
        private static object _compactCullingSelectedEntry;
        private static object _compactCullingFocusEntry;

        private static bool CanCullCompactSettings(List<SettingView> source)
        {
            if (source == null || source.Count < CompactCullingMinimumItems ||
                _selectedMajorCategory == SettingsMajorCategoryId.Developer ||
                (_selectedMajorCategory == SettingsMajorCategoryId.KillFeed &&
                 string.Equals(_selectedCategory, "custom_faction_icons", StringComparison.Ordinal)))
                return false;

            for (var i = 0; i < source.Count; i++)
            {
                if (!CanUseCompactSettingCard(source[i]))
                    return false;
            }
            return true;
        }

        private static bool PrepareCompactCulling(List<SettingView> source)
        {
            var currentEvent = Event.current;
            if (currentEvent == null)
                return false;
            if (currentEvent.type == EventType.Layout)
            {
                _compactCullingReady = true;
                _compactCullingSelectedEntry = _keyboardSelectedEntry;
                _compactCullingFocusEntry = _pendingSearchFocusEntry;
                _compactCullingEnabled = CanCullCompactSettings(source) &&
                    _settingsViewportHeightForCulling > 0f &&
                    GUIUtility.hotControl == 0 &&
                    _activeNumericEditEntry == null &&
                    _activeSliderConfigEntry == null &&
                    _selectionPopupEntry == null &&
                    _settingContextEntry == null &&
                    _keyCaptureEntry == null;
                if (_compactCullingEnabled)
                {
                    _compactCullingStart = Mathf.Max(0f, _settingsScroll.y - CompactCullingOverscan);
                    _compactCullingEnd = _settingsScroll.y +
                        _settingsViewportHeightForCulling + CompactCullingOverscan;
                }
            }
            return _compactCullingReady && _compactCullingEnabled;
        }

        private static void DrawCompactRowsWithVisibilityCulling(
            List<SettingView> source, float columnWidth, float columnGap)
        {
            var cull = PrepareCompactCulling(source);
            var rowTop = 0f;
            for (var i = 0; i < source.Count; i += 2)
            {
                var left = source[i];
                var right = i + 1 < source.Count ? source[i + 1] : null;
                var leftHeight = GetCompactSettingCardHeight(left, columnWidth);
                var rightHeight = right != null ? GetCompactSettingCardHeight(right, columnWidth) : leftHeight;
                var rowHeight = Mathf.Max(leftHeight, rightHeight);

                var isSelectedRow =
                    ReferenceEquals(left.Entry, _compactCullingSelectedEntry) ||
                    (right != null && ReferenceEquals(right.Entry, _compactCullingSelectedEntry)) ||
                    ReferenceEquals(left.Entry, _compactCullingFocusEntry) ||
                    (right != null && ReferenceEquals(right.Entry, _compactCullingFocusEntry));
                if (cull && !isSelectedRow &&
                    (rowTop + rowHeight < _compactCullingStart || rowTop > _compactCullingEnd))
                {
                    GUILayout.Space(rowHeight);
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    try
                    {
                        DrawCompactSetting(left, columnWidth, rowHeight);
                        GUILayout.Space(columnGap);
                        if (right != null)
                            DrawCompactSetting(right, columnWidth, rowHeight);
                        else
                            GUILayout.Space(columnWidth);
                    }
                    finally
                    {
                        GUILayout.EndHorizontal();
                    }
                }

                GUILayout.Space(SettingsUiTheme.Metrics.SettingRowGap);
                rowTop += rowHeight + SettingsUiTheme.Metrics.SettingRowGap;
            }
        }

        private static void DrawTwoColumnSettings(List<SettingView> source, float width)
        {
            const float columnGap = 12f;
            const float scrollbarReserve = 22f;
            var usableWidth = Mathf.Max(640f, width - scrollbarReserve);
            var columnWidth = Mathf.Max(300f, (usableWidth - columnGap) * 0.5f);
            PrepareCompactSettingCardHeightCache(columnWidth);

            if (VisibleSections.Count == 1 && CanCullCompactSettings(source))
            {
                DrawCompactRowsWithVisibilityCulling(source, columnWidth, columnGap);
                return;
            }

            for (var i = 0; i < source.Count;)
            {
                var left = source[i];

                if (!CanUseCompactSettingCard(left))
                {
                    DrawFullWidthSettingCard(left);
                    GUILayout.Space(SettingsUiTheme.Metrics.SettingRowGap);
                    i++;
                    continue;
                }

                SettingView right = null;
                if (i + 1 < source.Count &&
                    CanUseCompactSettingCard(source[i + 1]))
                {
                    right = source[i + 1];
                }

                var leftHeight = GetCompactSettingCardHeight(left, columnWidth);
                var rightHeight = right != null ? GetCompactSettingCardHeight(right, columnWidth) : leftHeight;
                var rowHeight = Mathf.Max(leftHeight, rightHeight);

                GUILayout.BeginHorizontal();
                try
                {
                    DrawCompactSetting(left, columnWidth, rowHeight);
                    GUILayout.Space(columnGap);

                    if (right != null)
                        DrawCompactSetting(right, columnWidth, rowHeight);
                    else
                        GUILayout.Space(columnWidth);
                }
                finally
                {
                    GUILayout.EndHorizontal();
                }

                GUILayout.Space(SettingsUiTheme.Metrics.SettingRowGap);
                i += right != null ? 2 : 1;
            }
        }

        private static void DrawFavoriteSettingsList(float width)
        {
            BuildFavoriteSettingsBuffer();

            if (FavoriteSettingsBuffer.Count == 0)
            {
                GUILayout.BeginVertical(_cardStyle);
                try
                {
                    GUILayout.Space(18f);
                    GUILayout.Label(
                        LocalizationManager.GetUiText("settings.favorites.empty", "No favorite settings."),
                        _descriptionStyle);
                    GUILayout.Space(18f);
                }
                finally
                {
                    GUILayout.EndVertical();
                }
                return;
            }

            if (ShouldUseTwoColumnSettings(width))
            {
                DrawFavoriteSettingsTwoColumn(width);
                return;
            }

            GUILayout.BeginVertical(_cardStyle);
            try
            {
                for (var i = 0; i < FavoriteSettingsBuffer.Count; i++)
                {
                    DrawSettingSafely(FavoriteSettingsBuffer[i], false);
                    if (i < FavoriteSettingsBuffer.Count - 1)
                        GUILayout.Space(4f);
                }
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        private static void DrawFavoriteSettingsTwoColumn(float width)
        {
            const float columnGap = 12f;
            const float scrollbarReserve = 22f;
            var usableWidth = Mathf.Max(640f, width - scrollbarReserve);
            var columnWidth = Mathf.Max(300f, (usableWidth - columnGap) * 0.5f);
            PrepareCompactSettingCardHeightCache(columnWidth);

            if (CanCullCompactSettings(FavoriteSettingsBuffer))
            {
                DrawCompactRowsWithVisibilityCulling(FavoriteSettingsBuffer, columnWidth, columnGap);
                return;
            }

            for (var i = 0; i < FavoriteSettingsBuffer.Count;)
            {
                var left = FavoriteSettingsBuffer[i];

                if (!CanUseCompactSettingCard(left))
                {
                    DrawFullWidthSettingCard(left);
                    GUILayout.Space(SettingsUiTheme.Metrics.SettingRowGap);
                    i++;
                    continue;
                }

                SettingView right = null;
                if (i + 1 < FavoriteSettingsBuffer.Count &&
                    CanUseCompactSettingCard(FavoriteSettingsBuffer[i + 1]))
                {
                    right = FavoriteSettingsBuffer[i + 1];
                }

                var leftHeight = GetCompactSettingCardHeight(left, columnWidth);
                var rightHeight = right != null ? GetCompactSettingCardHeight(right, columnWidth) : leftHeight;
                var rowHeight = Mathf.Max(leftHeight, rightHeight);

                GUILayout.BeginHorizontal();
                try
                {
                    DrawCompactSetting(left, columnWidth, rowHeight);
                    GUILayout.Space(columnGap);

                    if (right != null)
                        DrawCompactSetting(right, columnWidth, rowHeight);
                    else
                        GUILayout.Space(columnWidth);
                }
                finally
                {
                    GUILayout.EndHorizontal();
                }

                GUILayout.Space(SettingsUiTheme.Metrics.SettingRowGap);
                i += right != null ? 2 : 1;
            }
        }

        private static bool CanUseCompactSettingCard(SettingView view)
        {
            return view != null && view.Entry != null && view.CustomDrawer == null;
        }

        private static void PrepareCompactSettingCardHeightCache(float cardWidth)
        {
            var fontScale = GetInterfaceFontScale();
            var fontName = _appliedUiFontName ?? string.Empty;
            var language = LocalizationManager.ActiveLanguageCode ?? string.Empty;
            if (_compactSettingCardHeightLayoutVersion == _settingsLayoutVersion &&
                Mathf.Abs(_compactSettingCardHeightWidth - cardWidth) <= 0.1f &&
                Mathf.Abs(_compactSettingCardHeightFontScale - fontScale) <= 0.001f &&
                string.Equals(_compactSettingCardHeightFontName, fontName, StringComparison.Ordinal) &&
                string.Equals(_compactSettingCardHeightLanguage, language, StringComparison.OrdinalIgnoreCase))
                return;

            CompactSettingCardHeightCache.Clear();
            CompactCardLayoutOptions.Clear();
            _compactSettingCardHeightLayoutVersion = _settingsLayoutVersion;
            _compactSettingCardHeightWidth = cardWidth;
            _compactSettingCardHeightFontScale = fontScale;
            _compactSettingCardHeightFontName = fontName;
            _compactSettingCardHeightLanguage = language;
        }

        private static void ResetCompactSettingCardHeightCache()
        {
            CompactSettingCardHeightCache.Clear();
            CompactCardLayoutOptions.Clear();
            _compactSettingCardHeightLayoutVersion = -1;
            _compactSettingCardHeightWidth = -1f;
            _compactSettingCardHeightFontScale = -1f;
            _compactSettingCardHeightFontName = string.Empty;
            _compactSettingCardHeightLanguage = string.Empty;
        }

        private static float GetCompactSettingCardHeight(SettingView view, float cardWidth)
        {
            if (view == null)
                return 132f;

            if (!ReferenceEquals(view.Entry, _keyCaptureEntry) && CompactSettingCardHeightCache.TryGetValue(view, out var cachedHeight))
                return cachedHeight;

            var innerWidth = Mathf.Max(180f, cardWidth - 34f);
            var descriptionHeight = 0f;
            if (view.Beta && !string.IsNullOrWhiteSpace(view.Description))
            {
                MeasureGuiContent.text = view.Description;
                descriptionHeight = _descriptionStyle.CalcHeight(MeasureGuiContent, innerWidth);
            }

            MeasureGuiContent.text = view.Name ?? string.Empty;
            var toggle = IsSwitchRow(view);
            var extra = toggle ? 104f : 58f;
            if (view.Beta && _selectedMajorCategory == SettingsMajorCategoryId.Favorites) extra += 56f;
            var labelWidth = Mathf.Max(80f, innerWidth - extra);
            var labelHeight = Mathf.Max(30f, _settingNameStyle.CalcHeight(MeasureGuiContent, labelWidth));
            float height;
            if (toggle)
                height = Mathf.Ceil(22f + labelHeight);
            else
            {
                var ctrl = ReferenceEquals(view.Entry, Plugin.CrosshairPresetEntry) ? 58f : 32f;
                if (ReferenceEquals(view.Entry, _keyCaptureEntry)) ctrl += 44f;
                height = Mathf.Ceil(28f + labelHeight + descriptionHeight + ctrl);
            }
            if (!ReferenceEquals(view.Entry, _keyCaptureEntry)) CompactSettingCardHeightCache[view] = height;
            return height;
        }

        private static void DrawFullWidthSettingCard(SettingView view)
        {
            GUILayout.BeginVertical(_cardStyle, SettingExpandWidthOptions);
            try
            {
                DrawSettingSafely(view, false);
            }
            finally
            {
                GUILayout.EndVertical();
            }
            FocusPaintedSetting(view);
        }

        private static void DrawSettingSafely(SettingView view, bool compact)
        {
            try
            {
                if (compact)
                    DrawCompactSetting(view, 360f, 138f);
                else
                    DrawSetting(view);
            }
            catch (Exception ex)
            {
                GUILayout.BeginVertical(_settingRowStyle);
                try
                {
                    GUILayout.Label(view.Name ?? LocalizationManager.GetUiText("settings.fallback.setting", "Setting"), _settingNameStyle);
                    GUILayout.Label(LocalizationManager.GetUiText("settings.error.render", "Render error") + ": " + ex.GetType().Name, _descriptionStyle);
                }
                finally
                {
                    GUILayout.EndVertical();
                }

                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Debug("Setting render failed: " + (view.Name ?? "<unknown>") + " - " + ex.GetType().Name + ": " + ex.Message);
            }
        }
    }
}
