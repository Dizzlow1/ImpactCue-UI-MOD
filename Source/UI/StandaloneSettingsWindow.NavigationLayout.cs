using System;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private enum NavigationDock
        {
            Left,
            Top,
            Right,
            Bottom
        }

        private const float HorizontalNavigationHeight = 74f;
        private const float NavigationContentGap = 16f;
        private static bool _navigationDockDragging;
        private static Vector2 _navigationDockDragMouse;
        private static NavigationDock _navigationDockHoverTarget;
        private static bool _navigationDockHoverTargetValid;

        private static NavigationDock GetNavigationPlacement()
        {
            var value = Plugin.UiNavigationPlacement != null
                ? Plugin.UiNavigationPlacement.Value
                : "Left";

            if (string.Equals(value, "Top", StringComparison.OrdinalIgnoreCase))
                return NavigationDock.Top;
            if (string.Equals(value, "Right", StringComparison.OrdinalIgnoreCase))
                return NavigationDock.Right;
            if (string.Equals(value, "Bottom", StringComparison.OrdinalIgnoreCase))
                return NavigationDock.Bottom;
            return NavigationDock.Left;
        }

        private static void SetNavigationPlacement(NavigationDock dock, bool save)
        {
            if (Plugin.UiNavigationPlacement != null)
                Plugin.UiNavigationPlacement.Value = dock.ToString();

            _categoryScroll = Vector2.zero;
            _subCategoryCenterPending = true;
            _layoutDirty = true;

            if (save)
            {
                SaveMainLayoutToConfig();
                try { Plugin.SaveConfig(); } catch { }
            }
        }

        private static void DrawDockedSettingsBody(Rect fullRect, float bodyTop, float bodyHeight)
        {
            var dock = GetNavigationPlacement();
            var availableWidth = Mathf.Max(1f, _windowRect.width - OuterPadding * 2f);
            Rect navigationRect;
            Rect contentRect;

            if (dock == NavigationDock.Left || dock == NavigationDock.Right)
            {
                const float minimumContentWidth = 520f;
                var maxSidebar = Mathf.Max(150f, availableWidth - NavigationContentGap - minimumContentWidth);
                _sidebarWidth = Mathf.Clamp(_sidebarWidth, 150f, maxSidebar);
                var contentWidth = Mathf.Max(320f, availableWidth - _sidebarWidth - NavigationContentGap);

                if (dock == NavigationDock.Left)
                {
                    navigationRect = new Rect(OuterPadding, bodyTop, _sidebarWidth, bodyHeight);
                    contentRect = new Rect(
                        navigationRect.xMax + NavigationContentGap,
                        bodyTop,
                        contentWidth,
                        bodyHeight);
                }
                else
                {
                    contentRect = new Rect(OuterPadding, bodyTop, contentWidth, bodyHeight);
                    navigationRect = new Rect(
                        contentRect.xMax + NavigationContentGap,
                        bodyTop,
                        _sidebarWidth,
                        bodyHeight);
                }
            }
            else
            {
                var navHeight = Mathf.Min(HorizontalNavigationHeight, Mathf.Max(64f, bodyHeight * 0.24f));
                var contentHeight = Mathf.Max(180f, bodyHeight - navHeight - NavigationContentGap);

                if (dock == NavigationDock.Top)
                {
                    navigationRect = new Rect(OuterPadding, bodyTop, availableWidth, navHeight);
                    contentRect = new Rect(
                        OuterPadding,
                        navigationRect.yMax + NavigationContentGap,
                        availableWidth,
                        contentHeight);
                }
                else
                {
                    contentRect = new Rect(OuterPadding, bodyTop, availableWidth, contentHeight);
                    navigationRect = new Rect(
                        OuterPadding,
                        contentRect.yMax + NavigationContentGap,
                        availableWidth,
                        navHeight);
                }
            }

            DrawNavigationPanel(navigationRect, dock);
            var categoryArea = navigationRect;
            if (dock == NavigationDock.Left || dock == NavigationDock.Right) categoryArea.height -= 56f;
            else categoryArea.width -= 56f;
            GUILayout.BeginArea(categoryArea);
            try
            {
                if (dock == NavigationDock.Left || dock == NavigationDock.Right)
                    DrawCategorySidebar();
                else
                    DrawCategoryHorizontal(categoryArea.width);
            }
            finally
            {
                GUILayout.EndArea();
            }

            DrawDeveloperShortcutOverlay(navigationRect, dock);

            contentRect = DrawSubcategoryBar(contentRect);
            var maxControlWidth = Mathf.Max(170f, contentRect.width - 320f);
            _controlColumnWidth = Mathf.Clamp(_controlColumnWidth, 170f, maxControlWidth);
            GUILayout.BeginArea(contentRect);
            try
            {
                try
                {
                    _settingsViewportHeightForCulling = contentRect.height;
                    DrawSettingsContent(contentRect.width);
                }
                catch (Exception ex)
                {
                    GUILayout.Space(12f);
                    GUILayout.Label(LocalizationManager.GetUiText("settings.error.ui", "Settings UI error"), _settingNameStyle);
                    GUILayout.Label(ex.GetType().Name + ": " + ex.Message, _descriptionStyle);
                    if (Plugin.IsDebugLoggingEnabled)
                        Plugin.Debug("Settings content render failed: " + ex.GetType().Name + ": " + ex.Message);
                }
            }
            finally
            {
                GUILayout.EndArea();
            }

            DrawPageTransition(contentRect);
            if (dock == NavigationDock.Left || dock == NavigationDock.Right)
                HandleNavigationSplitter(navigationRect, dock, bodyTop, bodyHeight);

            if (!(_selectedMajorCategory == SettingsMajorCategoryId.TacticalHud && _selectedCategory == "hud_general" && string.IsNullOrWhiteSpace(_search)) && !ShouldUseTwoColumnSettings(contentRect.width))
                HandleControlSplitter(contentRect, contentRect.y, contentRect.height);

            HandleNavigationDockDrag(navigationRect, dock, fullRect);
            DrawNavigationDockOverlay(fullRect);
        }

        private static void DrawNavigationPanel(Rect rect, NavigationDock dock)
        {
            DrawRoundedFillApprox(new Rect(rect.x - 4f, rect.y - 4f, rect.width + 8f, rect.height + 8f),
                SettingsUiTheme.Colors.SidebarSurface, SettingsUiTheme.Metrics.RadiusCard);
        }

        private static int _horizontalPage;
        private static SettingsMajorCategoryId _lastHorizontalCategory = SettingsMajorCategoryId.None;

        private static void DrawCategoryHorizontal(float width)
        {
            GUILayout.Space(5f);
            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.Space(10f);
                GUILayout.Label(MenuLabel("Drag to dock", "ドラッグで移動"), _sectionCaptionStyle, GUILayout.Width(212f));
                GUILayout.FlexibleSpace();
            }
            finally
            {
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(3f);
            GUILayout.BeginHorizontal();
            try
            {
                var count = MajorCategories.Count;
                if (count > 0 && MajorCategories[count - 1] == SettingsMajorCategoryId.Developer) count--;
                count = Mathf.Min(count, MenuSections.Order.Length);
                var perPage = Mathf.Max(1, Mathf.FloorToInt((width - 106f) / (140f * GetInterfaceFontScale() + 5f)));
                var pages = Mathf.Max(1, (count + perPage - 1) / perPage);
                if (_lastHorizontalCategory != _selectedMajorCategory)
                {
                    _lastHorizontalCategory = _selectedMajorCategory;
                    _horizontalPage = Mathf.Max(0, MajorCategories.IndexOf(_selectedMajorCategory)) / perPage;
                }
                _horizontalPage = Mathf.Clamp(_horizontalPage, 0, pages - 1);
                var first = _horizontalPage * perPage;
                GUILayout.Space(8);
                if (pages > 1 && DrawSubcategoryScrollArrow(MenuIcon.ChevronLeft, true, "dock:left", 34, 32))
                    _horizontalPage = (_horizontalPage + pages - 1) % pages;
                int visible = Mathf.Min(perPage, count - first);
                if (pages > 1) GUILayout.Space(5);
                if (visible > 0)
                {
                    var strip = GUILayoutUtility.GetRect(80f, 32f, GUILayout.ExpandWidth(true), GUILayout.Height(32f));
                    if (Event.current.type == EventType.Repaint)
                        DrawSolidRect(new Rect(strip.x, strip.yMax - 3f, strip.width, 6f), SettingsUiTheme.Colors.FolderSurface);
                    for (int i = 0; i < visible; i++)
                    {
                        var category = MajorCategories[first + i];
                        float left = Mathf.Round(strip.width * i / visible);
                        float right = Mathf.Round(strip.width * (i + 1) / visible);
                        var tab = new Rect(strip.x + left, strip.y, right - left, strip.height - 3f);
                        if (DrawNavigationControl(tab, SettingsMetadataCatalog.GetMajorCategoryLabel(category),
                            category == _selectedMajorCategory, "dock-" + category, true, category))
                            ActivateMajorCategory(category);
                    }
                }
                if (pages > 1) GUILayout.Space(5);
                if (pages > 1 && DrawSubcategoryScrollArrow(MenuIcon.ChevronRight, true, "dock:right", 34, 32))
                    _horizontalPage = (_horizontalPage + 1) % pages;
                GUILayout.Space(8);
            }
            finally
            {
                GUILayout.EndHorizontal();
            }
        }

        private static void ActivateMajorCategory(SettingsMajorCategoryId category)
        {
            CloseInterfacePreferences();
            CloseSelectionPopup();
            _search = string.Empty;
            _directSearchEntry = _pendingSearchFocusEntry = null;
            _searchSuggestionsDirty = true;
            _searchResultsDirty = true;
            GUI.FocusControl(null);
            _tacticalHudCandidate = -1;
            _pendingHudDetails = false;
            _selectedMajorCategory = category;
            RefreshSubcategories();
            _subCategoryCenterPending = true;
            _settingsScroll = Vector2.zero;
            _subCategoryScroll = Vector2.zero;
            _subCategoryScrollTargetX = 0f;
            _keyboardSelectedEntry = null;
            _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
            _settingsVisualPreviewUntil = 0f;
            ClearResetConfirmation();
        }

        private static Rect GetNavigationDragHandle(Rect navigationRect, NavigationDock dock)
        {
            if (dock == NavigationDock.Left || dock == NavigationDock.Right)
                return new Rect(navigationRect.x + 4f, navigationRect.y + 4f, Mathf.Max(32f, navigationRect.width - 8f), 32f);

            return new Rect(navigationRect.x + 4f, navigationRect.y + 2f, Mathf.Min(230f, navigationRect.width - 8f), 28f);
        }

        private static void HandleNavigationDockDrag(Rect navigationRect, NavigationDock dock, Rect fullRect)
        {
            var e = Event.current;
            if (e == null)
                return;

            var controlId = GUIUtility.GetControlID(0x5174, FocusType.Passive);
            var blocked = _profilesOpen || _interfacePreferencesOpen || HasOpenColorPicker || HasOpenSettingContextMenu || HasOpenSelectionPopup;
            if (blocked)
            {
                if (GUIUtility.hotControl == controlId)
                    ReleaseUiPointerControl();
                _navigationDockDragging = false;
                _navigationDockHoverTargetValid = false;
                return;
            }

            var handle = GetNavigationDragHandle(navigationRect, dock);
            switch (e.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (e.button == 0 && handle.Contains(e.mousePosition))
                    {
                        ClaimUiPointerControl(controlId);
                        _navigationDockDragging = true;
                        _navigationDockDragMouse = e.mousePosition;
                        UpdateNavigationDockHover(fullRect, e.mousePosition);
                        e.Use();
                    }
                    break;

                case EventType.MouseDrag:
                    if (_navigationDockDragging && GUIUtility.hotControl == controlId)
                    {
                        _navigationDockDragMouse = e.mousePosition;
                        UpdateNavigationDockHover(fullRect, e.mousePosition);
                        e.Use();
                    }
                    break;

                case EventType.MouseUp:
                    if (_navigationDockDragging && GUIUtility.hotControl == controlId && e.button == 0)
                    {
                        UpdateNavigationDockHover(fullRect, e.mousePosition);
                        if (_navigationDockHoverTargetValid)
                            SetNavigationPlacement(_navigationDockHoverTarget, true);
                        ReleaseUiPointerControl();
                        _navigationDockDragging = false;
                        _navigationDockHoverTargetValid = false;
                        e.Use();
                    }
                    break;
            }
        }

        private static void UpdateNavigationDockHover(Rect fullRect, Vector2 mouse)
        {
            Rect left;
            Rect top;
            Rect right;
            Rect bottom;
            GetNavigationDropZones(fullRect, out left, out top, out right, out bottom);

            _navigationDockHoverTargetValid = true;
            if (left.Contains(mouse))
                _navigationDockHoverTarget = NavigationDock.Left;
            else if (right.Contains(mouse))
                _navigationDockHoverTarget = NavigationDock.Right;
            else if (top.Contains(mouse))
                _navigationDockHoverTarget = NavigationDock.Top;
            else if (bottom.Contains(mouse))
                _navigationDockHoverTarget = NavigationDock.Bottom;
            else
                _navigationDockHoverTargetValid = false;
        }

        private static void GetNavigationDropZones(Rect fullRect, out Rect left, out Rect top, out Rect right, out Rect bottom)
        {
            var topY = HeaderHeight + 7f;
            var bottomY = fullRect.height - FooterHeight - 4f;
            var bodyHeight = Mathf.Max(120f, bottomY - topY);
            var sideWidth = Mathf.Clamp(fullRect.width * 0.16f, 92f, 180f);
            var horizontalHeight = Mathf.Clamp(bodyHeight * 0.18f, 62f, 96f);

            left = new Rect(10f, topY, sideWidth, bodyHeight);
            right = new Rect(fullRect.width - sideWidth - 10f, topY, sideWidth, bodyHeight);
            top = new Rect(sideWidth + 18f, topY, Mathf.Max(100f, fullRect.width - sideWidth * 2f - 36f), horizontalHeight);
            bottom = new Rect(sideWidth + 18f, bottomY - horizontalHeight, Mathf.Max(100f, fullRect.width - sideWidth * 2f - 36f), horizontalHeight);
        }

        private static void DrawNavigationDockOverlay(Rect fullRect)
        {
            if (!_navigationDockDragging)
                return;

            Rect left;
            Rect top;
            Rect right;
            Rect bottom;
            GetNavigationDropZones(fullRect, out left, out top, out right, out bottom);

            DrawNavigationDropZone(left, NavigationDock.Left, "LEFT");
            DrawNavigationDropZone(top, NavigationDock.Top, "TOP");
            DrawNavigationDropZone(right, NavigationDock.Right, "RIGHT");
            DrawNavigationDropZone(bottom, NavigationDock.Bottom, "BOTTOM");

            var ghost = new Rect(_navigationDockDragMouse.x - 70f, _navigationDockDragMouse.y - 18f, 140f, 36f);
            DrawRoundedPanelApprox(
                ghost,
                GetInterfaceTintColor(0.20f, 0.78f),
                GetInterfaceAccentColor(0.56f),
                SettingsUiTheme.Metrics.RadiusMedium);
            GUI.Label(ghost, LocalizationManager.GetUiText("settings.navigation.dragging", "MOVE NAVIGATION"), _smallStyle);
        }

        private static void DrawNavigationDropZone(Rect rect, NavigationDock dock, string fallbackLabel)
        {
            var active = _navigationDockHoverTargetValid && _navigationDockHoverTarget == dock;
            var accent = GetInterfaceAccentColor(active ? 0.92f : 0.35f);
            var fill = active
                ? new Color(accent.r, accent.g, accent.b, 0.20f)
                : new Color(1f, 1f, 1f, 0.045f);
            var border = active
                ? accent
                : new Color(1f, 1f, 1f, 0.12f);

            DrawRoundedPanelApprox(rect, fill, border, SettingsUiTheme.Metrics.RadiusCard);
            var key = "settings.navigation." + dock.ToString().ToLowerInvariant();
            GUI.Label(rect, LocalizationManager.GetUiText(key, fallbackLabel), _sectionCaptionStyle);
        }

        private static void HandleNavigationSplitter(Rect navigationRect, NavigationDock dock, float top, float height)
        {
            var splitterX = dock == NavigationDock.Left
                ? navigationRect.xMax + NavigationContentGap * 0.5f
                : navigationRect.x - NavigationContentGap * 0.5f;
            var rect = new Rect(splitterX - 6f, top + 4f, 12f, Mathf.Max(20f, height - 12f));

            var e = Event.current;
            if (e == null)
                return;

            var controlId = GUIUtility.GetControlID(0x5173, FocusType.Passive);
            var interactionBlocked = _profilesOpen || _interfacePreferencesOpen || HasOpenColorPicker || HasOpenSettingContextMenu || HasOpenSelectionPopup;
            if (interactionBlocked)
            {
                if (GUIUtility.hotControl == controlId)
                    ReleaseUiPointerControl();
                return;
            }

            switch (e.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (e.button == 0 && rect.Contains(e.mousePosition))
                    {
                        ClaimUiPointerControl(controlId);
                        e.Use();
                    }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == controlId)
                    {
                        _sidebarWidth += dock == NavigationDock.Left ? e.delta.x : -e.delta.x;
                        e.Use();
                    }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == controlId)
                    {
                        ReleaseUiPointerControl();
                        SaveMainLayoutToConfig();
                        e.Use();
                    }
                    break;
            }
        }

        private static readonly NavigationDock[] DockChoices =
            { NavigationDock.Left, NavigationDock.Top, NavigationDock.Right, NavigationDock.Bottom };

        private static void DrawNavigationPlacementPreferenceControl()
        {
            var current = GetNavigationPlacement();
            var row = GUILayoutUtility.GetRect(160f, 72f, GUILayout.ExpandWidth(true), GUILayout.Height(72f));
            float width = (row.width - 18f) * .25f;
            for (int i = 0; i < DockChoices.Length; i++)
            {
                var dock = DockChoices[i];
                var rect = new Rect(row.x + i * (width + 6f), row.y, width, row.height);
                bool active = current == dock;
                if (Event.current.type == EventType.Repaint)
                {
                    var accent = GetInterfaceAccentColor();
                    var surface = GUI.enabled && rect.Contains(Event.current.mousePosition)
                        ? SettingsUiTheme.Colors.ControlSurfaceHover : SettingsUiTheme.Colors.ControlSurface;
                    DrawRoundedPanelApprox(rect, active ? Color.Lerp(surface, accent, .17f) : surface,
                        active ? accent : SettingsUiTheme.Colors.BorderSubtle, 8f);
                    float w = Mathf.Min(44f, width - 10f);
                    var screen = new Rect(rect.center.x - w * .5f, rect.y + 11f, w, 30f);
                    DrawRoundedFillApprox(screen, SettingsUiTheme.Colors.WindowSurface, 4f);
                    var bar = new Rect(screen.x + 3f, screen.y + 3f, screen.width - 6f, 24f);
                    if (dock == NavigationDock.Top || dock == NavigationDock.Bottom)
                    {
                        bar.height = 6f;
                        if (dock == NavigationDock.Bottom) bar.y = screen.yMax - 9f;
                    }
                    else
                    {
                        bar.width = 9f;
                        if (dock == NavigationDock.Right) bar.x = screen.xMax - 12f;
                    }
                    DrawRoundedFillApprox(bar, active ? accent : SettingsUiTheme.Colors.TextSecondary, 2f);
                    var name = LocalizationManager.GetUiText("settings.navigation." + dock.ToString().ToLowerInvariant(), dock.ToString());
                    DrawFittedMenuLabel(new Rect(rect.x + 2f, rect.y + 44f, width - 4f, 24f), name, _tabCenteredTextStyle);
                }
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none) && !active)
                    SetNavigationPlacement(dock, true);
            }
        }

        private static void ResetInterfaceLayoutOnly()
        {
            SetNavigationPlacement(NavigationDock.Left, false);
            if (Plugin.UiMainWindowX != null) Plugin.UiMainWindowX.Value = -1f;
            if (Plugin.UiMainWindowY != null) Plugin.UiMainWindowY.Value = -1f;
            if (Plugin.UiMainWindowWidth != null) Plugin.UiMainWindowWidth.Value = -1f;
            if (Plugin.UiMainWindowHeight != null) Plugin.UiMainWindowHeight.Value = -1f;
            if (Plugin.UiSidebarWidth != null) Plugin.UiSidebarWidth.Value = -1f;
            if (Plugin.UiValueColumnWidth != null) Plugin.UiValueColumnWidth.Value = -1f;

            _sidebarWidth = DefaultSidebarWidth;
            _controlColumnWidth = DefaultControlColumnWidth;
            _windowRectInitialized = false;
            _pendingWindowSizeValid = false;
            _settingsScroll = Vector2.zero;
            _categoryScroll = Vector2.zero;
            _subCategoryScroll = Vector2.zero;
            try { Plugin.SaveConfig(); } catch { }
        }
    }
}
