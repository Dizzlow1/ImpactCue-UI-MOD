using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static bool DrawNavigationButton(
            string label,
            bool selected,
            string animationKey,
            SettingsMajorCategoryId majorCategory)
        {
            return DrawNavigationButton(
                label,
                selected,
                animationKey,
                CategoryButtonHeight,
                false,
                0f,
                majorCategory);
        }

        private static bool DrawNavigationButton(
            string label,
            bool selected,
            string animationKey,
            float height,
            bool topTab,
            float minWidth = 0f,
            SettingsMajorCategoryId majorCategory = SettingsMajorCategoryId.None)
        {
            GUILayoutOption[] options;
            if (!topTab && minWidth <= 0f && Mathf.Abs(height - CategoryButtonHeight) < 0.01f)
            {
                options = _categoryNavigationLayoutOptions;
                if (options == null)
                {
                    options = new[]
                    {
                        GUILayout.ExpandWidth(true),
                        GUILayout.Height(CategoryButtonHeight)
                    };
                    _categoryNavigationLayoutOptions = options;
                }
            }
            else if (topTab && minWidth <= 0f && Mathf.Abs(height - 32f) < 0.01f)
            {
                options = _fontChoiceNavigationLayoutOptions;
                if (options == null)
                {
                    options = new[]
                    {
                        GUILayout.ExpandWidth(true),
                        GUILayout.Height(32f)
                    };
                    _fontChoiceNavigationLayoutOptions = options;
                }
            }
            else if (minWidth > 0f)
            {
                options = GetNavigationLayoutOptions(minWidth, height, topTab);
            }
            else
            {
                options = new[] { GUILayout.ExpandWidth(true), GUILayout.Height(height) };
            }

            var rect = GUILayoutUtility.GetRect(80f, height, options);
            var currentEvent = Event.current;
            var hovered = currentEvent != null && rect.Contains(currentEvent.mousePosition);
            var hoverKey = GetCachedAnimationKey(NavigationHoverAnimationKeyCache, "nav:", animationKey);
            var selectionKey = GetCachedAnimationKey(NavigationSelectionAnimationKeyCache, "sel:", animationKey);
            var hover = GetAnimatedButtonValue(
                ButtonHoverAnimations,
                hoverKey,
                hovered ? 1f : 0f,
                SettingsUiTheme.Motion.Hover);
            var selection = GetAnimatedButtonValue(
                ButtonSelectionAnimations,
                selectionKey,
                selected ? 1f : 0f,
                SettingsUiTheme.Motion.NavigationSelection);

            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                var accent = GetInterfaceAccentColor();
                if (topTab)
                {
                    if (hover > 0.001f || selection > 0.001f)
                    {
                        var tabFill = Color.Lerp(
                            new Color(1f, 1f, 1f, 0.025f),
                            SettingsUiTheme.Colors.SelectedSurface,
                            selection);
                        DrawRoundedFillApprox(
                            new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f),
                            Color.Lerp(tabFill, SettingsUiTheme.Colors.SurfaceHover, hover * 0.35f),
                            SettingsUiTheme.Metrics.RadiusMedium);
                    }

                    var lineAlpha = Mathf.Lerp(0.18f + hover * 0.32f, 0.92f, selection);
                    var lineWidth = rect.width * Mathf.Lerp(0.28f, 0.72f, Mathf.Max(hover, selection));
                    DrawRoundedFillApprox(
                        new Rect(rect.center.x - lineWidth * 0.5f, rect.yMax - 2f, lineWidth, 2f),
                        new Color(accent.r, accent.g, accent.b, lineAlpha),
                        1f);
                }
                else
                {
                    var visualRect = new Rect(rect.x + 2f, rect.y + 1f, Mathf.Max(1f, rect.width - 4f), Mathf.Max(1f, rect.height - 2f));
                    if (selection > 0.001f)
                    {
                        var selectedFill = Color.Lerp(SettingsUiTheme.Colors.SelectedSurface, SettingsUiTheme.Colors.SurfaceHover, hover * 0.18f);
                        DrawRoundedPanelApprox(
                            visualRect,
                            new Color(selectedFill.r, selectedFill.g, selectedFill.b, Mathf.Lerp(0.72f, 0.94f, selection)),
                            SettingsUiTheme.Colors.BorderSubtle,
                            SettingsUiTheme.Metrics.RadiusMedium);
                        DrawSolidRect(
                            new Rect(visualRect.x + 1f, visualRect.y + 6f, 2f, Mathf.Max(1f, visualRect.height - 12f)),
                            new Color(accent.r, accent.g, accent.b, 0.92f * selection));
                    }
                    else if (hover > 0.001f)
                    {
                        DrawRoundedFillApprox(
                            visualRect,
                            new Color(1f, 1f, 1f, 0.020f + hover * 0.045f),
                            SettingsUiTheme.Metrics.RadiusMedium);
                    }
                }

                var style = topTab ? _tabTextStyle : _categoryButtonStyle;
                var oldAlignment = style.alignment;
                var oldColor = style.normal.textColor;
                try
                {
                    style.alignment = topTab ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
                    var idleText = Color.Lerp(
                        SettingsUiTheme.Colors.TextSecondary,
                        SettingsUiTheme.Colors.TextPrimary,
                        hover * 0.72f);
                    style.normal.textColor = Color.Lerp(idleText, Color.white, selection);

                    if (topTab)
                    {
                        GUI.Label(rect, label, style);
                    }
                    else
                    {
                        var iconColor = Color.Lerp(
                            new Color(0.58f, 0.62f, 0.68f, 0.92f),
                            Color.white,
                            Mathf.Max(selection * 0.92f, hover * 0.48f));
                        var iconRect = new Rect(rect.x + 16f, rect.center.y - 8f, 16f, 16f);
                        DrawMajorCategoryGlyph(iconRect, majorCategory, iconColor);
                        var textRect = new Rect(rect.x + 44f + hover * 1.0f, rect.y, rect.width - 52f, rect.height);
                        GUI.Label(textRect, label, style);
                    }
                }
                finally
                {
                    style.normal.textColor = oldColor;
                    style.alignment = oldAlignment;
                }
            }

            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private static void DrawMajorCategoryGlyph(Rect rect, SettingsMajorCategoryId category, Color color)
        {
            if (category == SettingsMajorCategoryId.Favorites)
            {
                DrawFavoriteStarGlyph(rect, color);
                return;
            }

            EnsureNavigationIconTextures();
            Texture2D texture;
            switch (category)
            {
                case SettingsMajorCategoryId.Combat:
                    texture = _navCombatIconTexture;
                    break;
                case SettingsMajorCategoryId.KillFeed:
                    texture = _navKillFeedIconTexture;
                    break;
                case SettingsMajorCategoryId.Audio:
                    texture = _navAudioIconTexture;
                    break;
                case SettingsMajorCategoryId.TacticalHud:
                    texture = _navTacticalHudIconTexture;
                    break;
                case SettingsMajorCategoryId.Advanced:
                case SettingsMajorCategoryId.Developer:
                    texture = _navAdvancedIconTexture;
                    break;
                case SettingsMajorCategoryId.General:
                case SettingsMajorCategoryId.None:
                default:
                    texture = _navGeneralIconTexture;
                    break;
            }

            if (texture == null)
                return;

            var oldColor = GUI.color;
            try
            {
                GUI.color = color;
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
            }
            finally
            {
                GUI.color = oldColor;
            }
        }

        private static void EnsureNavigationIconTextures()
        {
            if (_navIconLoadAttempted)
                return;

            _navIconLoadAttempted = true;
            _navGeneralIconTexture = ImpactGui.LoadEmbeddedRgba("ImpactCue.Settings.Nav.General.rgba", "ImpactCue Nav General");
            _navCombatIconTexture = ImpactGui.LoadEmbeddedRgba("ImpactCue.Settings.Nav.Combat.rgba", "ImpactCue Nav Combat");
            _navKillFeedIconTexture = ImpactGui.LoadEmbeddedRgba("ImpactCue.Settings.Nav.KillFeed.rgba", "ImpactCue Nav Kill Feed");
            _navAudioIconTexture = ImpactGui.LoadEmbeddedRgba("ImpactCue.Settings.Nav.Audio.rgba", "ImpactCue Nav Audio");
            _navTacticalHudIconTexture = ImpactGui.LoadEmbeddedRgba("ImpactCue.Settings.Nav.TacticalHud.rgba", "ImpactCue Nav Tactical HUD");
            _navAdvancedIconTexture = ImpactGui.LoadEmbeddedRgba("ImpactCue.Settings.Nav.Advanced.rgba", "ImpactCue Nav Advanced");
        }

        private static void ReleaseNavigationIconResources()
        {
            var textures = new[]
            {
                _navGeneralIconTexture,
                _navCombatIconTexture,
                _navKillFeedIconTexture,
                _navAudioIconTexture,
                _navTacticalHudIconTexture,
                _navAdvancedIconTexture
            };
            for (var i = 0; i < textures.Length; i++)
            {
                try
                {
                    if (textures[i] != null)
                        UnityEngine.Object.Destroy(textures[i]);
                }
                catch { }
            }

            _navGeneralIconTexture = null;
            _navCombatIconTexture = null;
            _navKillFeedIconTexture = null;
            _navAudioIconTexture = null;
            _navTacticalHudIconTexture = null;
            _navAdvancedIconTexture = null;
            _navIconLoadAttempted = false;
            ReleaseDeveloperShortcutTexture();
            ReleaseDeveloperProfileTexture();
        }

        private static void DrawCategorySidebar()
        {
            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.Label(
                    LocalizationManager.GetUiText("settings.navigation.title", "NAVIGATION"),
                    _sectionCaptionStyle,
                    GUILayout.ExpandWidth(true));
                GUILayout.Label(
                    LocalizationManager.GetUiText("settings.navigation.drag_hint", "DRAG"),
                    _smallStyle,
                    GUILayout.Width(58f));
            }
            finally
            {
                GUILayout.EndHorizontal();
            }
            GUILayout.Space(10f);

            _categoryScroll = GUILayout.BeginScrollView(
                _categoryScroll,
                false,
                false,
                GUIStyle.none,
                GUI.skin.verticalScrollbar,
                _scrollViewStyle);
            try
            {
                for (var i = 0; i < MajorCategories.Count; i++)
                {
                    var category = MajorCategories[i];
                    if (category == SettingsMajorCategoryId.Developer)
                        continue;

                    var label = SettingsMetadataCatalog.GetMajorCategoryLabel(category);
                    var selected = category == _selectedMajorCategory;
                    if (DrawNavigationButton(
                        label,
                        selected,
                        category.ToString(),
                        category))
                    {
                        ActivateMajorCategory(category);
                    }

                    GUILayout.Space(6f);
                }

                GUILayout.Space(66f);
            }
            finally
            {
                GUILayout.EndScrollView();
            }
        }

        private static void DrawSubcategoryBar(float width)
        {
            if (Categories.Count == 0)
                return;

            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.Label(
                    LocalizationManager.GetUiText("settings.subcategory", "CATEGORY"),
                    _smallStyle,
                    GUILayout.ExpandWidth(true));

                var collapseRect = GUILayoutUtility.GetRect(28f, 24f, GUILayout.Width(28f), GUILayout.Height(24f));
                var collapseHover = Event.current != null && collapseRect.Contains(Event.current.mousePosition);
                if (Event.current == null || Event.current.type == EventType.Repaint)
                {
                    if (collapseHover)
                        DrawRoundedFillApprox(collapseRect, new Color(1f, 1f, 1f, 0.055f), 8f);

                    var oldColor = _arrowButtonStyle.normal.textColor;
                    try
                    {
                        _arrowButtonStyle.normal.textColor = collapseHover
                            ? Color.white
                            : new Color(0.64f, 0.68f, 0.74f, 0.86f);
                        GUI.Label(collapseRect, _subCategoryBarCollapsed ? "›" : "‹", _arrowButtonStyle);
                    }
                    finally
                    {
                        _arrowButtonStyle.normal.textColor = oldColor;
                    }
                }

                if (GUI.Button(collapseRect, GUIContent.none, GUIStyle.none))
                    _subCategoryBarCollapsed = !_subCategoryBarCollapsed;
            }
            finally
            {
                GUILayout.EndHorizontal();
            }

            const float tabHeight = SettingsUiTheme.Metrics.SubcategoryTabHeight;
            const float gap = SettingsUiTheme.Metrics.SubcategoryGap;
            const float arrowWidth = SettingsUiTheme.Metrics.SubcategoryArrowWidth;
            const float scrollStep = SettingsUiTheme.Metrics.SubcategoryScrollStep;

            if (_subCategoryBarCollapsed)
            {
                GUILayout.BeginHorizontal(GUILayout.Height(tabHeight));
                try
                {
                    var selectedLabel = GetCompactSubcategoryLabel(_selectedCategory);
                    var selectedWidth = Mathf.Min(Mathf.Max(112f, GetSubcategoryTabWidth(selectedLabel)), Mathf.Max(112f, width - 8f));
                    var selectedRect = GUILayoutUtility.GetRect(selectedWidth, tabHeight, GUILayout.Width(selectedWidth), GUILayout.Height(tabHeight));
                    if (DrawSubcategoryTab(selectedRect, selectedLabel, true, _selectedCategory))
                        _subCategoryBarCollapsed = false;
                    GUILayout.FlexibleSpace();
                }
                finally
                {
                    GUILayout.EndHorizontal();
                }
                return;
            }

            var totalContentWidth = 0f;
            for (var i = 0; i < Categories.Count; i++)
            {
                totalContentWidth += GetSubcategoryTabWidth(GetCompactSubcategoryLabel(Categories[i]));
                if (i < Categories.Count - 1)
                    totalContentWidth += gap;
            }

            var fullViewportWidth = Mathf.Max(160f, width);
            var hasOverflow = totalContentWidth > fullViewportWidth + 1f;
            var tabViewportWidth = Mathf.Max(120f, fullViewportWidth - (hasOverflow ? arrowWidth * 2f + 12f : 0f));
            var maxScroll = Mathf.Max(0f, totalContentWidth - tabViewportWidth);

            if (Mathf.Abs(tabViewportWidth - _lastSubCategoryViewportWidth) > 0.5f)
            {
                _lastSubCategoryViewportWidth = tabViewportWidth;
                _subCategoryCenterPending = true;
            }

            if (_subCategoryCenterPending)
            {
                var selectedTabX = 0f;
                var selectedTabWidth = 0f;
                var selectedTabFound = false;
                var measureX = 0f;
                for (var i = 0; i < Categories.Count; i++)
                {
                    var category = Categories[i];
                    var compactLabel = GetCompactSubcategoryLabel(category);
                    var tabWidth = GetSubcategoryTabWidth(compactLabel);
                    if (string.Equals(category, _selectedCategory, StringComparison.Ordinal))
                    {
                        selectedTabX = measureX;
                        selectedTabWidth = tabWidth;
                        selectedTabFound = true;
                        break;
                    }

                    measureX += tabWidth + (i < Categories.Count - 1 ? gap : 0f);
                }

                if (hasOverflow && selectedTabFound)
                {
                    var selectedCenter = selectedTabX + (selectedTabWidth * 0.5f);
                    _subCategoryScrollTargetX = selectedCenter - (tabViewportWidth * 0.5f);
                }
                else
                {
                    _subCategoryScrollTargetX = 0f;
                }

                _subCategoryCenterPending = false;
            }

            _subCategoryScrollTargetX = Mathf.Clamp(_subCategoryScrollTargetX, 0f, maxScroll);
            _subCategoryScroll.x = Mathf.Clamp(_subCategoryScroll.x, 0f, maxScroll);
            _subCategoryScroll.y = 0f;

            var currentEvent = Event.current;
            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                var delta = Mathf.Clamp(Time.unscaledDeltaTime, 0.008f, 0.05f);
                _subCategoryScroll.x = Mathf.MoveTowards(
                    _subCategoryScroll.x,
                    _subCategoryScrollTargetX,
                    SettingsUiTheme.Motion.SubcategoryScroll * delta);
            }

            GUILayout.BeginHorizontal(GUILayout.Height(tabHeight));
            try
            {
                if (hasOverflow)
                {
                    var canGoLeft = _subCategoryScrollTargetX > 0.5f || _subCategoryScroll.x > 0.5f;
                    if (DrawSubcategoryScrollArrow("‹", canGoLeft, "tabs:left", arrowWidth, tabHeight))
                    {
                        _subCategoryCenterPending = false;
                        _subCategoryScrollTargetX = Mathf.Clamp(_subCategoryScrollTargetX - scrollStep, 0f, maxScroll);
                    }
                    GUILayout.Space(4f);
                }

                var scrollViewportRect = GUILayoutUtility.GetRect(
                    tabViewportWidth,
                    tabHeight,
                    GUILayout.Width(tabViewportWidth),
                    GUILayout.Height(tabHeight));

                if (GUI.enabled && hasOverflow && currentEvent != null &&
                    currentEvent.type == EventType.ScrollWheel &&
                    scrollViewportRect.Contains(currentEvent.mousePosition))
                {
                    var wheel = Mathf.Abs(currentEvent.delta.x) > 0.01f
                        ? currentEvent.delta.x
                        : currentEvent.delta.y;
                    _subCategoryCenterPending = false;
                    _subCategoryScrollTargetX = Mathf.Clamp(
                        _subCategoryScrollTargetX + wheel * 64f,
                        0f,
                        maxScroll);
                    currentEvent.Use();
                }

                var scrollContentRect = new Rect(0f, 0f, Mathf.Max(tabViewportWidth, totalContentWidth), tabHeight);
                _subCategoryScroll = GUI.BeginScrollView(
                    scrollViewportRect,
                    _subCategoryScroll,
                    scrollContentRect,
                    false,
                    false,
                    GUIStyle.none,
                    GUIStyle.none);
                try
                {
                    var tabX = 0f;
                    for (var i = 0; i < Categories.Count; i++)
                    {
                        var category = Categories[i];
                        var compactLabel = GetCompactSubcategoryLabel(category);
                        var selected = string.Equals(category, _selectedCategory, StringComparison.Ordinal);
                        var tabWidth = GetSubcategoryTabWidth(compactLabel);
                        var tabRect = new Rect(tabX, 0f, tabWidth, tabHeight);

                        if (DrawSubcategoryTab(tabRect, compactLabel, selected, category))
                        {
                            CloseSelectionPopup();
                            _search = string.Empty;
                            _searchSuggestionsDirty = true;
            _searchResultsDirty = true;
                            _pendingSearchFocusEntry = null;
                            SearchSuggestions.Clear();
                            SearchSuggestionKeys.Clear();
                            GUI.FocusControl(null);
                            _selectedCategory = category;
                            _subCategoryCenterPending = true;
                            _settingsScroll = Vector2.zero;
                            _keyboardSelectedEntry = null;
                            _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
                            _settingsVisualPreviewUntil = 0f;
                            ClearResetConfirmation();
                        }

                        tabX += tabWidth + (i < Categories.Count - 1 ? gap : 0f);
                    }
                }
                finally
                {
                    GUI.EndScrollView();
                }

                if (hasOverflow)
                {
                    GUILayout.Space(4f);
                    var canGoRight = _subCategoryScrollTargetX < maxScroll - 0.5f || _subCategoryScroll.x < maxScroll - 0.5f;
                    if (DrawSubcategoryScrollArrow("›", canGoRight, "tabs:right", arrowWidth, tabHeight))
                    {
                        _subCategoryCenterPending = false;
                        _subCategoryScrollTargetX = Mathf.Clamp(_subCategoryScrollTargetX + scrollStep, 0f, maxScroll);
                    }
                }
            }
            finally
            {
                GUILayout.EndHorizontal();
            }

            if (hasOverflow)
            {
                GUILayout.Space(4f);
                var progress = maxScroll > 0.01f ? Mathf.Clamp01(_subCategoryScroll.x / maxScroll) : 0f;
                var trackRect = GUILayoutUtility.GetRect(width, 2f, GUILayout.ExpandWidth(true), GUILayout.Height(2f));
                DrawRoundedFillApprox(trackRect, new Color(1f, 1f, 1f, 0.045f), 1f);
                var thumbWidth = Mathf.Clamp(trackRect.width * (tabViewportWidth / totalContentWidth), 42f, trackRect.width);
                var thumbX = trackRect.x + (trackRect.width - thumbWidth) * progress;
                DrawRoundedFillApprox(new Rect(thumbX, trackRect.y, thumbWidth, trackRect.height), GetInterfaceAccentColor(0.52f), 1f);
            }
        }

        private static bool DrawSubcategoryScrollArrow(
            string glyph,
            bool enabled,
            string animationKey,
            float width,
            float height)
        {
            var rect = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            var currentEvent = Event.current;
            var hovered = enabled && currentEvent != null && rect.Contains(currentEvent.mousePosition);
            var hoverKey = GetCachedAnimationKey(TabScrollAnimationKeyCache, "tabscroll:", animationKey);
            var hover = GetAnimatedButtonValue(ButtonHoverAnimations, hoverKey, hovered ? 1f : 0f, SettingsUiTheme.Motion.HoverFast);

            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                if (hovered)
                    DrawRoundedFillApprox(rect, new Color(1f, 1f, 1f, 0.055f + hover * 0.04f), 8f);
                var old = _arrowButtonStyle.normal.textColor;
                try
                {
                    _arrowButtonStyle.normal.textColor = enabled
                        ? Color.Lerp(new Color(0.62f, 0.66f, 0.72f, 0.86f), Color.white, hover)
                        : new Color(0.38f, 0.40f, 0.44f, 0.38f);
                    GUI.Label(rect, glyph, _arrowButtonStyle);
                }
                finally
                {
                    _arrowButtonStyle.normal.textColor = old;
                }
            }

            return enabled && GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private static bool DrawSubcategoryTab(Rect rect, string label, bool selected, string animationKey)
        {
            var currentEvent = Event.current;
            var hovered = currentEvent != null && rect.Contains(currentEvent.mousePosition);
            var hoverKey = GetCachedAnimationKey(NavigationHoverAnimationKeyCache, "nav:", animationKey);
            var selectionKey = GetCachedAnimationKey(NavigationSelectionAnimationKeyCache, "sel:", animationKey);
            var hover = GetAnimatedButtonValue(ButtonHoverAnimations, hoverKey, hovered ? 1f : 0f, SettingsUiTheme.Motion.Hover);
            var selection = GetAnimatedButtonValue(ButtonSelectionAnimations, selectionKey, selected ? 1f : 0f, SettingsUiTheme.Motion.Selection);

            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                var accent = GetInterfaceAccentColor();
                var visualRect = new Rect(rect.x + 1f, rect.y + 1f, Mathf.Max(1f, rect.width - 2f), Mathf.Max(1f, rect.height - 2f));

                if (selection > 0.001f)
                {
                    var fill = Color.Lerp(
                        SettingsUiTheme.Colors.TabSelected,
                        SettingsUiTheme.Colors.TabSelectedHover,
                        hover * 0.65f);
                    var borderAlpha = Mathf.Lerp(0.0f, 0.58f + hover * 0.16f, selection);
                    DrawRoundedPanelApprox(
                        visualRect,
                        new Color(fill.r, fill.g, fill.b, fill.a * selection),
                        new Color(accent.r, accent.g, accent.b, borderAlpha),
                        SettingsUiTheme.Metrics.RadiusLarge);
                }
                else if (hover > 0.001f)
                {
                    DrawRoundedFillApprox(
                        visualRect,
                        new Color(1f, 1f, 1f, 0.020f + 0.040f * hover),
                        SettingsUiTheme.Metrics.RadiusLarge);
                }

                var tabStyle = _tabCenteredTextStyle ?? _tabTextStyle;
                var oldColor = tabStyle.normal.textColor;
                try
                {
                    var inactiveText = Color.Lerp(
                        SettingsUiTheme.Colors.TabTextIdle,
                        SettingsUiTheme.Colors.TabTextHover,
                        hover);
                    tabStyle.normal.textColor = Color.Lerp(
                        inactiveText,
                        SettingsUiTheme.Colors.TabTextSelected,
                        selection);
                    var labelRect = new Rect(rect.x, rect.y - 0.5f, rect.width, rect.height);
                    GUI.Label(labelRect, label, tabStyle);
                }
                finally
                {
                    tabStyle.normal.textColor = oldColor;
                }
            }

            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private static float MeasureGuiTextWidth(GUIStyle style, string value)
        {
            if (style == null)
                return string.IsNullOrEmpty(value) ? 0f : value.Length * 8f;

            MeasureGuiContent.text = value ?? string.Empty;
            MeasureGuiContent.image = null;
            MeasureGuiContent.tooltip = null;
            return style.CalcSize(MeasureGuiContent).x;
        }

        private static float GetSubcategoryTabWidth(string label)
        {
            if (string.IsNullOrEmpty(label))
                return 112f;

            float cached;
            if (_tabTextStyle != null && SubcategoryTabWidthCache.TryGetValue(label, out cached))
                return cached;

            var measured = _tabTextStyle != null
                ? MeasureGuiTextWidth(_tabTextStyle, label)
                : label.Length * 8f;
            var width = Mathf.Clamp(Mathf.Ceil(measured + 44f), 112f, 232f);
            if (_tabTextStyle != null)
                SubcategoryTabWidthCache[label] = width;
            return width;
        }
    }
}
