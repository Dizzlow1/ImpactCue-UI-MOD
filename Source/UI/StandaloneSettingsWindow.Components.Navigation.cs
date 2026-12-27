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
            return DrawNavigationControl(rect, label, selected, animationKey, topTab, majorCategory);
        }

        private static bool DrawNavigationControl(Rect rect, string label, bool selected, string animationKey,
            bool topTab, SettingsMajorCategoryId majorCategory)
        {
            var currentEvent = Event.current;
            var hovered = GUI.enabled && currentEvent != null && rect.Contains(currentEvent.mousePosition);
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
                var visualRect = new Rect(rect.x + 2f, rect.y + 1f, Mathf.Max(1f, rect.width - 4f), Mathf.Max(1f, rect.height - 2f));
                var content = rect;
                if (topTab && majorCategory != SettingsMajorCategoryId.None)
                    DrawFolderTabSurface(rect, selected, hover);
                else if (selection > .001f || hover > .001f)
                {
                    var fill = Color.Lerp(Color.white, accent, selection);
                    fill.a = .14f * selection + hover * .055f;
                    DrawRoundedFillApprox(visualRect, fill, 9f);
                }

                var style = topTab ? _tabCenteredTextStyle : _categoryButtonStyle;
                var oldAlignment = style.alignment;
                var oldColor = style.normal.textColor;
                try
                {
                    style.alignment = topTab ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
                    var idleText = Color.Lerp(
                        SettingsUiTheme.Colors.TextSecondary,
                        SettingsUiTheme.Colors.TextPrimary,
                        hover * 0.72f);
                    style.normal.textColor = Color.Lerp(idleText, Color.Lerp(accent, Color.white, .67f), selection);

                    if (topTab)
                    {
                        DrawFittedMenuLabel(new Rect(content.x + 6f, content.y, content.width - 12f, content.height), label, style);
                    }
                    else
                    {
                        var iconColor = Color.Lerp(
                            new Color(0.58f, 0.62f, 0.68f, 0.92f),
                            Color.Lerp(accent, Color.white, .36f),
                            Mathf.Max(selection, hover * .48f));
                        var iconRect = new Rect(rect.x + 12f, rect.center.y - 9f, 18f, 18f);
                        DrawMajorCategoryGlyph(iconRect, majorCategory, iconColor);
                        var textRect = new Rect(rect.x + 39f, rect.y, rect.width - 46f, rect.height);
                        DrawFittedMenuLabel(textRect, label, style);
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
            if (MenuTexture() != null)
            {
                var icon = category switch
                {
                    SettingsMajorCategoryId.Favorites => MenuIcon.Star,
                    SettingsMajorCategoryId.Combat => MenuIcon.Target,
                    SettingsMajorCategoryId.KillFeed => MenuIcon.List,
                    SettingsMajorCategoryId.Audio => MenuIcon.VolumeHigh,
                    SettingsMajorCategoryId.TacticalHud => MenuIcon.Layers,
                    SettingsMajorCategoryId.Advanced => MenuIcon.Settings,
                    SettingsMajorCategoryId.Developer => MenuIcon.Terminal,
                    _ => MenuIcon.Sliders
                };
                MenuGlyph(icon, rect, color);
                return;
            }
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

        private static Texture2D _navGeneralIconTexture;
        private static Texture2D _navCombatIconTexture;
        private static Texture2D _navKillFeedIconTexture;
        private static Texture2D _navAudioIconTexture;
        private static Texture2D _navTacticalHudIconTexture;
        private static Texture2D _navAdvancedIconTexture;
        private static bool _navIconLoadAttempted;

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
            if (_menuTexture != null) UnityEngine.Object.Destroy(_menuTexture);
            _menuTexture = null;
            _menuTextureTried = false;
            if (_impactCueHeaderTexture != null) UnityEngine.Object.Destroy(_impactCueHeaderTexture);
            _impactCueHeaderTexture = null;
            if (_configFileTexture != null) UnityEngine.Object.Destroy(_configFileTexture);
            _configFileTexture = null;
            _impactCueHeaderLoadAttempted = false;
            ReleaseDeveloperShortcutTexture();
            ReleaseDeveloperProfileTexture();
        }

        private static void DrawCategorySidebar()
        {
            var grip = GUILayoutUtility.GetRect(100, 36, GUILayout.ExpandWidth(true), GUILayout.Height(36));
            if (Event.current.type == EventType.Repaint)
            {
                var over = grip.Contains(Event.current.mousePosition);
                MenuGlyph(MenuIcon.LayoutSidebar, new Rect(grip.x + 14, grip.center.y - 8, 16, 16),
                    over ? GetInterfaceAccentColor() : SettingsUiTheme.Colors.TextSecondary);
                DrawFittedMenuLabel(new Rect(grip.x + 39, grip.y, grip.width - 44, grip.height),
                    over ? MenuLabel("Drag to dock", "ドラッグで移動") : MenuLabel("Categories", "カテゴリー"), _sectionCaptionStyle);
            }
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

                    GUILayout.Space(3f);
                }

                GUILayout.Space(4f);
            }
            finally
            {
                GUILayout.EndScrollView();
            }
        }

        private static Rect DrawSubcategoryBar(Rect area)
        {
            if (string.IsNullOrWhiteSpace(_search) &&
                _selectedMajorCategory != SettingsMajorCategoryId.Favorites &&
                _selectedMajorCategory != SettingsMajorCategoryId.Developer)
            {
                if (Categories.Count == 0 || !Categories.Contains(_selectedCategory))
                {
                    RefreshSubcategories();
                    if (Categories.Count > 0 && !Categories.Contains(_selectedCategory)) _selectedCategory = Categories[0];
                }
                bool tactical = _selectedMajorCategory == SettingsMajorCategoryId.TacticalHud;
                if (Categories.Count > 1 || (tactical && Categories.Count > 0))
                {
                    BuildFolderTabs(tactical);
                    if (FolderTabs.Count > 0)
                    {
                        var active = tactical ? TacticalGroup(_selectedCategory) : _selectedCategory;
                        return DrawFolderStrip(area, active);
                    }
                }
            }
            DrawContentPanel(area);
            return area;
        }

        private static Rect DrawFolderStrip(Rect area, string active)
        {
            const float height = SettingsUiTheme.Metrics.SubcategoryTabHeight;
            const float arrow = SettingsUiTheme.Metrics.SubcategoryArrowWidth;
            float total = 0f, left = 0f, right = 0f;
            foreach (var tab in FolderTabs)
            {
                if (tab.Id == active) { left = total; right = left + tab.Width; }
                total += tab.Width;
            }

            bool overflow = total > area.width;
            float margin = overflow ? arrow + 4f : 0f;
            var viewport = new Rect(area.x + margin, area.y, area.width - margin * 2f, height);
            float limit = Mathf.Max(0f, total - viewport.width);
            if (_subCategoryCenterPending || Mathf.Abs(viewport.width - _lastSubCategoryViewportWidth) > .5f)
            {
                _lastSubCategoryViewportWidth = viewport.width;
                _subCategoryCenterPending = false;
                if (left < _subCategoryScrollTargetX || right > _subCategoryScrollTargetX + viewport.width)
                    _subCategoryScrollTargetX = (left + right - viewport.width) * .5f;
            }
            var e = Event.current;
            if (overflow)
            {
                float step = Mathf.Min(SettingsUiTheme.Metrics.SubcategoryScrollStep, viewport.width * .75f);
                if (DrawTabArrowAt(new Rect(area.x, area.y, arrow, height), MenuIcon.ChevronLeft,
                    _subCategoryScrollTargetX > .5f, "tabs:left")) _subCategoryScrollTargetX -= step;
                if (DrawTabArrowAt(new Rect(area.xMax - arrow, area.y, arrow, height), MenuIcon.ChevronRight,
                    _subCategoryScrollTargetX < limit - .5f, "tabs:right")) _subCategoryScrollTargetX += step;
                if (GUI.enabled && e.type == EventType.ScrollWheel && viewport.Contains(e.mousePosition))
                {
                    _subCategoryScrollTargetX += (Mathf.Abs(e.delta.x) > .01f ? e.delta.x : e.delta.y) * 64f;
                    e.Use();
                }
            }
            _subCategoryScrollTargetX = Mathf.Clamp(_subCategoryScrollTargetX, 0f, limit);
            _subCategoryScroll.x = Mathf.Clamp(_subCategoryScroll.x, 0f, limit);
            if (e.type == EventType.Repaint)
            {
                float step = SettingsUiTheme.Motion.SubcategoryScroll * Mathf.Clamp(Time.unscaledDeltaTime, .008f, .05f);
                _subCategoryScroll.x = Plugin.UiReduceMotion?.Value == true ? _subCategoryScrollTargetX :
                    Mathf.MoveTowards(_subCategoryScroll.x, _subCategoryScrollTargetX, step);
            }

            var panel = area;
            panel.yMin = viewport.yMax;
            DrawFolderPanel(panel, !overflow && left == 0f, !overflow && right >= area.width - 1f);
            string chosen = null;
            GUI.BeginGroup(viewport);
            try
            {
                float x = -Mathf.Round(_subCategoryScroll.x);
                foreach (var tab in FolderTabs)
                {
                    var rect = new Rect(x, 0f, tab.Width, height);
                    if (DrawSubcategoryTab(rect, tab.Text, tab.Id == active, tab.Id, true) && tab.Id != active)
                        chosen = tab.Target;
                    x += tab.Width;
                }
            }
            finally { GUI.EndGroup(); }
            if (chosen != null) ActivateSettingsTab(chosen);
            const float inset = 12f;
            return new Rect(panel.x + inset, panel.y + 5f, panel.width - 2f * inset, Mathf.Max(1f, panel.height - 16f));
        }

        private static bool DrawSubcategoryScrollArrow(
            MenuIcon glyph,
            bool enabled,
            string animationKey,
            float width,
            float height)
        {
            var rect = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            return DrawTabArrowAt(rect, glyph, enabled, animationKey);
        }

        private static bool DrawTabArrowAt(Rect rect, MenuIcon glyph, bool enabled, string animationKey)
        {
            var currentEvent = Event.current;
            var hovered = enabled && GUI.enabled && currentEvent != null && rect.Contains(currentEvent.mousePosition);
            var hoverKey = GetCachedAnimationKey(TabScrollAnimationKeyCache, "tabscroll:", animationKey);
            var hover = GetAnimatedButtonValue(ButtonHoverAnimations, hoverKey, hovered ? 1f : 0f, SettingsUiTheme.Motion.HoverFast);

            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                if (hovered)
                    DrawRoundedFillApprox(rect, new Color(1f, 1f, 1f, 0.055f + hover * 0.04f), 8f);
                var ink = enabled ? Color.Lerp(SettingsUiTheme.Colors.TextSecondary, Color.white, hover)
                                  : new Color(.5f, .56f, .64f, .45f);
                MenuGlyph(glyph, new Rect(rect.center.x - 9f, rect.center.y - 9f, 18f, 18f), ink);
            }

            return GUI.Button(rect, GUIContent.none, GUIStyle.none) && enabled;
        }

        private static bool DrawSubcategoryTab(Rect rect, string label, bool selected, string animationKey, bool folder = false)
        {
            var currentEvent = Event.current;
            var hovered = GUI.enabled && currentEvent != null && rect.Contains(currentEvent.mousePosition);
            var hoverKey = GetCachedAnimationKey(NavigationHoverAnimationKeyCache, "nav:", animationKey);
            var selectionKey = GetCachedAnimationKey(NavigationSelectionAnimationKeyCache, "sel:", animationKey);
            var hover = GetAnimatedButtonValue(ButtonHoverAnimations, hoverKey, hovered ? 1f : 0f, SettingsUiTheme.Motion.Hover);
            var selection = GetAnimatedButtonValue(ButtonSelectionAnimations, selectionKey, selected ? 1f : 0f, SettingsUiTheme.Motion.Selection);

            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                var accent = GetInterfaceAccentColor();
                var visualRect = new Rect(rect.x + 1f, rect.y + 1f, Mathf.Max(1f, rect.width - 2f), Mathf.Max(1f, rect.height - 2f));

                if (folder)
                    DrawFolderTabSurface(rect, selected, hover);
                else if (selection > 0.001f)
                {
                    DrawRoundedFillApprox(visualRect, new Color(accent.r, accent.g, accent.b, (.16f + hover * .04f) * selection), 7f);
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
                        folder ? Color.white : Color.Lerp(accent, Color.white, .65f),
                        selection);
                    var labelRect = new Rect(rect.x + 6f, rect.y, rect.width - 12f, rect.height);
                    DrawFittedMenuLabel(labelRect, label, tabStyle);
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
                ? MeasureGuiTextWidth(_tabCenteredTextStyle, label)
                : label.Length * 8f;
            var width = Mathf.Clamp(Mathf.Ceil(measured + 26f), 56f, 248f);
            if (_tabTextStyle != null)
                SubcategoryTabWidthCache[label] = width;
            return width;
        }
    }
}
