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

        private const float HorizontalNavigationHeight = 82f;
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

            var maxControlWidth = Mathf.Max(170f, contentRect.width - 320f);
            _controlColumnWidth = Mathf.Clamp(_controlColumnWidth, 170f, maxControlWidth);

            DrawNavigationPanel(navigationRect, dock);
            GUILayout.BeginArea(navigationRect);
            try
            {
                if (dock == NavigationDock.Left || dock == NavigationDock.Right)
                    DrawCategorySidebar();
                else
                    DrawCategoryHorizontal(navigationRect.width);
            }
            finally
            {
                GUILayout.EndArea();
            }

            DrawDeveloperShortcutOverlay(navigationRect, dock);

            DrawContentPanel(contentRect);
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

            if (dock == NavigationDock.Left || dock == NavigationDock.Right)
                HandleNavigationSplitter(navigationRect, dock, bodyTop, bodyHeight);

            if (!ShouldUseTwoColumnSettings(contentRect.width))
                HandleControlSplitter(contentRect, contentRect.y, contentRect.height);

            HandleNavigationDockDrag(navigationRect, dock, fullRect);
            DrawNavigationDockOverlay(fullRect);
        }

        private static void DrawNavigationPanel(Rect rect, NavigationDock dock)
        {
            DrawRoundedPanelApprox(
                new Rect(rect.x - 4f, rect.y - 4f, rect.width + 8f, rect.height + 8f),
                SettingsUiTheme.Colors.SidebarSurface,
                new Color(1f, 1f, 1f, 0.060f),
                SettingsUiTheme.Metrics.RadiusCard);

        }

        private static void DrawCategoryHorizontal(float width)
        {
            GUILayout.Space(5f);
            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.Space(10f);
                GUILayout.Label(
                    LocalizationManager.GetUiText("settings.navigation.title", "NAVIGATION"),
                    _sectionCaptionStyle,
                    GUILayout.Width(98f));
                GUILayout.Label(
                    LocalizationManager.GetUiText("settings.navigation.drag_hint", "DRAG TO DOCK"),
                    _smallStyle,
                    GUILayout.Width(120f));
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
                GUILayout.Space(8f);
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
                        "dock-" + category,
                        36f,
                        true,
                        0f,
                        category))
                    {
                        ActivateMajorCategory(category);
                    }

                    if (i < MajorCategories.Count - 1)
                        GUILayout.Space(5f);
                }
                GUILayout.Space(8f);
            }
            finally
            {
                GUILayout.EndHorizontal();
            }
        }

        private static void ActivateMajorCategory(SettingsMajorCategoryId category)
        {
            CloseWhatsNew();
            CloseInterfacePreferences();
            CloseSelectionPopup();
            _search = string.Empty;
            _searchSuggestionsDirty = true;
            _searchResultsDirty = true;
            GUI.FocusControl(null);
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
            var blocked = _whatsNewOpen || _interfacePreferencesOpen || HasOpenColorPicker || HasOpenSettingContextMenu || HasOpenSelectionPopup;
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
            DrawSolidRect(new Rect(splitterX, rect.y, 1f, rect.height), new Color(1f, 1f, 1f, 0.07f));

            var e = Event.current;
            if (e == null)
                return;

            var controlId = GUIUtility.GetControlID(0x5173, FocusType.Passive);
            var interactionBlocked = _whatsNewOpen || _interfacePreferencesOpen || HasOpenColorPicker || HasOpenSettingContextMenu || HasOpenSelectionPopup;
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

        private static void DrawNavigationPlacementPreferenceControl()
        {
            var current = GetNavigationPlacement();
            DrawNavigationPlacementPreferenceRow(current, NavigationDock.Left, NavigationDock.Top);
            GUILayout.Space(4f);
            DrawNavigationPlacementPreferenceRow(current, NavigationDock.Right, NavigationDock.Bottom);
        }

        private static void DrawNavigationPlacementPreferenceRow(
            NavigationDock current,
            NavigationDock first,
            NavigationDock second)
        {
            GUILayout.BeginHorizontal();
            try
            {
                DrawNavigationPlacementPreferenceButton(current, first);
                GUILayout.Space(4f);
                DrawNavigationPlacementPreferenceButton(current, second);
            }
            finally
            {
                GUILayout.EndHorizontal();
            }
        }

        private static void DrawNavigationPlacementPreferenceButton(NavigationDock current, NavigationDock dock)
        {
            var selected = current == dock;
            var key = "settings.navigation." + dock.ToString().ToLowerInvariant();
            var label = LocalizationManager.GetUiText(key, dock.ToString().ToUpperInvariant());
            if (DrawActionButton(
                (selected ? "• " : string.Empty) + label,
                selected ? ActionButtonKind.Primary : ActionButtonKind.Standard,
                32f,
                "interface:navigation:" + dock))
            {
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
