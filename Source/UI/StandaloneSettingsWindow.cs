using KeyboardShortcut = BepInEx.Unity.IL2CPP.Configuration.KeyboardShortcut;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static GUI.WindowFunction DrawColorPickerWindowCallback;
        private static GUI.WindowFunction DrawSelectionPopupWindowCallback;
        private static GUI.WindowFunction DrawSettingContextWindowCallback;
        private static GUI.WindowFunction DrawWindowCallback;
        private static GUI.WindowFunction DrawPreviewOverlayWindowCallback;
        private static GUI.WindowFunction DrawHudEditorWindowCallback;
        private sealed class SettingView
        {
            internal ConfigEntryBase Entry;
            internal SettingsMajorCategoryId MajorCategoryId;
            internal string MajorCategory;
            internal string SubcategoryId;
            internal int SubcategoryOrder;
            internal string Category;
            internal string SubcategoryLabel;
            internal string Name;
            internal string Description;
            internal string SearchHeading;
            internal int Order;
            internal bool Beta;
            internal Action<ConfigEntryBase> CustomDrawer;
        }

        private sealed class SubcategoryView
        {
            internal string Id;
            internal SettingsMajorCategoryId MajorCategoryId;
            internal string FullLabel;
            internal string Label;
            internal int Order;
        }

        private sealed class SearchSuggestion
        {
            internal string Label;
            internal string Detail;
            internal int HudPreset = -1;
            internal SettingsMajorCategoryId MajorCategoryId;
            internal string CategoryId;
            internal ConfigEntryBase Entry;
        }

        private delegate string SelectionValueFormatter(ConfigEntryBase entry, object candidate);

        private const int WindowId = 17175;
        private const int HudEditorWindowId = 17176;
        private const int ColorPickerWindowId = 17177;
        private const int PreviewOverlayWindowId = 17178;
        private const int SettingContextWindowId = 17179;
        private const int SelectionPopupWindowId = 17180;
        private const float HeaderHeight = 62f;
        private const float FooterHeight = 52f;
        private const float OuterPadding = 16f;
        private const float DefaultSidebarWidth = 202f;
        private const float CategoryButtonHeight = 38f;
        private const float SearchHeight = 32f;
        private const float DefaultControlColumnWidth = 316f;

        private static readonly List<SettingView> Settings = new List<SettingView>(256);
        private static readonly List<SettingsMajorCategoryId> MajorCategories = new List<SettingsMajorCategoryId>(8);
        private static readonly List<string> Categories = new List<string>(32);
        private static readonly Dictionary<string, SubcategoryView> SubcategoryViews =
            new Dictionary<string, SubcategoryView>(StringComparer.Ordinal);
        private static readonly Dictionary<string, float> ButtonHoverAnimations = new Dictionary<string, float>(StringComparer.Ordinal);
        private static readonly Dictionary<string, float> ButtonPressAnimations = new Dictionary<string, float>(StringComparer.Ordinal);
        private static readonly Dictionary<string, float> ButtonSelectionAnimations = new Dictionary<string, float>(StringComparer.Ordinal);
        private static readonly Dictionary<int, GUIStyle> _roundedFillStyles = new Dictionary<int, GUIStyle>();
        private static readonly Dictionary<int, Texture2D> _roundedFillTextures = new Dictionary<int, Texture2D>();
        private static Texture2D _actionMoreIconTexture;
        private static Texture2D _actionPlayIconTexture;
        private static Texture2D _actionSearchIconTexture;
        private static bool _controlImageLoadAttempted;
        private static int _lastInterfacePreferenceFrame = -1;

        internal enum ActionButtonKind
        {
            Standard,
            Primary,
            Preview,
            Stop,
            Danger,
            HudEditActive
        }

        private static Rect _windowRect;
        private static bool _windowRectInitialized;
        private static float _sidebarWidth = DefaultSidebarWidth;
        private static float _controlColumnWidth = DefaultControlColumnWidth;
        private static bool _windowResizing;
        private static bool _windowMoving;
        private static Vector2 _windowResizeStartMouse;
        private static Rect _windowResizeStartRect;
        private static bool _windowResizeFromTop;
        private static bool _windowResizeFromLeft;
        private static bool _pendingWindowTopYValid;
        private static bool _pendingWindowLeftXValid;
        private static bool _windowMoveDirty;
        private static Vector2 _windowMoveStartMouse;
        private static Rect _windowMoveStartRect;
        private static Vector2 _pendingWindowPosition;
        private static bool _pendingWindowPositionValid;
        private static Vector2 _pendingWindowSize;
        private static bool _pendingWindowSizeValid;

        private static Rect _hudEditorRect;
        private static bool _hudEditorRectInitialized;
        private static bool _hudEditorOpen;
        private static string _hudEditorSearch = string.Empty;
        private static Vector2 _hudEditorScroll;
        private static bool _hudEditorResizing;
        private static Vector2 _hudEditorResizeStartMouse;
        private static Vector2 _hudEditorResizeStartSize;
        private static Vector2 _pendingHudEditorSize;
        private static bool _pendingHudEditorSizeValid;

        private static Vector2 _categoryScroll;
        private static Vector2 _subCategoryScroll;
        private static float _subCategoryScrollTargetX;
        private static Vector2 _settingsScroll;
        private static SettingsMajorCategoryId _selectedMajorCategory = SettingsMajorCategoryId.None;
        private static string _selectedCategory = string.Empty;
        private static string _search = string.Empty;
        private static Rect _searchBarRect;
        private static bool _searchBarRectValid;
        private static ConfigEntryBase _pendingSearchFocusEntry;
        private static readonly List<SearchSuggestion> SearchSuggestions = new List<SearchSuggestion>(8);
        private static readonly HashSet<string> SearchSuggestionKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<SettingView> SearchResultSettings = new List<SettingView>(128);
        private static readonly List<SettingView> HudEditorVisibleSettings = new List<SettingView>(64);
        private static int _settingsLayoutVersion;
        private static int _hudEditorVisibleSettingsLayoutVersion = -1;
        private static string _hudEditorVisibleSettingsSearch = string.Empty;
        private static bool _searchSuggestionsDirty = true;
        private static string _searchSuggestionsQuery = string.Empty;
        private static bool _searchResultsDirty = true;
        private static string _searchResultsQuery = string.Empty;
        private static int _searchSuggestionSelectedIndex;
        private static bool _focusSearchRequested;
        private static readonly Dictionary<string, float> SubcategoryTabWidthCache =
            new Dictionary<string, float>(StringComparer.Ordinal);
        private static bool _subCategoryCenterPending = true;
        private static float _lastSubCategoryViewportWidth = -1f;
        private static readonly List<object> _selectionPopupValues = new List<object>(32);
        private static ConfigEntryBase _selectionPopupEntry;
        private static Rect _selectionPopupRect;
        private static bool _selectionPopupRectInitialized;
        private static Vector2 _selectionPopupScroll;
        private static SelectionValueFormatter _selectionPopupFormatter;
        private static readonly SelectionValueFormatter EnumSelectionFormatter = FormatEnumSelectionValue;
        private static readonly SelectionValueFormatter StringSelectionFormatter = FormatStringSelectionDisplay;
        private static readonly SelectionValueFormatter CrosshairSelectionFormatter = FormatCrosshairSelectionValue;
        private static bool _open;
        private static bool _layoutDirty = true;
        private static bool _resetSectionArmed;
        private static bool _resetAllArmed;
        private static float _resetArmExpiresAt;
        private static ConfigEntryBase _settingContextEntry;
        private static Rect _settingContextRect;
        private static bool _settingContextRectInitialized;
        private static float _killEffectPreviewOverlayUntil;
        private static SettingsVisualPreviewKind _settingsVisualPreviewKind;
        private static float _settingsVisualPreviewUntil;
        private static float _settingsVisualPreviewStartedAt;
        private static float _killEffectPreviewStartedAt;
        private static ConfigEntryBase _keyCaptureEntry;
        private static Rect _keyCaptureScreenRect;
        private static bool _keyCaptureScreenRectValid;
        private static int _keyCapturePaintFrame = -1;
        private static ConfigEntryBase _keyboardSelectedEntry;
        private static readonly List<SettingView> KeyboardVisibleSettings = new List<SettingView>(64);
        private sealed class RangeMetadata
        {
            internal bool HasRange;
            internal float Min;
            internal float Max;
        }

        private static readonly Dictionary<string, string> NumericEditBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, double> NumericEditSourceValues =
            new Dictionary<string, double>(StringComparer.Ordinal);
        private static ConfigEntryBase _activeNumericEditEntry;
        private static string _activeNumericEditKey;
        private static double _activeNumericEditOriginalValue;
        private static readonly Dictionary<ConfigEntryBase, string> NumericEditKeyCache =
            new Dictionary<ConfigEntryBase, string>();
        private static readonly Dictionary<ConfigEntryBase, string> ToggleAnimationKeyCache =
            new Dictionary<ConfigEntryBase, string>();
        private static readonly Dictionary<ConfigEntryBase, string> InlinePreviewAnimationKeyCache =
            new Dictionary<ConfigEntryBase, string>();
        private static readonly Dictionary<string, string> NavigationHoverAnimationKeyCache =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> NavigationSelectionAnimationKeyCache =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> TabScrollAnimationKeyCache =
            new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<ConfigEntryBase, RangeMetadata> RangeMetadataCache =
            new Dictionary<ConfigEntryBase, RangeMetadata>();
        private static readonly Dictionary<ConfigEntryBase, object[]> AcceptableListCache =
            new Dictionary<ConfigEntryBase, object[]>();
        private static readonly Dictionary<Type, object[]> EnumValuesCache =
            new Dictionary<Type, object[]>();
        private static readonly GUIContent MeasureGuiContent = new GUIContent();
        private static readonly GUIContent PreviewButtonContent = new GUIContent();
        private static readonly RectOffset SearchPaddingWithoutClear = new RectOffset(38, 12, 0, 0);
        private static readonly RectOffset SearchPaddingWithClear = new RectOffset(38, 34, 0, 0);

        private static Texture2D _texButton;
        private static Texture2D _texButtonHover;
        private static Texture2D _texButtonActive;
        private static Texture2D _texSelected;
        private static Texture2D _texSelectedHover;
        private static Texture2D _texAccent;
        private static Texture2D _texReset;
        private static Texture2D _texTextField;
        private static Texture2D _texTransparent;
        private static Texture2D _texCategoryHover;
        private static Texture2D _texRowHover;
        private static Texture2D _texCardSurface;
        private static Texture2D _texControlSurface;
        private static Texture2D _texControlHover;

        private static GUIStyle _titleStyle;
        private static GUIStyle _subtitleStyle;
        private static GUIStyle _sectionCaptionStyle;
        private static GUIStyle _categoryButtonStyle;
        private static GUIStyle _categorySelectedStyle;
        private static GUIStyle _settingNameStyle;
        private static GUIStyle _descriptionStyle;
        private static GUIStyle _smallStyle;
        private static GUIStyle _valueLabelStyle;
        private static GUIStyle _footerHintStyle;
        private static GUIStyle _buttonStyle;
        private static GUIStyle _buttonDangerStyle;
        private static GUIStyle _miniButtonStyle;
        private static GUIStyle _selectedValueButtonStyle;
        private static GUIStyle _searchFieldStyle;
        private static GUIStyle _textFieldStyle;
        private static GUIStyle _sliderNumericFieldStyle;
        private static GUIStyle _boxlessLabelStyle;
        private static GUIStyle _advancedBadgeStyle;
        private static GUIStyle _cardStyle;
        private static GUIStyle _scrollViewStyle;
        private static GUIStyle _arrowButtonStyle;
        private static GUIStyle _settingRowStyle;
        private static GUIStyle _settingRowSelectedStyle;
        private static GUIStyle _searchSuggestionTitleStyle;
        private static GUIStyle _searchSuggestionDetailStyle;
        private static GUIStyle _gameButtonTextStyle;
        private static GUIStyle _tabTextStyle;
        private static GUIStyle _tabCenteredTextStyle;
        private static GUIStyle _dropdownValueStyle;
        private static GUIStyle _settingMenuButtonStyle;
        private static GUIStyle _headerActionTextStyle;
        private static GUIStyle _contextMenuItemStyle;
        private static GUIStyle _contextMenuDangerStyle;
        private static GUIStyle _cleanSliderStyle;
        private static GUIStyle _cleanSliderThumbStyle;
        private static GUILayoutOption[] _categoryNavigationLayoutOptions;
        private static GUILayoutOption[] _fontChoiceNavigationLayoutOptions;
        private static ConfigEntryBase _activeSliderConfigEntry;

        internal static bool IsOpen => _open;
        internal static bool IsHudEditorPanelOpen => _hudEditorOpen;
        private static bool HasOpenSelectionPopup => _selectionPopupEntry != null && _selectionPopupValues.Count > 0;
        private static KeyCode _cachedSettingsHotkey = KeyCode.F10;
        private static KeyboardShortcut _cachedSettingsShortcut = new KeyboardShortcut(KeyCode.F10);
        private static int _lastSettingsHotkeyFrame = -1;

        private static int _ownedHotControlId;
        private static bool _pendingKeyboardFocusRelease;

        private static void ClaimUiPointerControl(int controlId)
        {
            GUIUtility.hotControl = controlId;
            _ownedHotControlId = controlId;
        }

        private static void ReleaseUiPointerControl()
        {
            GUIUtility.hotControl = 0;
            _ownedHotControlId = 0;
        }

        private static void ReleaseUiInputOwnership()
        {
            var capturedId = _ownedHotControlId;
            _ownedHotControlId = 0;
            try
            {
                if (capturedId != 0 && GUIUtility.hotControl == capturedId)
                    ReleaseUiPointerControl();
            }
            catch { }

            _pendingKeyboardFocusRelease = true;
            ReleasePendingKeyboardFocus();
        }

        private static void ReleasePendingKeyboardFocus()
        {
            if (!_pendingKeyboardFocusRelease || Event.current == null)
                return;

            try
            {
                GUI.FocusControl(null);
                GUIUtility.keyboardControl = 0;
                _pendingKeyboardFocusRelease = false;
            }
            catch { }
        }

        internal static bool IsPointerOverHudEditorPanel(Vector2 screenPosition)
        {
            return _hudEditorOpen && _hudEditorRect.Contains(screenPosition);
        }

        internal static void MarkLayoutDirty()
        {
            _layoutDirty = true;
            _searchResultsDirty = true;
        }

        internal static void OpenAndFocus(string search)
        {
            CloseHudEditorPanel();
            Open();
            _directSearchEntry = null;
            _keyboardSelectedEntry = _pendingSearchFocusEntry = null;
            _search = search ?? string.Empty;
            _searchSuggestionsDirty = true;
            _searchResultsDirty = true;
            _searchSuggestionSelectedIndex = 0;
            _focusSearchRequested = true;
            _settingsScroll = Vector2.zero;
        }

        internal static void OpenAndSelectSubcategory(SettingsMajorCategoryId majorCategory, string subcategoryId)
        {
            CloseHudEditorPanel();
            Open();
            if (_layoutDirty)
                RebuildLayout();

            _directSearchEntry = _pendingSearchFocusEntry = null;
            _search = string.Empty;
            _searchSuggestionsDirty = true;
            _searchResultsDirty = true;
            _searchSuggestionSelectedIndex = 0;
            _keyboardSelectedEntry = null;
            majorCategory = MenuSections.Route(majorCategory, subcategoryId);
            _selectedMajorCategory = majorCategory;
            subcategoryId = majorCategory == SettingsMajorCategoryId.TacticalHud
                ? NormalizeTacticalHudSubcategory(subcategoryId)
                : subcategoryId;
            RefreshSubcategories();
            if (!string.IsNullOrWhiteSpace(subcategoryId) && Categories.Contains(subcategoryId))
                _selectedCategory = subcategoryId;
            _subCategoryCenterPending = true;
            _subCategoryScroll = Vector2.zero;
            _subCategoryScrollTargetX = 0f;
            _settingsScroll = Vector2.zero;
        }

        internal static void OpenHudEditorPanel(string search)
        {
            if (string.IsNullOrWhiteSpace(search))
                return;

            if (_open)
                Close();

            Plugin.Instance?.OpenConfigEditor();
            _hudEditorSearch = search.Trim();
            _hudEditorOpen = true;
            _hudEditorScroll = Vector2.zero;
            SettingsUiDiagnostics.ResetSession();
            _keyCaptureEntry = null;
            if (_layoutDirty)
                RebuildLayout();
            EnsureHudEditorRect();
            HudEditInputBlocker.RefreshCursorState();
        }

        internal static void CloseHudEditorPanel()
        {
            if (!_hudEditorOpen)
                return;

            CommitActiveNumericEdit();
            CancelSliderConfigBatch(true);
            SaveHudPanelLayoutToConfig();
            _hudEditorOpen = false;
            _keyCaptureEntry = null;
            CloseSelectionPopup();
            CloseColorPicker();
            CloseSettingContextMenu();
            ResetTransientPointerInteractionState();
            ReleaseUiInputOwnership();
            Plugin.Instance?.CloseConfigEditor();
            HudEditInputBlocker.RefreshCursorState();
            ScheduleTransientCacheRelease();
        }

        internal static void CloseForHudEdit()
        {
            if (_open)
                Close();
        }

        internal static void ShowKillEffectPreviewOverlay()
        {
            _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
            _settingsVisualPreviewUntil = 0f;

            _killEffectPreviewStartedAt = Time.unscaledTime;
            _killEffectPreviewOverlayUntil = _killEffectPreviewStartedAt + 2.50f;
        }

        private static void ShowSettingsVisualPreview(SettingsVisualPreviewKind kind)
        {
            if (kind == SettingsVisualPreviewKind.None)
                return;

            _killEffectPreviewOverlayUntil = 0f;
            _settingsVisualPreviewKind = kind;
            _settingsVisualPreviewStartedAt = Time.unscaledTime;

            _settingsVisualPreviewUntil = _settingsVisualPreviewStartedAt + 4.0f;
        }

        internal static void Shutdown()
        {
            CancelSliderConfigBatch(true);
            if (_open)
                Close();
            CloseHudEditorPanel();
            CloseSelectionPopup();
            CloseColorPicker();
            CloseSettingContextMenu();
            CloseInterfacePreferences();
            ResetTransientPointerInteractionState();
            ReleaseUiInputOwnership();
            ReleaseRoundedFillResources();
            ReleaseNavigationIconResources();
            ReleaseFavoriteResources();
            ReleaseControlImageResources();
            ReleaseStyleResources();
            _lastInterfacePreferenceFrame = -1;

            Plugin.Instance?.CloseConfigEditor();
            _open = false;
            _hudEditorOpen = false;
            _keyCaptureEntry = null;
            _keyCaptureScreenRectValid = false;
            _keyCapturePaintFrame = -1;
            _keyboardSelectedEntry = null;
            _pendingSearchFocusEntry = _directSearchEntry = null;
            _nextHudPage = null;
            _sampleLowAmmo = false;
            _search = string.Empty;
            _hudEditorSearch = string.Empty;
            _searchBarRectValid = false;
            _killEffectPreviewOverlayUntil = 0f;
            _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
            _settingsVisualPreviewUntil = 0f;
            _settingsVisualPreviewStartedAt = 0f;
            _killEffectPreviewStartedAt = 0f;
            ResetTacticalHudInspectorState();
            _layoutDirty = true;
            Settings.Clear();
            MajorCategories.Clear();
            Categories.Clear();
            SubcategoryViews.Clear();
            RangeMetadataCache.Clear();
            AcceptableListCache.Clear();
            EnumValuesCache.Clear();
            CancelActiveNumericEdit(false);
            NumericPaintedFields.Clear();
            NumericFieldPool.Clear();
            NumericEditBuffers.Clear();
            NumericEditSourceValues.Clear();
            NumericEditKeyCache.Clear();
            FavoriteSettingIdCache.Clear();
            ToggleAnimationKeyCache.Clear();
            InlinePreviewAnimationKeyCache.Clear();
            NavigationHoverAnimationKeyCache.Clear();
            NavigationSelectionAnimationKeyCache.Clear();
            TabScrollAnimationKeyCache.Clear();
            ButtonHoverAnimations.Clear();
            ButtonPressAnimations.Clear();
            ButtonSelectionAnimations.Clear();
            SearchSuggestions.Clear();
            SearchSuggestionKeys.Clear();
            SearchResultSettings.Clear();
            HudEditorVisibleSettings.Clear();
            _hudEditorVisibleSettingsLayoutVersion = -1;
            _hudEditorVisibleSettingsSearch = string.Empty;
            SearchHighlightCache.Clear();
            ResetCompactSettingCardHeightCache();
            ResetF10LayoutOptionCaches();
            _searchSuggestionSelectedIndex = 0;
            _focusSearchRequested = false;
            _searchSuggestionsDirty = true;
            _searchSuggestionsQuery = string.Empty;
            _searchResultsDirty = true;
            _searchResultsQuery = string.Empty;
            SubcategoryTabWidthCache.Clear();
            _subCategoryCenterPending = true;
            _lastSubCategoryViewportWidth = -1f;
            ReleaseInterfacePreferenceResources();
            ReleaseColorPickerResources();
            ScheduleTransientCacheRelease();
            ReleasePendingTransientCaches();
        }

        internal static void PollHotkey()
        {
            ReleasePendingTransientCaches();
            if (_keyCaptureEntry != null)
                return;

            var hotkey = Plugin.StandaloneSettingsHotkey != null
                ? Plugin.StandaloneSettingsHotkey.Value
                : KeyCode.F10;
            if (Input.GetKeyDown(KeyCode.F10) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)))
            {
                if (!_open) Open();
                return;
            }
            if (hotkey == KeyCode.None)
                return;

            if (hotkey != _cachedSettingsHotkey)
            {
                _cachedSettingsHotkey = hotkey;
                _cachedSettingsShortcut = new KeyboardShortcut(hotkey);
            }

            if (!_cachedSettingsShortcut.IsDown())
                return;

            ToggleFromHotkey();
        }

        internal static void HandleHotkeyEvent()
        {
            ReleasePendingKeyboardFocus();
            var currentEvent = Event.current;
            if (currentEvent == null || currentEvent.type != EventType.KeyDown || _keyCaptureEntry != null)
                return;

            var hotkey = Plugin.StandaloneSettingsHotkey != null
                ? Plugin.StandaloneSettingsHotkey.Value
                : KeyCode.F10;
            if (currentEvent.control && currentEvent.keyCode == KeyCode.F10)
            {
                if (!_open) Open();
                currentEvent.Use();
                return;
            }
            if (hotkey == KeyCode.None || currentEvent.keyCode != hotkey)
                return;

            ToggleFromHotkey();
            currentEvent.Use();
        }

        private static float _lastToggleTime = -10f;

        private static void ToggleFromHotkey()
        {
            if (_lastSettingsHotkeyFrame == Time.frameCount || Time.unscaledTime - _lastToggleTime < 0.16f)
                return;
            _lastSettingsHotkeyFrame = Time.frameCount;
            _lastToggleTime = Time.unscaledTime;

            if (_open)
                Close();
            else
            {
                CloseHudEditorPanel();
                Open();
            }
        }

        internal static bool Previewing { get; private set; }

        private static float _nextWindowWarning;

        private static void ReportWindowFailure(Exception error)
        {
            if (Time.unscaledTime < _nextWindowWarning) return;
            _nextWindowWarning = Time.unscaledTime + 15f;
            Plugin.Log?.LogError("Settings: " + error);
        }

        internal static void Draw()
        {
            if (_open && Event.current.type == EventType.Layout && _nextMenuHit != MenuAction.None)
                ApplyMenuAction();
            if (_open && _keyCaptureEntry == null && Event.current.type == EventType.KeyDown &&
                ((!_profilesOpen && !_interfacePreferencesOpen && !HasOpenColorPicker &&
                  !HasOpenSettingContextMenu && !HasOpenSelectionPopup && Event.current.keyCode == KeyCode.F8)
                 || (Previewing && Event.current.keyCode == KeyCode.Escape)))
            {
                EnsureStyles();
                Previewing = !Previewing;
                GUI.FocusControl(null);
                Event.current.Use();
            }
            if (_open && Previewing)
            {
                var depth = GUI.depth;
                try
                {
                    GUI.depth = -1200;
                    var rect = new Rect(Screen.width * .5f - 126f, 24f, 252f, 38f);
                    DrawRoundedPanelApprox(rect, SettingsUiTheme.Colors.WindowSurface, GetInterfaceAccentColor(.75f), 6f);
                    if (GUI.Button(rect, LocalizationManager.GetUiText("preview.return", "Back to settings    F8  /  Esc"), _headerActionTextStyle))
                        Previewing = false;
                }
                finally { GUI.depth = depth; }
                return;
            }
            if (!_open && !_hudEditorOpen)
                return;

            RecoverTransientPointerInteractionState();
            HandleKeyCaptureMouseEvent();
            HandleHotkeys();

            if (_hudEditorOpen &&
                (Plugin.HudPositionEditMode == null || !Plugin.HudPositionEditMode.Value))
                CloseHudEditorPanel();

            if (!_open && !_hudEditorOpen)
                return;

            EnsureStyles();
            if (_layoutDirty)
                RebuildLayout();

            var diagnosticsEnabled = SettingsUiDiagnostics.Enabled;
            if (diagnosticsEnabled)
                SettingsUiDiagnostics.BeginEvent();

            var previousDepth = GUI.depth;
            var previousEnabled = GUI.enabled;
            var previousColor = GUI.color;
            var previousBackgroundColor = GUI.backgroundColor;
            var previousContentColor = GUI.contentColor;
            var previousMatrix = GUI.matrix;
            var originalSkin = GUI.skin;
            try
            {
                if (_menuSkin != null) GUI.skin = _menuSkin;
                HandleColorPickerOutsideClick();
                HandleSettingContextOutsideClick();
                HandleSelectionPopupOutsideClick();

                if (_open)
                {
                    EnsureWindowRect();
                    EnsureCursorAvailable();

                    if ((_resetSectionArmed || _resetAllArmed) &&
                        Time.realtimeSinceStartup > _resetArmExpiresAt)
                        ClearResetConfirmation();

                    DrawBackdrop();
                    GUI.depth = -10000;
                    var popupBlocksMainWindow =
                        HasOpenColorPicker ||
                        HasOpenSettingContextMenu ||
                        HasOpenSelectionPopup;
                    GUI.enabled = previousEnabled && !popupBlocksMainWindow;
                    var beforeWindow = _windowRect;
                    var returned = beforeWindow;
                    try
                    {
                        returned = GUI.Window(WindowId, _windowRect, (DrawWindowCallback ??= (System.Action<int>)DrawWindow), GUIContent.none, GUIStyle.none);
                    }
                    catch (Exception ex)
                    {
                        ReportWindowFailure(ex);
                    }
                    finally
                    {
                        GUI.enabled = previousEnabled;
                    }
                    if (Mathf.Abs(returned.x - beforeWindow.x) > 0.01f ||
                        Mathf.Abs(returned.y - beforeWindow.y) > 0.01f)
                        _windowMoveDirty = true;
                    _windowRect = returned;
                    ApplyPendingWindowSize();
                    ApplyPendingWindowPosition();
                    if (_windowMoveDirty && !_windowResizing && !_windowMoving)
                    {
                        EnsureWindowRect();
                        SaveMainLayoutToConfig();
                        _windowMoveDirty = false;
                    }
                }

                if (_open && HasActiveVisualPreview())
                {
                    GUI.depth = -20000;
                    GUI.enabled = previousEnabled;
                    try
                    {
                        GUI.Window(
                            PreviewOverlayWindowId,
                            new Rect(0f, 0f, Screen.width, Screen.height),
                            (DrawPreviewOverlayWindowCallback ??= (System.Action<int>)DrawPreviewOverlayWindow),
                            GUIContent.none,
                            GUIStyle.none);
                        GUI.BringWindowToFront(PreviewOverlayWindowId);
                    }
                    catch (Exception ex)
                    {
                        _killEffectPreviewOverlayUntil = 0f;
                        _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
                        _settingsVisualPreviewUntil = 0f;
                        if (Plugin.IsDebugLoggingEnabled)
                            Plugin.Debug("Settings preview overlay failed: " + ex.GetType().Name + ": " + ex.Message);
                    }
                    finally
                    {
                        GUI.enabled = previousEnabled;
                    }
                }

                if ((_open || _hudEditorOpen) && HasOpenSettingContextMenu)
                {
                    GUI.depth = -21500;
                    GUI.enabled = previousEnabled;
                    try
                    {
                        DrawSettingContextOverlayWindow();
                        GUI.BringWindowToFront(SettingContextWindowId);
                    }
                    catch (Exception ex)
                    {
                        CloseSettingContextMenu();
                        if (Plugin.IsDebugLoggingEnabled)
                            Plugin.Debug("Setting context popup failed: " + ex.GetType().Name + ": " + ex.Message);
                    }
                }

                if ((_open || _hudEditorOpen) && HasOpenSelectionPopup)
                {
                    GUI.depth = -21750;
                    GUI.enabled = previousEnabled;
                    try
                    {
                        DrawSelectionPopupOverlayWindow();
                        GUI.BringWindowToFront(SelectionPopupWindowId);
                    }
                    catch (Exception ex)
                    {
                        CloseSelectionPopup();
                        if (Plugin.IsDebugLoggingEnabled)
                            Plugin.Debug("Selection popup failed: " + ex.GetType().Name + ": " + ex.Message);
                    }
                }

                if ((_open || _hudEditorOpen) && HasOpenColorPicker)
                {
                    GUI.depth = -22000;
                    GUI.enabled = previousEnabled;
                    try
                    {
                        DrawColorPickerOverlayWindow();
                        GUI.BringWindowToFront(ColorPickerWindowId);
                    }
                    catch (Exception ex)
                    {
                        CloseColorPicker();
                        if (Plugin.IsDebugLoggingEnabled)
                            Plugin.Debug("Color picker failed: " + ex.GetType().Name + ": " + ex.Message);
                    }
                }

                if (_hudEditorOpen)
                {
                    EnsureHudEditorRect();
                    GUI.depth = -11000;
                    var popupBlocksHudWindow =
                        HasOpenColorPicker ||
                        HasOpenSettingContextMenu ||
                        HasOpenSelectionPopup;
                    GUI.enabled = previousEnabled && !popupBlocksHudWindow;
                    var returnedHud = _hudEditorRect;
                    try
                    {
                        returnedHud = GUI.Window(
                            HudEditorWindowId,
                            _hudEditorRect,
                            (DrawHudEditorWindowCallback ??= (System.Action<int>)DrawHudEditorWindow),
                            GUIContent.none);
                    }
                    catch (Exception ex)
                    {
                        ReportWindowFailure(ex);
                    }
                    finally
                    {
                        GUI.enabled = previousEnabled;
                    }
                    _hudEditorRect = returnedHud;
                    ApplyPendingHudEditorSize();
                }

                if (_settingsVisualPreviewKind != SettingsVisualPreviewKind.None &&
                    Time.unscaledTime >= _settingsVisualPreviewUntil)
                {
                    _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
                }
            }
            finally
            {
                if (GUI.skin != originalSkin) GUI.skin = originalSkin;
                GUI.enabled = previousEnabled;
                GUI.color = previousColor;
                GUI.backgroundColor = previousBackgroundColor;
                GUI.contentColor = previousContentColor;
                GUI.matrix = previousMatrix;
                GUI.depth = previousDepth;
                if (diagnosticsEnabled)
                    SettingsUiDiagnostics.EndEvent();
            }
        }

        private static bool HasActiveVisualPreview()
        {
            return Time.unscaledTime < _killEffectPreviewOverlayUntil ||
                   (_settingsVisualPreviewKind != SettingsVisualPreviewKind.None &&
                    Time.unscaledTime < _settingsVisualPreviewUntil);
        }

        private static void DrawPreviewOverlayWindow(int id)
        {
            var killEffectActive = Time.unscaledTime < _killEffectPreviewOverlayUntil;
            var visualActive = _settingsVisualPreviewKind != SettingsVisualPreviewKind.None &&
                               Time.unscaledTime < _settingsVisualPreviewUntil;
            var framed = killEffectActive || (_settingsVisualPreviewKind == SettingsVisualPreviewKind.KillFeed && visualActive);

            if (framed)
            {
                var width = Mathf.Min(560f, Screen.width - 80f);
                var height = Mathf.Min(250f, Screen.height - 100f);
                var card = new Rect((Screen.width - width) * 0.5f, Mathf.Max(72f, (Screen.height - height) * 0.32f), width, height);
                DrawRoundedPanelApprox(card, new Color(0.030f, 0.034f, 0.043f, 0.995f), new Color(1f, 1f, 1f, 0.055f), 12f);
                GUI.Label(new Rect(card.x + 18f, card.y + 12f, card.width - 70f, 24f),
                    killEffectActive
                        ? LocalizationManager.GetUiText("preview.kill_effect", "KILL EFFECT PREVIEW")
                        : LocalizationManager.GetUiText("preview.kill_feed", "KILL FEED PREVIEW"), _sectionCaptionStyle);

                var closeRect = new Rect(card.xMax - 38f, card.y + 9f, 26f, 24f);
                if (DrawCloseButton(closeRect))
                {
                    _killEffectPreviewOverlayUntil = 0f;
                    _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
                    _settingsVisualPreviewUntil = 0f;
                    return;
                }

                var content = new Rect(card.x + 18f, card.y + 46f, card.width - 36f, card.height - 64f);
                DrawRoundedFillApprox(content, new Color(0.012f, 0.015f, 0.020f, 0.72f), 9f);
                if (killEffectActive)
                {
                    var elapsed = Mathf.Max(0f, Time.unscaledTime - _killEffectPreviewStartedAt);
                    ImpactGui.DrawKillEffectSettingsPreviewCard(content, elapsed);
                }
                else
                {
                    var elapsed = Mathf.Max(0f, Time.unscaledTime - _settingsVisualPreviewStartedAt);
                    ImpactGui.DrawKillFeedSettingsPreviewCard(content, elapsed);
                }
                return;
            }

            if (visualActive)
            {
                var elapsed = Mathf.Max(0f, Time.unscaledTime - _settingsVisualPreviewStartedAt);
                ImpactGui.DrawSettingsVisualPreviewOverlay(_settingsVisualPreviewKind, elapsed);
            }
        }

        private static void HandleKeyCaptureMouseEvent()
        {
            if (_keyCaptureEntry == null)
            {
                _keyCaptureScreenRectValid = false;
                _keyCapturePaintFrame = -1;
                return;
            }

            var currentEvent = Event.current;
            if (currentEvent == null || currentEvent.type != EventType.MouseDown || currentEvent.button != 0)
                return;

            var screenMouse = GUIUtility.GUIToScreenPoint(currentEvent.mousePosition);
            var insideCaptureButton =
                _keyCaptureScreenRectValid &&
                Time.frameCount - _keyCapturePaintFrame <= 2 &&
                _keyCaptureScreenRect.Contains(screenMouse);
            if (insideCaptureButton)
                return;

            _keyCaptureEntry = null;
            _keyCaptureScreenRectValid = false;
            _keyCapturePaintFrame = -1;
            GUI.FocusControl(null);
            GUIUtility.keyboardControl = 0;
        }

        private static void HandleHotkeys()
        {
            var currentEvent = Event.current;
            if (currentEvent == null || currentEvent.type != EventType.KeyDown)
                return;

            if (HudGalleryOpen)
            {
                HandleHudGalleryKeys(currentEvent);
                return;
            }

            if (_profilesOpen)
            {
                if (currentEvent.keyCode == KeyCode.Escape)
                {
                    CloseProfiles();
                    currentEvent.Use();
                }
                return;
            }

            if (HasOpenColorPicker && currentEvent.keyCode == KeyCode.Escape)
            {
                CloseColorPicker();
                currentEvent.Use();
                return;
            }

            if (HasOpenSettingContextMenu && currentEvent.keyCode == KeyCode.Escape)
            {
                CloseSettingContextMenu();
                currentEvent.Use();
                return;
            }

            if (HasOpenSelectionPopup && currentEvent.keyCode == KeyCode.Escape)
            {
                CloseSelectionPopup();
                currentEvent.Use();
                return;
            }

            if (_keyCaptureEntry != null)
            {
                if (currentEvent.keyCode == KeyCode.Escape)
                {
                    _keyCaptureEntry = null;
                    currentEvent.Use();
                    return;
                }

                if (currentEvent.keyCode != KeyCode.None)
                {
                    _keyCaptureEntry.BoxedValue = currentEvent.keyCode;
                    Plugin.SaveConfig();
                    _keyCaptureEntry = null;
                    currentEvent.Use();
                }
                return;
            }

            if (_hudEditorOpen && currentEvent.keyCode == KeyCode.Escape)
            {
                CloseHudEditorPanel();
                currentEvent.Use();
                return;
            }

            if (_activeNumericEditEntry != null)
                return;

            if (_open && !_interfacePreferencesOpen && currentEvent.keyCode == KeyCode.Escape &&
                (_directSearchEntry != null || string.Equals(GUI.GetNameOfFocusedControl(), "ImpactCueSearch", StringComparison.Ordinal)) &&
                !string.IsNullOrWhiteSpace(_search))
            {
                ClearSearch(false);
                currentEvent.Use();
                return;
            }

            if (_open && currentEvent.keyCode == KeyCode.Escape)
            {
                if (_interfacePreferencesOpen && _fontPickerOpen)
                    SetFontPicker(false);
                else if (_interfacePreferencesOpen)
                    CloseInterfacePreferences();
                else
                    Close();
                currentEvent.Use();
                return;
            }

            if (!_open)
                return;

            if (_interfacePreferencesOpen ||
                HasOpenColorPicker ||
                HasOpenSettingContextMenu ||
                HasOpenSelectionPopup)
                return;

            var modifierDown = currentEvent.control || currentEvent.command;
            if (modifierDown && currentEvent.keyCode == KeyCode.F)
            {
                _focusSearchRequested = true;
                currentEvent.Use();
                return;
            }

            var focused = GUI.GetNameOfFocusedControl();
            if (focused == "ImpactCueSearch")
                return;

            if (_selectedMajorCategory == SettingsMajorCategoryId.TacticalHud && _selectedCategory == "hud_general" &&
                string.IsNullOrWhiteSpace(_search) && _keyboardSelectedEntry == null &&
                (currentEvent.keyCode == KeyCode.Return || currentEvent.keyCode == KeyCode.KeypadEnter))
            {
                OpenHudGallery((int)Plugin.PlayerStatusHudPreset.Value);
                currentEvent.Use();
                return;
            }

            switch (currentEvent.keyCode)
            {
                case KeyCode.UpArrow:
                    MoveKeyboardSelection(-1);
                    currentEvent.Use();
                    return;
                case KeyCode.DownArrow:
                    MoveKeyboardSelection(1);
                    currentEvent.Use();
                    return;
                case KeyCode.LeftArrow:
                    NudgeKeyboardSelection(-1);
                    currentEvent.Use();
                    return;
                case KeyCode.RightArrow:
                    NudgeKeyboardSelection(1);
                    currentEvent.Use();
                    return;
                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    ActivateKeyboardSelection();
                    currentEvent.Use();
                    return;
                case KeyCode.R:
                    if (_keyboardSelectedEntry != null)
                    {
                        ResetEntry(_keyboardSelectedEntry);
                        currentEvent.Use();
                    }
                    return;
            }
        }

        private static void BuildKeyboardVisibleSettings()
        {
            KeyboardVisibleSettings.Clear();
            var globalSearch = !string.IsNullOrWhiteSpace(_search);

            if (globalSearch)
            {
                BuildSearchResults();
                for (var i = 0; i < SearchResultSettings.Count; i++)
                    KeyboardVisibleSettings.Add(SearchResultSettings[i]);
                return;
            }

            if (_selectedMajorCategory == SettingsMajorCategoryId.Favorites)
            {
                BuildFavoriteSettingsBuffer();
                for (var i = 0; i < FavoriteSettingsBuffer.Count; i++)
                    KeyboardVisibleSettings.Add(FavoriteSettingsBuffer[i]);
                return;
            }

            BuildResponsiveSettingsBuffer();
            foreach (var section in VisibleSections)
                if (section.IsOpen) KeyboardVisibleSettings.AddRange(section.Items);
        }

        private static void MoveKeyboardSelection(int delta)
        {
            BuildKeyboardVisibleSettings();
            if (KeyboardVisibleSettings.Count == 0)
            {
                _keyboardSelectedEntry = null;
                return;
            }

            var index = -1;
            for (var i = 0; i < KeyboardVisibleSettings.Count; i++)
            {
                if (ReferenceEquals(KeyboardVisibleSettings[i].Entry, _keyboardSelectedEntry))
                {
                    index = i;
                    break;
                }
            }

            if (index < 0)
                index = delta >= 0 ? 0 : KeyboardVisibleSettings.Count - 1;
            else
                index = (index + delta + KeyboardVisibleSettings.Count) % KeyboardVisibleSettings.Count;

            _keyboardSelectedEntry = KeyboardVisibleSettings[index].Entry;
            _pendingSearchFocusEntry = _keyboardSelectedEntry;
        }

        private static void NudgeKeyboardSelection(int direction)
        {
            if (_keyboardSelectedEntry == null)
            {
                MoveKeyboardSelection(1);
                return;
            }

            var entry = _keyboardSelectedEntry;
            if (ReferenceEquals(entry, Plugin.PlayerStatusHudPreset))
            {
                OpenHudGallery(((int)Plugin.PlayerStatusHudPreset.Value + direction + HudPresets.Length) % HudPresets.Length);
                return;
            }
            var type = entry.SettingType;

            if (type == typeof(bool))
            {
                entry.BoxedValue = !(entry.BoxedValue is bool b && b);
                return;
            }

            if (type == typeof(float) && TryGetRange(entry, out var minFloat, out var maxFloat))
            {
                var value = entry.BoxedValue is float f ? f : 0f;
                var step = Mathf.Max((maxFloat - minFloat) / 100f, 0.001f);
                entry.BoxedValue = Mathf.Clamp(value + step * direction, minFloat, maxFloat);
                return;
            }

            if (type == typeof(int) && TryGetRange(entry, out var minIntFloat, out var maxIntFloat))
            {
                var value = entry.BoxedValue is int i ? i : 0;
                entry.BoxedValue = Mathf.Clamp(
                    value + direction,
                    Mathf.RoundToInt(minIntFloat),
                    Mathf.RoundToInt(maxIntFloat));
                return;
            }

            if (type != null && type.IsEnum)
            {
                if (!EnumValuesCache.TryGetValue(type, out var values))
                {
                    values = GetSelectableEnumValues(type);
                    if (values == null || values.Length == 0)
                        return;
                    EnumValuesCache[type] = values;
                }

                if (values == null || values.Length == 0)
                    return;

                var currentIndex = 0;
                for (var i = 0; i < values.Length; i++)
                {
                    if (Equals(values[i], entry.BoxedValue))
                    {
                        currentIndex = i;
                        break;
                    }
                }

                currentIndex = (currentIndex + direction + values.Length) % values.Length;
                entry.BoxedValue = values[currentIndex];
                return;
            }

            if (type == typeof(string) && TryGetAcceptableList(entry, out var list) && list.Length > 0)
            {
                var current = entry.BoxedValue != null ? entry.BoxedValue.ToString() : string.Empty;
                var index = FindListIndex(list, current);
                if (index < 0)
                    index = 0;
                index = (index + direction + list.Length) % list.Length;
                entry.BoxedValue = list[index] != null ? list[index].ToString() : string.Empty;
            }
        }

        private static void ActivateKeyboardSelection()
        {
            if (_keyboardSelectedEntry == null)
            {
                MoveKeyboardSelection(1);
                return;
            }

            if (ReferenceEquals(_keyboardSelectedEntry, Plugin.PlayerStatusHudPreset))
            {
                OpenHudGallery((int)Plugin.PlayerStatusHudPreset.Value);
                return;
            }
            var type = _keyboardSelectedEntry.SettingType;
            if (type == typeof(KeyCode))
            {
                _keyCaptureEntry = _keyboardSelectedEntry;
                return;
            }

            NudgeKeyboardSelection(1);
        }

        private static void Open()
        {
            if (_open)
                return;

            CloseHudEditorPanel();
            Plugin.Instance?.OpenConfigEditor();
            _open = true;
            _classicOpenedAt = Time.unscaledTime;
            _pendingHudDetails = false;
            _layoutDirty = true;
            _settingsScroll = Vector2.zero;
            SettingsUiDiagnostics.ResetSession();
            ClearResetConfirmation();
            CaptureAndUnlockCursor();
        }

        private static void Close()
        {
            _nextMenuHit = default;
            Previewing = false;
            _tacticalHudCandidate = -1;
            _profilesOpen = false;
            if (!_open)
                return;

            CommitActiveNumericEdit();
            CancelSliderConfigBatch(true);
            SaveMainLayoutToConfig();
            _open = false;
            _keyCaptureEntry = null;
            _keyboardSelectedEntry = null;
            CloseSelectionPopup();
            ClearResetConfirmation();
            _killEffectPreviewOverlayUntil = 0f;
            _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
            _settingsVisualPreviewUntil = 0f;
            _settingsVisualPreviewStartedAt = 0f;
            _killEffectPreviewStartedAt = 0f;
            _searchBarRectValid = false;
            _pendingSearchFocusEntry = _directSearchEntry = null;
            _sampleLowAmmo = false;
            _nextHudPage = null;
            _searchSuggestionSelectedIndex = 0;
            _focusSearchRequested = false;
            SearchSuggestions.Clear();
            SearchSuggestionKeys.Clear();
            CloseColorPicker();
            CloseSettingContextMenu();
            CloseInterfacePreferences();
            ResetTransientPointerInteractionState();
            ReleaseUiInputOwnership();
            Plugin.Instance?.CloseConfigEditor();
            RestoreCursor();
            ScheduleTransientCacheRelease();
        }

        private static void RecoverTransientPointerInteractionState()
        {
            if (GUIUtility.hotControl != 0)
                return;

            if (!_windowMoving && !_windowResizing && !_hudEditorResizing && !_navigationDockDragging)
                return;

            ResetTransientPointerInteractionState();
        }

        private static void ResetTransientPointerInteractionState()
        {
            _windowMoving = false;
            _windowResizing = false;
            _windowResizeFromTop = false;
            _windowResizeFromLeft = false;
            _windowMoveDirty = false;
            _pendingWindowPositionValid = false;
            _pendingWindowSizeValid = false;
            _pendingWindowTopYValid = false;
            _pendingWindowLeftXValid = false;

            _hudEditorResizing = false;
            _pendingHudEditorSizeValid = false;

            _navigationDockDragging = false;
            _navigationDockHoverTargetValid = false;
        }

        private static void DrawBackdrop()
        {
            var overlayRect = new Rect(0f, 0f, Screen.width, Screen.height);
            DrawSolidRect(overlayRect, GetInterfaceTintColor(0.14f, 0.56f));

        }

        private static void DrawWindow(int id)
        {
            var previous = GUI.matrix;
            var progress = MotionProgress(_classicOpenedAt, .23f);
            var entering = Event.current.type == EventType.Repaint && progress < 1f;
            try
            {
                if (entering)
                {
                    var s = .98f + .02f * progress;
                    GUIUtility.ScaleAroundPivot(new Vector2(s, s), _windowRect.size * .5f);
                }
                DrawClassicWindow();
                if (entering)
                    DrawRoundedFillApprox(new Rect(0f, 0f, _windowRect.width, _windowRect.height),
                        new Color(.043f, .051f, .063f, .68f * (1f - progress)), 14f);
            }
            finally { if (entering) GUI.matrix = previous; }
        }

        private static void DrawClassicWindow()
        {
            var fullRect = new Rect(0f, 0f, _windowRect.width, _windowRect.height);
            DrawMainWindowFrame(fullRect);

            var overlayEnabled = GUI.enabled;
            if (_profilesOpen) GUI.enabled = false;
            if (!_profilesOpen && !_interfacePreferencesOpen && Event.current.type == EventType.KeyDown)
                HandleSearchSuggestionInput();
            DrawHeader(new Rect(0f, 0f, fullRect.width, HeaderHeight));
            if (!_profilesOpen && !HasOpenSelectionPopup)
            {
                if (Event.current.type != EventType.KeyDown) HandleSearchSuggestionInput();
                HandleMainWindowInteraction(fullRect);
            }

            var preferencesOpen = _interfacePreferencesOpen;
            var bodyEnabled = GUI.enabled;
            if (preferencesOpen)
                GUI.enabled = false;

            var bodyTop = HeaderHeight + 6f;
            var bodyBottom = _windowRect.height - FooterHeight;
            var bodyHeight = Mathf.Max(1f, bodyBottom - bodyTop);

            DrawDockedSettingsBody(fullRect, bodyTop, bodyHeight);

            DrawFooter(new Rect(OuterPadding, _windowRect.height - FooterHeight + 9f,
                _windowRect.width - OuterPadding * 2f, 32f));

            DrawSearchSuggestionsOverlay();
            if (!HasOpenSelectionPopup && !HasOpenColorPicker && !HasOpenSettingContextMenu &&
                !_profilesOpen && !preferencesOpen && !SearchSuggestionsVisible())
                DrawModifiedTooltipOverlay(fullRect);
            if (HudGalleryOpen && Event.current.type == EventType.Repaint)
                DrawRoundedFillApprox(fullRect, new Color(.012f, .016f, .024f, .6f), 14f);

            GUI.enabled = bodyEnabled;
            if (_profilesOpen)
            {
                GUI.enabled = overlayEnabled;
                DrawProfiles(fullRect);
            }
            else if (preferencesOpen)
            {
                DrawSolidRect(
                    new Rect(0f, HeaderHeight - 1f, fullRect.width, fullRect.height - HeaderHeight + 1f),
                    new Color(0f, 0f, 0f, 0.10f));
                GUI.enabled = bodyEnabled;
                try
                {
                    DrawInterfacePreferencesPopover(fullRect);
                }
                catch (Exception ex)
                {
                    _interfacePreferencesOpen = false;
                    if (Plugin.IsDebugLoggingEnabled)
                        Plugin.Debug("Interface settings render failed: " + ex.GetType().Name + ": " + ex.Message);
                }
                finally
                {
                    GUI.enabled = bodyEnabled;
                }
            }

            if (_windowMoving || _windowResizing)
                _windowMoveDirty = true;
        }

        private static void BuildHudEditorVisibleSettings()
        {
            var query = _hudEditorSearch ?? string.Empty;
            if (_hudEditorVisibleSettingsLayoutVersion == _settingsLayoutVersion &&
                string.Equals(_hudEditorVisibleSettingsSearch, query, StringComparison.Ordinal))
                return;

            HudEditorVisibleSettings.Clear();
            for (var i = 0; i < Settings.Count; i++)
            {
                var view = Settings[i];
                if (MatchesSearch(view, query))
                    HudEditorVisibleSettings.Add(view);
            }

            _hudEditorVisibleSettingsLayoutVersion = _settingsLayoutVersion;
            _hudEditorVisibleSettingsSearch = query;
        }

        private static void DrawHudEditorWindow(int id)
        {
            BuildHudEditorVisibleSettings();
            var full = new Rect(0f, 0f, _hudEditorRect.width, _hudEditorRect.height);
            DrawRoundedFillApprox(full, SettingsUiTheme.Colors.WindowSurface, 12f);
            MenuGlyph(MenuIcon.Edit, new Rect(18f, 18f, 20f, 20f), GetInterfaceAccentColor());
            DrawFittedMenuLabel(new Rect(48, 10, full.width - 112, 32), ResolveHudEditorTitle(), _hudHeadingStyle);
            GUI.Label(new Rect(18, 42, full.width - 38, 22), MenuLabel("Edit HUD", "HUD編集"), _subtitleStyle);
            if (DrawWindowCloseButton(new Rect(full.width - 48f, 10f, 32f, 32f)))
            {
                CloseHudEditorPanel();
                return;
            }

            var body = new Rect(16f, 74f, full.width - 32f, Mathf.Max(80f, full.height - 106f));
            GUILayout.BeginArea(body);
            try
            {
                var numericViewportStart1 = NumericPaintedFields.Count;
                _hudEditorScroll = GUILayout.BeginScrollView(
                    _hudEditorScroll,
                    false,
                    false,
                    GUIStyle.none,
                    GUI.skin.verticalScrollbar,
                    _scrollViewStyle);
                try
                {
                    var drawn = 0;
                    for (var i = 0; i < HudEditorVisibleSettings.Count; i++)
                    {
                        var view = HudEditorVisibleSettings[i];

                        try
                        {
                            DrawHudEditorSetting(view, body.width - 24f);
                        }
                        catch (Exception ex)
                        {
                            GUILayout.Label(LocalizationManager.GetUiText("settings.error.hud_ui", "HUD setting UI error"), _descriptionStyle);
                            if (Plugin.IsDebugLoggingEnabled)
                                Plugin.Debug("HUD editor setting render failed: " + ex.GetType().Name + ": " + ex.Message);
                        }
                        drawn++;
                        GUILayout.Space(6f);
                    }

                    if (drawn == 0)
                    {
                        GUILayout.Space(14f);
                        GUILayout.Label(LocalizationManager.GetUiText("settings.empty.no_matching_hud", "No matching HUD settings."), _descriptionStyle);
                    }
                }
                finally
                {
                    GUILayout.EndScrollView();
                    ClipNumericInputViewport(numericViewportStart1);
                }
            }
            finally
            {
                GUILayout.EndArea();
            }

            GUI.Label(
                new Rect(18f, full.height - 28f, full.width - 68f, 20f),
                LocalizationManager.GetUiText("hud_editor.hint", "HUD edit stays active  ·  drag HUD behind this panel"),
                _smallStyle);

            HandleHudEditorResize();
            if (!HasOpenColorPicker && !HasOpenSettingContextMenu && !HasOpenSelectionPopup)
            {
                DrawModifiedTooltipOverlay(full);
                GUI.DragWindow(new Rect(0f, 0f, full.width - 54f, 62f));
            }
        }

        private static void DrawHudEditorSetting(SettingView view, float width)
        {
            if (view == null || view.Entry == null)
                return;

            GUILayout.BeginVertical(_settingRowStyle);
            try
            {
                if (IsSwitchRow(view) && string.IsNullOrEmpty(_hudEditorSearch))
                {
                    DrawSwitchRow(view);
                    return;
                }

                GUILayout.Space(3f);
                GUILayout.Label(view.Name, _settingNameStyle);

                if (view.CustomDrawer == null && !view.Beta && string.IsNullOrEmpty(_hudEditorSearch))
                    SettingHint(view.Description);
                else if (!string.IsNullOrWhiteSpace(view.Description))
                    GUILayout.Label(view.Description, _descriptionStyle, GUILayout.ExpandWidth(true));

                GUILayout.Space(5f);

                if (view.CustomDrawer != null)
                {
                    try
                    {
                        view.CustomDrawer(view.Entry);
                    }
                    catch (Exception ex)
                    {
                        GUILayout.Label(LocalizationManager.GetUiText("settings.error.action_failed", "Action failed") + ": " + ex.Message, _descriptionStyle);
                        if (Plugin.IsDebugLoggingEnabled)
                            Plugin.Debug("HUD custom control failed: " + ex.GetType().Name + ": " + ex.Message);
                    }
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    try
                    {
                        GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                        try
                        {
                            DrawValueControl(view.Entry);
                        }
                        finally
                        {
                            GUILayout.EndVertical();
                        }
                        GUILayout.Space(8f);
                        DrawSettingMenuButton(view.Entry, true);
                    }
                    finally
                    {
                        GUILayout.EndHorizontal();
                    }
                }

                GUILayout.Space(5f);
            }
            finally
            {
                GUILayout.EndVertical();
            }
            DrawRowSeparator();
        }

        private static string ResolveHudEditorTitle()
        {
            BuildHudEditorVisibleSettings();
            if (HudEditorVisibleSettings.Count > 0)
                return HudEditorVisibleSettings[0].SubcategoryLabel;

            return _hudEditorSearch ?? "HUD";
        }

        private static void HandleHudEditorResize()
        {
            var handle = new Rect(_hudEditorRect.width - 24f, _hudEditorRect.height - 24f, 22f, 22f);
            GUI.Label(handle, "↘", _smallStyle);

            var e = Event.current;
            if (e == null)
                return;

            var controlId = GUIUtility.GetControlID(0x2175, FocusType.Passive);
            if (HasOpenColorPicker || HasOpenSettingContextMenu || HasOpenSelectionPopup)
            {
                if (GUIUtility.hotControl == controlId)
                    ReleaseUiPointerControl();
                _hudEditorResizing = false;
                return;
            }

            switch (e.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (e.button == 0 && handle.Contains(e.mousePosition))
                    {
                        ClaimUiPointerControl(controlId);
                        _hudEditorResizing = true;
                        _hudEditorResizeStartMouse = e.mousePosition;
                        _hudEditorResizeStartSize = new Vector2(_hudEditorRect.width, _hudEditorRect.height);
                        e.Use();
                    }
                    break;

                case EventType.MouseDrag:
                    if (_hudEditorResizing && GUIUtility.hotControl == controlId)
                    {
                        var delta = e.mousePosition - _hudEditorResizeStartMouse;
                        _pendingHudEditorSize = _hudEditorResizeStartSize + delta;
                        _pendingHudEditorSizeValid = true;
                        e.Use();
                    }
                    break;

                case EventType.MouseUp:
                    if (_hudEditorResizing && GUIUtility.hotControl == controlId)
                    {
                        ReleaseUiPointerControl();
                        _hudEditorResizing = false;
                        SaveHudPanelLayoutToConfig();
                        e.Use();
                    }
                    break;
            }
        }

        private static void ApplyPendingHudEditorSize()
        {
            if (!_pendingHudEditorSizeValid)
                return;

            _pendingHudEditorSizeValid = false;
            var minWidth = Mathf.Min(390f, Screen.width);
            var minHeight = Mathf.Min(300f, Screen.height);
            _hudEditorRect.width = Mathf.Clamp(
                _pendingHudEditorSize.x,
                minWidth,
                Mathf.Max(minWidth, Mathf.Min(760f, Screen.width - 20f)));
            _hudEditorRect.height = Mathf.Clamp(
                _pendingHudEditorSize.y,
                minHeight,
                Mathf.Max(minHeight, Mathf.Min(760f, Screen.height - 20f)));
            EnsureHudEditorRect();
        }

        private static float _settingsPanelWidth;

        private static void DrawSettingsContent(float width)
        {
            _settingsPanelWidth = width;
            GUILayout.Space(6f);
            var globalSearch = !string.IsNullOrWhiteSpace(_search);

            if (!globalSearch && _selectedMajorCategory == SettingsMajorCategoryId.Developer)
            {
                GUILayout.Space(2f);
                var numericViewportStart1 = NumericPaintedFields.Count;
                _settingsScroll = GUILayout.BeginScrollView(
                    _settingsScroll,
                    false,
                    false,
                    GUIStyle.none,
                    GUI.skin.verticalScrollbar,
                    _scrollViewStyle);
                try
                {
                    DrawDeveloperPage(width);
                }
                finally
                {
                    GUILayout.EndScrollView();
                    ClipNumericInputViewport(numericViewportStart1);
                }
                return;
            }
            var favoritesPage = !globalSearch && _selectedMajorCategory == SettingsMajorCategoryId.Favorites;
            if (!globalSearch && !favoritesPage)
            {
                if (_selectedMajorCategory == SettingsMajorCategoryId.TacticalHud)
                    DrawTacticalTabs(width);
                else if (Categories.Count == 1)
                {
                    DrawSettingsSectionHeading(GetCompactSubcategoryLabel(Categories[0]));
                    GUILayout.Space(8f);
                }
            }

            if (globalSearch || favoritesPage)
            {
                DrawSettingsSectionHeading(globalSearch
                    ? LocalizationManager.GetUiText("settings.search.results", "SEARCH RESULTS")
                    : SettingsMetadataCatalog.GetMajorCategoryLabel(SettingsMajorCategoryId.Favorites));
                GUILayout.Space(8f);
            }

            if (!globalSearch && !favoritesPage &&
                _selectedMajorCategory == SettingsMajorCategoryId.TacticalHud &&
                string.Equals(_selectedCategory, "armor_zones", StringComparison.Ordinal))
            {
                Rect armorPreview = GUILayoutUtility.GetRect(160f, 180f, GUILayout.ExpandWidth(true), GUILayout.Height(180f));
                ArmorZoneHud.DrawSettingsPreview(armorPreview);
            }

            if (!globalSearch &&
                _selectedMajorCategory == SettingsMajorCategoryId.TacticalHud &&
                string.Equals(_selectedCategory, "hud_general", StringComparison.Ordinal))
            {
                var numericViewportStart2 = NumericPaintedFields.Count;
                _settingsScroll = GUILayout.BeginScrollView(
                    _settingsScroll,
                    false,
                    false,
                    GUIStyle.none,
                    GUI.skin.verticalScrollbar,
                    _scrollViewStyle);
                try
                {
                    DrawTacticalHudInspectorPage(width);
                }
                finally
                {
                    GUILayout.EndScrollView();
                    ClipNumericInputViewport(numericViewportStart2);
                }
                return;
            }

            var numericViewportStart3 = NumericPaintedFields.Count;
            _settingsScroll = GUILayout.BeginScrollView(
                _settingsScroll,
                false,
                false,
                GUIStyle.none,
                GUI.skin.verticalScrollbar,
                _scrollViewStyle);

            try
            {
                if (!globalSearch && !favoritesPage && _selectedMajorCategory == SettingsMajorCategoryId.KillFeed &&
                    string.Equals(_selectedCategory, "custom_faction_icons", StringComparison.Ordinal))
                    DrawCustomFactionIconsPanel();
                if (favoritesPage)
                    DrawFavoriteSettingsList(width);
                else
                    DrawResponsiveSettingsList(width, globalSearch);
            }
            finally
            {
                GUILayout.EndScrollView();
                ClipNumericInputViewport(numericViewportStart3);
            }
        }

        private static void AddSearchSuggestion(
            string key,
            string label,
            string detail,
            SettingsMajorCategoryId majorCategory,
            string categoryId,
            ConfigEntryBase entry)
        {
            if (SearchSuggestions.Count >= 8 || string.IsNullOrEmpty(key) || !SearchSuggestionKeys.Add(key))
                return;

            SearchSuggestions.Add(new SearchSuggestion
            {
                Label = label ?? string.Empty,
                Detail = detail ?? string.Empty,
                MajorCategoryId = majorCategory,
                CategoryId = categoryId ?? string.Empty,
                Entry = entry
            });
        }

        private enum InlinePreviewAction
        {
            None,
            HitMarker,
            ArmorHitIcon,
            FloatingDamage,
            KillFeed,
            KillEffect,
            FleshHitSound,
            ArmorHitSound,
            ArmorBreakSound,
            HeadHitSound,
            NormalKillSound,
            HeadshotKillSound,
            BossKillSound
        }

        private static void FinishSliderConfigBatchIfNeeded(ConfigEntryBase entry)
        {
            if (!ReferenceEquals(_activeSliderConfigEntry, entry))
                return;

            var currentEvent = Event.current;
            if (currentEvent == null || currentEvent.rawType != EventType.MouseUp || currentEvent.button != 0)
                return;

            _activeSliderConfigEntry = null;
            Plugin.EndConfigWriteBatch(true);
        }

        private static void CancelSliderConfigBatch(bool save)
        {
            if (_activeSliderConfigEntry == null)
                return;

            _activeSliderConfigEntry = null;
            Plugin.EndConfigWriteBatch(save);
        }

        private static float DrawFloatNumericField(
            ConfigEntryBase entry,
            float value,
            float width,
            bool expandWidth = false)
        {
            DrawNumericField(entry, value, width, expandWidth);
            return value;
        }

        private static int DrawIntNumericField(
            ConfigEntryBase entry,
            int value,
            float width,
            bool expandWidth = false)
        {
            DrawNumericField(entry, value, width, expandWidth);
            return value;
        }

        private static void DrawNumericField(
            ConfigEntryBase entry,
            double value,
            float width,
            bool expandWidth)
        {
            var numericStyle = _sliderNumericFieldStyle ?? _textFieldStyle;
            var fieldRect = GUILayoutUtility.GetRect(
                GUIContent.none, numericStyle, GetNumericFieldLayoutOptions(width, expandWidth));
            if (Event.current == null || Event.current.type != EventType.Repaint)
                return;

            PaintNumberField(entry, value, fieldRect, numericStyle);
        }

        private static bool UsesPercentField(ConfigEntryBase entry) =>
            ReferenceEquals(entry, Plugin.PlayerStatusHudScale) || ReferenceEquals(entry, Plugin.PlayerStatusHudOpacity) ||
            ReferenceEquals(entry, Plugin.UiFontScale);

        private static string NumberText(ConfigEntryBase entry, float value) =>
            UsesPercentField(entry) ? ClassicMenuValues.Percent(value) : FormatNumericFloat(value);

        private static void PaintNumberField(ConfigEntryBase entry, double value, Rect fieldRect, GUIStyle style)
        {
            var key = GetNumericEditKey(entry);
            var active = ReferenceEquals(_activeNumericEditEntry, entry);
            if (!NumericEditBuffers.TryGetValue(key, out var buffer) ||
                (!active && (!NumericEditSourceValues.TryGetValue(key, out var previousValue) ||
                             Math.Abs(previousValue - value) > 0.000001)))
            {
                buffer = entry.SettingType == typeof(int)
                    ? ((int)value).ToString(CultureInfo.InvariantCulture)
                    : NumberText(entry, (float)value);
                NumericEditBuffers[key] = buffer;
                NumericEditSourceValues[key] = value;
            }

            PaintNumericInput(entry, key, fieldRect, style, buffer, active);
        }

        private static void BeginNumericEdit(
            ConfigEntryBase entry,
            string key,
            double currentValue)
        {
            if (entry == null)
                return;

            if (_activeNumericEditEntry != null && !ReferenceEquals(_activeNumericEditEntry, entry))
                CommitActiveNumericEdit();

            _activeNumericEditEntry = entry;
            _activeNumericEditKey = key ?? GetNumericEditKey(entry);
            _activeNumericEditOriginalValue = currentValue;
        }

        private static void CommitActiveNumericEdit()
        {
            var entry = _activeNumericEditEntry;
            if (entry == null)
                return;

            var key = _activeNumericEditKey ?? GetNumericEditKey(entry);
            NumericEditBuffers.TryGetValue(key, out var buffer);
            var committed = false;
            var hasRange = TryGetRange(entry, out var minFloat, out var maxFloat);

            if (entry.SettingType == typeof(float) && TryParseFloat(buffer ?? string.Empty, out var parsedFloat))
            {
                if (UsesPercentField(entry))
                {
                    if (buffer + "%" == ClassicMenuValues.Percent((float)_activeNumericEditOriginalValue))
                    {
                        RestoreNumericEditBuffer(entry, key);
                        ClearActiveNumericEdit();
                        return;
                    }
                    parsedFloat = ClassicMenuValues.ToFraction(parsedFloat);
                }
                var value = hasRange ? Mathf.Clamp(parsedFloat, minFloat, maxFloat) : parsedFloat;
                if (!float.IsNaN(value) && !float.IsInfinity(value))
                {
                    var current = entry.BoxedValue is float existing ? existing : (float)_activeNumericEditOriginalValue;
                    if (Mathf.Abs(current - value) > 0.000001f)
                        entry.BoxedValue = value;
                    NumericEditBuffers[key] = NumberText(entry, value);
                    NumericEditSourceValues[key] = value;
                    committed = true;
                }
            }
            else if (entry.SettingType == typeof(int) && TryParseInt(buffer ?? string.Empty, out var parsedInt))
            {
                var value = parsedInt;
                if (hasRange)
                {
                    var min = Mathf.RoundToInt(minFloat);
                    var max = Mathf.RoundToInt(maxFloat);
                    value = Mathf.Clamp(value, min, max);
                }

                var current = entry.BoxedValue is int existing ? existing : (int)_activeNumericEditOriginalValue;
                if (current != value)
                    entry.BoxedValue = value;
                NumericEditBuffers[key] = value.ToString(CultureInfo.InvariantCulture);
                NumericEditSourceValues[key] = value;
                committed = true;
            }

            if (!committed)
                RestoreNumericEditBuffer(entry, key);
            else
            {
                try { Plugin.SaveConfig(); } catch { }
            }

            ClearActiveNumericEdit();
        }

        private static void CancelActiveNumericEdit(bool restoreBuffer)
        {
            var entry = _activeNumericEditEntry;
            var key = _activeNumericEditKey;
            if (restoreBuffer && entry != null)
                RestoreNumericEditBuffer(entry, key ?? GetNumericEditKey(entry));
            ClearActiveNumericEdit();
        }

        private static void ClearActiveNumericEdit()
        {
            _activeNumericEditEntry = null;
            _activeNumericEditKey = null;
            _activeNumericEditOriginalValue = 0d;
            _numericInputDragging = false;
            _numericInputClearNativeFocus = false;
            _numericInputScrollX = 0f;
        }

        private static void RestoreNumericEditBuffer(ConfigEntryBase entry, string key)
        {
            if (entry == null || string.IsNullOrEmpty(key))
                return;

            if (entry.SettingType == typeof(float))
            {
                var value = entry.BoxedValue is float current ? current : (float)_activeNumericEditOriginalValue;
                NumericEditBuffers[key] = NumberText(entry, value);
                NumericEditSourceValues[key] = value;
            }
            else if (entry.SettingType == typeof(int))
            {
                var value = entry.BoxedValue is int current ? current : (int)_activeNumericEditOriginalValue;
                NumericEditBuffers[key] = value.ToString(CultureInfo.InvariantCulture);
                NumericEditSourceValues[key] = value;
            }
        }

        private static string FormatNumericFloat(float value)
        {
            return value.ToString("0.######", CultureInfo.InvariantCulture);
        }

        private static bool TryParseInt(string value, out int result)
        {
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out result))
                return true;

            return int.TryParse(value, NumberStyles.Integer, CultureInfo.CurrentCulture, out result);
        }

        private static void ResetEntry(ConfigEntryBase entry)
        {
            if (entry == null)
                return;

            try
            {
                entry.BoxedValue = entry.DefaultValue;
            }
            catch { }
        }

        private static void ResetCurrentCategory()
        {
            Plugin.BeginConfigWriteBatch();
            try
            {
                var seen = new HashSet<ConfigEntryBase>();
                for (var i = 0; i < Settings.Count; i++)
                {
                    var view = Settings[i];
                    if (view.MajorCategoryId != _selectedMajorCategory)
                        continue;

                    var categoryId = _selectedMajorCategory == SettingsMajorCategoryId.TacticalHud
                        ? NormalizeTacticalHudSubcategory(view.SubcategoryId)
                        : view.SubcategoryId;
                    if (!string.Equals(categoryId, _selectedCategory, StringComparison.Ordinal))
                        continue;

                    if (view.Entry != null && seen.Add(view.Entry))
                        ResetEntry(view.Entry);
                }

                Plugin.SaveConfig();
                MarkLayoutDirty();
            }
            finally
            {
                Plugin.EndConfigWriteBatch(true);
            }
        }

        private static void ResetAllSettings()
        {
            Plugin.BeginConfigWriteBatch();
            try
            {
                var seen = new HashSet<ConfigEntryBase>();
                for (var i = 0; i < Settings.Count; i++)
                {
                    var entry = Settings[i].Entry;
                    ResetEntryOnce(entry, seen);
                }

                ResetConditionallyBrowsableSettings(seen);

                Plugin.SaveConfig();
                MarkLayoutDirty();
            }
            finally
            {
                Plugin.EndConfigWriteBatch(true);
            }
        }

        private static void ResetEntryOnce(ConfigEntryBase entry, HashSet<ConfigEntryBase> seen)
        {
            if (entry != null && seen != null && seen.Add(entry))
                ResetEntry(entry);
        }

        private static void ResetConditionallyBrowsableSettings(HashSet<ConfigEntryBase> seen)
        {
            if (seen == null)
                return;

            var defaultEntries = new ConfigEntryBase[]
            {
                Plugin.StatusShowHealth, Plugin.StatusShowHealthBar, Plugin.StatusShowHealthIcon, Plugin.StatusShowHealthValue, Plugin.StatusHealthOnlyWhenReduced, Plugin.StatusShowEnergy, Plugin.StatusShowHydration, Plugin.StatusShowWeight,
                Plugin.StatusShowAmmo, Plugin.StatusShowFireMode, Plugin.StatusShowGrenade, Plugin.StatusShowWeaponName,
                Plugin.StatusShowMaxHealth, Plugin.WeaponShowMagazineCapacity, Plugin.WeaponShowAmmoType,
                Plugin.StatusHealthBarX, Plugin.StatusHealthBarY, Plugin.StatusHealthBarScale,
                Plugin.StatusHealthValueX, Plugin.StatusHealthValueY, Plugin.StatusHealthValueScale,
                Plugin.StatusEnergyX, Plugin.StatusEnergyY, Plugin.StatusEnergyScale,
                Plugin.StatusHydrationX, Plugin.StatusHydrationY, Plugin.StatusHydrationScale,
                Plugin.StatusWeightX, Plugin.StatusWeightY, Plugin.StatusWeightScale,
                Plugin.StatusAmmoCountX, Plugin.StatusAmmoCountY, Plugin.StatusAmmoCountScale,
                Plugin.StatusAmmoTypeX, Plugin.StatusAmmoTypeY, Plugin.StatusAmmoTypeScale,
                Plugin.StatusFireModeX, Plugin.StatusFireModeY, Plugin.StatusFireModeScale,
                Plugin.StatusGrenadeX, Plugin.StatusGrenadeY, Plugin.StatusGrenadeScale,
                Plugin.StatusWeaponNameX, Plugin.StatusWeaponNameY, Plugin.StatusWeaponNameScale,
                Plugin.DefaultHealthBarOpacity, Plugin.DefaultHealthValueOpacity, Plugin.DefaultEnergyOpacity,
                Plugin.DefaultHydrationOpacity, Plugin.DefaultWeightOpacity, Plugin.DefaultAmmoCountOpacity,
                Plugin.DefaultAmmoTypeOpacity, Plugin.DefaultFireModeOpacity, Plugin.DefaultGrenadeOpacity,
                Plugin.DefaultWeaponNameOpacity,
                Plugin.StatusHealthWarningPercent, Plugin.StatusHydrationWarningValue, Plugin.StatusEnergyWarningValue,
                Plugin.StatusHealthColor, Plugin.StatusHealthIconColor, Plugin.StatusHealthWarningColor,
                Plugin.StatusHydrationColor, Plugin.StatusEnergyColor
            };
            for (var i = 0; i < defaultEntries.Length; i++)
                ResetEntryOnce(defaultEntries[i], seen);

            if (Plugin.TacticalGlassParts != null)
            {
                for (var i = 0; i < Plugin.TacticalGlassParts.Length; i++)
                {
                    var part = Plugin.TacticalGlassParts[i];
                    if (part == null)
                        continue;
                    ResetEntryOnce(part.Visible, seen);
                    ResetEntryOnce(part.X, seen);
                    ResetEntryOnce(part.Y, seen);
                    ResetEntryOnce(part.Scale, seen);
                    ResetEntryOnce(part.Opacity, seen);
                }
            }
            ResetEntryOnce(Plugin.TacticalGlassShowMagazineCapacity, seen);
            ResetEntryOnce(Plugin.TacticalGlassBackgroundVisible, seen);
            ResetEntryOnce(Plugin.TacticalGlassBackgroundOpacity, seen);

            if (Plugin.StripParts != null)
            {
                for (var i = 0; i < Plugin.StripParts.Length; i++)
                {
                    var part = Plugin.StripParts[i];
                    if (part == null)
                        continue;
                    ResetEntryOnce(part.Visible, seen);
                    ResetEntryOnce(part.X, seen);
                    ResetEntryOnce(part.Y, seen);
                    ResetEntryOnce(part.Scale, seen);
                    ResetEntryOnce(part.Opacity, seen);
                }
            }
            ResetEntryOnce(Plugin.StripAccent, seen);

            ResetEntryOnce(Plugin.CompassManualInfoSide, seen);
            ResetEntryOnce(Plugin.CompassArcFocusAngle, seen);
            ResetEntryOnce(Plugin.CompassArcMarkerSpacing, seen);
            ResetEntryOnce(Plugin.CompassArcLaneSpacing, seen);
            ResetEntryOnce(Plugin.CompassFocusRailFocusAngle, seen);
            ResetEntryOnce(Plugin.CompassFocusRailLength, seen);
            ResetEntryOnce(Plugin.CompassFocusRailMarkerSpacing, seen);
            ResetEntryOnce(Plugin.CompassFocusRailShowDistance, seen);
            ResetEntryOnce(Plugin.CompassFocusRailShowFocusName, seen);
            ResetEntryOnce(Plugin.CompassFocusRailShowVerticalDelta, seen);
            ResetEntryOnce(Plugin.CompassFocusRailStackNearbyMarkers, seen);
            ResetEntryOnce(Plugin.CompassFocusRailShowEdgeIndicators, seen);

            ResetEntryOnce(Plugin.DebugLogging, seen);
            ResetEntryOnce(Plugin.DumpRuntimeAuditAction, seen);
        }

        private static void ClearResetConfirmation()
        {
            _resetSectionArmed = false;
            _resetAllArmed = false;
            _resetPreferenceScope = -1;
            _resetArmExpiresAt = 0f;
        }

        private static string GetCompactSubcategoryLabel(string categoryId)
        {
            if (_selectedMajorCategory == SettingsMajorCategoryId.TacticalHud)
            {
                var label = CompactTacticalTab(categoryId);
                if (label != null) return label;
            }
            if (!string.IsNullOrEmpty(categoryId) &&
                SubcategoryViews.TryGetValue(categoryId, out var view) &&
                !string.IsNullOrWhiteSpace(view.Label))
                return view.Label;

            return string.IsNullOrWhiteSpace(categoryId) ? "Other" : categoryId;
        }

        private static string GetFullSubcategoryLabel(string categoryId)
        {
            if (!string.IsNullOrEmpty(categoryId) &&
                SubcategoryViews.TryGetValue(categoryId, out var view) &&
                !string.IsNullOrWhiteSpace(view.FullLabel))
                return view.FullLabel;

            return GetCompactSubcategoryLabel(categoryId);
        }

        private static int GetSubcategoryOrder(string categoryId)
        {
            if (!string.IsNullOrEmpty(categoryId) &&
                SubcategoryViews.TryGetValue(categoryId, out var view))
                return view.Order;

            return 999;
        }

        private static void RebuildLayout()
        {
            _layoutDirty = false;
            unchecked { _settingsLayoutVersion++; }
            InvalidateLocalizedSearchCaches();
            ResetCompactSettingCardHeightCache();
            Settings.Clear();
            MajorCategories.Clear();
            Categories.Clear();
            SubcategoryViews.Clear();
            SubcategoryTabWidthCache.Clear();
            _searchSuggestionsDirty = true;
            _searchResultsDirty = true;
            SearchResultSettings.Clear();
            _subCategoryCenterPending = true;
            RangeMetadataCache.Clear();
            AcceptableListCache.Clear();
            CancelActiveNumericEdit(false);
            NumericPaintedFields.Clear();
            NumericFieldPool.Clear();
            NumericEditBuffers.Clear();
            NumericEditSourceValues.Clear();
            NumericEditKeyCache.Clear();
            FavoriteSettingIdCache.Clear();
            ToggleAnimationKeyCache.Clear();
            InlinePreviewAnimationKeyCache.Clear();
            NavigationHoverAnimationKeyCache.Clear();
            NavigationSelectionAnimationKeyCache.Clear();
            TabScrollAnimationKeyCache.Clear();

            var instance = Plugin.Instance;
            if (instance == null || instance.Config == null)
                return;

            foreach (var pair in instance.Config)
            {
                var entry = pair.Value;
                if (entry == null)
                    continue;

                var metadata = Plugin.GetStandaloneSettingMetadata(entry);
                if (metadata == null || !metadata.Browsable)
                    continue;

                var subcategoryId = string.IsNullOrWhiteSpace(metadata.SubcategoryId)
                    ? "other"
                    : metadata.SubcategoryId;
                var majorLabel = string.IsNullOrWhiteSpace(metadata.MajorCategoryLabel)
                    ? SettingsMetadataCatalog.GetMajorCategoryLabel(metadata.MajorCategoryId)
                    : metadata.MajorCategoryLabel;
                var categoryLabel = string.IsNullOrWhiteSpace(metadata.Category)
                    ? entry.Definition.Section ?? "Other"
                    : metadata.Category;
                var subcategoryLabel = string.IsNullOrWhiteSpace(metadata.SubcategoryLabel)
                    ? categoryLabel
                    : metadata.SubcategoryLabel;
                var settingName = string.IsNullOrWhiteSpace(metadata.Name)
                    ? entry.Definition.Key ?? "Setting"
                    : metadata.Name;

                Settings.Add(new SettingView
                {
                    Entry = entry,
                    MajorCategoryId = metadata.MajorCategoryId,
                    MajorCategory = majorLabel,
                    SubcategoryId = subcategoryId,
                    SubcategoryOrder = metadata.SubcategoryOrder,
                    Category = categoryLabel,
                    SubcategoryLabel = subcategoryLabel,
                    Name = settingName,
                    Description = metadata.Description ?? string.Empty,
                    SearchHeading = majorLabel + "   /   " + subcategoryLabel,
                    Order = metadata.Order,
                    Beta = metadata.Beta,
                    CustomDrawer = metadata.CustomDrawer
                });

                if (!SubcategoryViews.ContainsKey(subcategoryId))
                {
                    SubcategoryViews[subcategoryId] = new SubcategoryView
                    {
                        Id = subcategoryId,
                        MajorCategoryId = metadata.MajorCategoryId,
                        FullLabel = subcategoryLabel,
                        Label = subcategoryLabel,
                        Order = metadata.SubcategoryOrder
                    };
                }
            }

            Settings.Sort(CompareSettings);

            for (var i = 0; i < Settings.Count; i++)
            {
                var major = Settings[i].MajorCategoryId;
                if (major != SettingsMajorCategoryId.None && !MajorCategories.Contains(major))
                    MajorCategories.Add(major);
            }

            if (!MajorCategories.Contains(SettingsMajorCategoryId.Favorites))
                MajorCategories.Add(SettingsMajorCategoryId.Favorites);
            if (!MajorCategories.Contains(SettingsMajorCategoryId.Developer))
                MajorCategories.Add(SettingsMajorCategoryId.Developer);

            MajorCategories.Sort((a, b) => MenuSections.Index(a).CompareTo(MenuSections.Index(b)));

            if (MajorCategories.Count == 0)
                _selectedMajorCategory = SettingsMajorCategoryId.None;
            else if (!MajorCategories.Contains(_selectedMajorCategory))
                _selectedMajorCategory = MajorCategories.Contains(SettingsMajorCategoryId.TacticalHud)
                    ? SettingsMajorCategoryId.TacticalHud
                    : MajorCategories[0];

            RefreshSubcategories();
        }

        private static void RefreshSubcategories()
        {
            Categories.Clear();
            _subCategoryCenterPending = true;

            if (_selectedMajorCategory == SettingsMajorCategoryId.Favorites)
            {
                _selectedCategory = "favorites";
                return;
            }

            for (var i = 0; i < Settings.Count; i++)
            {
                var view = Settings[i];
                if (view.MajorCategoryId != _selectedMajorCategory)
                    continue;

                var subcategoryId = view.SubcategoryId;
                if (_selectedMajorCategory == SettingsMajorCategoryId.TacticalHud &&
                    IsCompactHudInspectorSubcategory(subcategoryId))
                    continue;

                if (!Categories.Contains(subcategoryId))
                    Categories.Add(subcategoryId);
            }

            Categories.Sort((a, b) =>
            {
                var sort = GetSubcategoryOrder(a).CompareTo(GetSubcategoryOrder(b));
                if (sort != 0)
                    return sort;
                return string.Compare(
                    GetCompactSubcategoryLabel(a),
                    GetCompactSubcategoryLabel(b),
                    StringComparison.OrdinalIgnoreCase);
            });

            if (Categories.Count == 0)
            {
                _selectedCategory = string.Empty;
                return;
            }

            if (!Categories.Contains(_selectedCategory))
                _selectedCategory = Categories[0];
        }

        private static int CompareSettings(SettingView a, SettingView b)
        {
            var majorCompare = ((int)a.MajorCategoryId).CompareTo((int)b.MajorCategoryId);
            if (majorCompare != 0)
                return majorCompare;

            var categoryCompare = a.SubcategoryOrder.CompareTo(b.SubcategoryOrder);
            if (categoryCompare != 0)
                return categoryCompare;

            categoryCompare = string.Compare(a.SubcategoryId, b.SubcategoryId, StringComparison.Ordinal);
            if (categoryCompare != 0)
                return categoryCompare;

            var orderCompare = b.Order.CompareTo(a.Order);
            if (orderCompare != 0)
                return orderCompare;

            return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        }

        private static bool TryGetRange(ConfigEntryBase entry, out float min, out float max)
        {
            min = 0f;
            max = 1f;
            if (entry == null)
                return false;

            if (RangeMetadataCache.TryGetValue(entry, out var cached))
            {
                min = cached.Min;
                max = cached.Max;
                return cached.HasRange;
            }

            var metadata = new RangeMetadata
            {
                HasRange = false,
                Min = 0f,
                Max = 1f
            };

            var acceptable = entry.Description != null
                ? entry.Description.AcceptableValues
                : null;
            if (acceptable != null)
            {
                try
                {
                    var type = acceptable.GetType();
                    var minProperty = type.GetProperty("MinValue", BindingFlags.Instance | BindingFlags.Public);
                    var maxProperty = type.GetProperty("MaxValue", BindingFlags.Instance | BindingFlags.Public);
                    if (minProperty != null && maxProperty != null)
                    {
                        metadata.Min = Convert.ToSingle(minProperty.GetValue(acceptable, null), CultureInfo.InvariantCulture);
                        metadata.Max = Convert.ToSingle(maxProperty.GetValue(acceptable, null), CultureInfo.InvariantCulture);
                        metadata.HasRange = metadata.Max > metadata.Min;
                    }
                }
                catch
                {
                    metadata.HasRange = false;
                }
            }

            RangeMetadataCache[entry] = metadata;
            min = metadata.Min;
            max = metadata.Max;
            return metadata.HasRange;
        }

        private static bool TryGetAcceptableList(ConfigEntryBase entry, out object[] values)
        {
            values = Array.Empty<object>();
            if (entry == null)
                return false;

            if (AcceptableListCache.TryGetValue(entry, out var cached))
            {
                values = cached;
                return cached != null && cached.Length > 0;
            }

            if (IsCustomFactionIconFileEntry(entry))
            {
                var options = CustomFactionIconManager.DiscoverFileOptions();
                values = new object[options.Length];
                for (var i = 0; i < options.Length; i++)
                    values[i] = options[i];
                AcceptableListCache[entry] = values;
                return values.Length > 0;
            }

            var acceptable = entry.Description != null
                ? entry.Description.AcceptableValues
                : null;
            if (acceptable == null)
            {
                AcceptableListCache[entry] = Array.Empty<object>();
                return false;
            }

            try
            {
                var property = acceptable.GetType().GetProperty("AcceptableValues", BindingFlags.Instance | BindingFlags.Public);
                if (property == null)
                {
                    AcceptableListCache[entry] = Array.Empty<object>();
                    return false;
                }

                var array = property.GetValue(acceptable, null) as Array;
                if (array == null || array.Length == 0)
                {
                    AcceptableListCache[entry] = Array.Empty<object>();
                    return false;
                }

                values = new object[array.Length];
                for (var i = 0; i < array.Length; i++)
                    values[i] = array.GetValue(i);

                AcceptableListCache[entry] = values;
                return true;
            }
            catch
            {
                AcceptableListCache[entry] = Array.Empty<object>();
                values = Array.Empty<object>();
                return false;
            }
        }

        private static int FindListIndex(object[] values, string current)
        {
            for (var i = 0; i < values.Length; i++)
            {
                var value = values[i] != null ? values[i].ToString() : string.Empty;
                if (string.Equals(value, current, StringComparison.Ordinal))
                    return i;
            }
            return -1;
        }

        private static void EnsureWindowRect()
        {
            var minWidth = Mathf.Min(820f, Mathf.Max(320f, Screen.width - 16f));
            var minHeight = Mathf.Min(540f, Mathf.Max(240f, Screen.height - 16f));
            var maxWidth = Mathf.Max(minWidth, Screen.width - 16f);
            var maxHeight = Mathf.Max(minHeight, Screen.height - 16f);

            if (!_windowRectInitialized)
            {
                var savedWidth = Plugin.UiMainWindowWidth != null ? Plugin.UiMainWindowWidth.Value : -1f;
                var savedHeight = Plugin.UiMainWindowHeight != null ? Plugin.UiMainWindowHeight.Value : -1f;
                var savedX = Plugin.UiMainWindowX != null ? Plugin.UiMainWindowX.Value : -1f;
                var savedY = Plugin.UiMainWindowY != null ? Plugin.UiMainWindowY.Value : -1f;

                if (savedWidth > 0f && savedHeight > 0f)
                {
                    _windowRect = new Rect(
                        savedX >= 0f ? savedX : 0f,
                        savedY >= 0f ? savedY : 0f,
                        savedWidth,
                        savedHeight);
                }
                else
                {
                    var width = Mathf.Clamp(Screen.width * 0.72f, Mathf.Min(1120f, maxWidth), maxWidth);
                    var height = Mathf.Clamp(Screen.height * 0.76f, Mathf.Min(720f, maxHeight), maxHeight);
                    _windowRect = new Rect(
                        Mathf.Max(0f, (Screen.width - width) * 0.5f),
                        Mathf.Max(0f, (Screen.height - height) * 0.5f),
                        width,
                        height);
                }

                if (Plugin.UiSidebarWidth != null && Plugin.UiSidebarWidth.Value > 0f)
                    _sidebarWidth = Plugin.UiSidebarWidth.Value;
                if (Plugin.UiValueColumnWidth != null && Plugin.UiValueColumnWidth.Value > 0f)
                    _controlColumnWidth = Plugin.UiValueColumnWidth.Value;

                _windowRectInitialized = true;
            }

            _windowRect.width = Mathf.Clamp(_windowRect.width, minWidth, maxWidth);
            _windowRect.height = Mathf.Clamp(_windowRect.height, minHeight, maxHeight);
            _windowRect.x = Mathf.Clamp(_windowRect.x, 0f, Mathf.Max(0f, Screen.width - _windowRect.width));
            _windowRect.y = Mathf.Clamp(_windowRect.y, 0f, Mathf.Max(0f, Screen.height - _windowRect.height));

            const float minimumContentWidth = 520f;
            var availableBodyWidth = Mathf.Max(0f, _windowRect.width - OuterPadding * 2f);
            var dock = GetNavigationPlacement();
            float contentWidth;
            if (dock == NavigationDock.Left || dock == NavigationDock.Right)
            {
                var maxSidebar = Mathf.Max(150f, availableBodyWidth - NavigationContentGap - minimumContentWidth);
                _sidebarWidth = Mathf.Clamp(_sidebarWidth, 150f, maxSidebar);
                contentWidth = Mathf.Max(320f, availableBodyWidth - _sidebarWidth - NavigationContentGap);
            }
            else
            {
                contentWidth = Mathf.Max(320f, availableBodyWidth);
            }

            var maxControlWidth = Mathf.Max(170f, contentWidth - 320f);
            _controlColumnWidth = Mathf.Clamp(_controlColumnWidth, 170f, maxControlWidth);
        }

        private static void EnsureHudEditorRect()
        {
            var minWidth = Mathf.Min(390f, Screen.width);
            var minHeight = Mathf.Min(300f, Screen.height);
            var maxWidth = Mathf.Max(minWidth, Mathf.Min(760f, Screen.width - 20f));
            var maxHeight = Mathf.Max(minHeight, Mathf.Min(760f, Screen.height - 20f));

            if (!_hudEditorRectInitialized)
            {
                var savedWidth = Plugin.UiHudPanelWidth != null ? Plugin.UiHudPanelWidth.Value : -1f;
                var savedHeight = Plugin.UiHudPanelHeight != null ? Plugin.UiHudPanelHeight.Value : -1f;
                var savedX = Plugin.UiHudPanelX != null ? Plugin.UiHudPanelX.Value : -1f;
                var savedY = Plugin.UiHudPanelY != null ? Plugin.UiHudPanelY.Value : -1f;

                if (savedWidth > 0f && savedHeight > 0f)
                {
                    _hudEditorRect = new Rect(
                        savedX >= 0f ? savedX : 10f,
                        savedY >= 0f ? savedY : 10f,
                        savedWidth,
                        savedHeight);
                }
                else
                {
                    var width = Mathf.Clamp(500f, minWidth, maxWidth);
                    var height = Mathf.Clamp(520f, minHeight, maxHeight);
                    _hudEditorRect = new Rect(
                        Mathf.Max(10f, Screen.width - width - 30f),
                        Mathf.Max(10f, (Screen.height - height) * 0.5f),
                        width,
                        height);
                }

                _hudEditorRectInitialized = true;
            }

            _hudEditorRect.width = Mathf.Clamp(_hudEditorRect.width, minWidth, maxWidth);
            _hudEditorRect.height = Mathf.Clamp(_hudEditorRect.height, minHeight, maxHeight);
            _hudEditorRect.x = Mathf.Clamp(_hudEditorRect.x, 0f, Mathf.Max(0f, Screen.width - _hudEditorRect.width));
            _hudEditorRect.y = Mathf.Clamp(_hudEditorRect.y, 0f, Mathf.Max(0f, Screen.height - _hudEditorRect.height));
        }

        private static void HandleMainWindowInteraction(Rect fullRect)
        {
            const float hit = 18f;
            var topLeft = new Rect(0f, 0f, hit, hit);
            var topRight = new Rect(fullRect.width - hit, 0f, hit, hit);
            var bottomLeft = new Rect(0f, fullRect.height - hit, hit, hit);
            var bottomRight = new Rect(fullRect.width - hit, fullRect.height - hit, hit, hit);
            var e = Event.current;
            if (e == null)
                return;

            var overTopLeft = topLeft.Contains(e.mousePosition);
            var overTopRight = topRight.Contains(e.mousePosition);
            var overBottomLeft = bottomLeft.Contains(e.mousePosition);
            var overBottomRight = bottomRight.Contains(e.mousePosition);
            var overCorner = overTopLeft || overTopRight || overBottomLeft || overBottomRight;

            var headerRect = new Rect(0f, 0f, fullRect.width, HeaderHeight);
            GetHeaderActionRects(fullRect.width, out var config, out var prefs, out var close);
            var overHeaderControl = close.Contains(e.mousePosition) || prefs.Contains(e.mousePosition) ||
                config.Contains(e.mousePosition) || (_searchBarRectValid && _searchBarRect.Contains(e.mousePosition));
            var interactionBlocked =
                _profilesOpen ||
                _interfacePreferencesOpen ||
                HasOpenColorPicker ||
                HasOpenSettingContextMenu ||
                HasOpenSelectionPopup;
            var canMove = headerRect.Contains(e.mousePosition) &&
                          !overHeaderControl &&
                          !overCorner &&
                          !interactionBlocked;

            if (e.type == EventType.Repaint && (overCorner || _windowResizing))
            {
                var c = GetInterfaceAccentColor(_windowResizing ? 0.82f : 0.50f);
                Rect r;
                if (_windowResizing)
                    r = _windowResizeFromTop
                        ? (_windowResizeFromLeft ? topLeft : topRight)
                        : (_windowResizeFromLeft ? bottomLeft : bottomRight);
                else if (overTopLeft) r = topLeft;
                else if (overTopRight) r = topRight;
                else if (overBottomLeft) r = bottomLeft;
                else r = bottomRight;

                var left = (_windowResizing && _windowResizeFromLeft) || overTopLeft || overBottomLeft;
                var top = (_windowResizing && _windowResizeFromTop) || overTopLeft || overTopRight;
                var vx = left ? r.x + 3f : r.xMax - 4f;
                var hy = top ? r.y + 3f : r.yMax - 4f;
                DrawSolidRect(new Rect(vx, r.y + 4f, 1f, 9f), c);
                DrawSolidRect(new Rect(r.x + 4f, hy, 9f, 1f), c);
            }

            var controlId = GUIUtility.GetControlID(0x1175, FocusType.Passive);
            switch (e.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (e.button != 0)
                        break;

                    if (overCorner && !interactionBlocked)
                    {
                        ClaimUiPointerControl(controlId);
                        _windowResizing = true;
                        _windowMoving = false;
                        _windowResizeFromTop = overTopLeft || overTopRight;
                        _windowResizeFromLeft = overTopLeft || overBottomLeft;
                        _windowResizeStartMouse = GUIUtility.GUIToScreenPoint(e.mousePosition);
                        _windowResizeStartRect = _windowRect;
                        e.Use();
                    }
                    else if (canMove)
                    {
                        ClaimUiPointerControl(controlId);
                        _windowMoving = true;
                        _windowResizing = false;
                        _windowMoveStartMouse = GUIUtility.GUIToScreenPoint(e.mousePosition);
                        _windowMoveStartRect = _windowRect;
                        e.Use();
                    }
                    break;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl != controlId)
                        break;

                    var screenMouse = GUIUtility.GUIToScreenPoint(e.mousePosition);
                    if (_windowResizing)
                    {
                        var delta = screenMouse - _windowResizeStartMouse;
                        var nextWidth = _windowResizeStartRect.width + (_windowResizeFromLeft ? -delta.x : delta.x);
                        var nextHeight = _windowResizeStartRect.height + (_windowResizeFromTop ? -delta.y : delta.y);
                        _pendingWindowSize = new Vector2(nextWidth, nextHeight);
                        _pendingWindowSizeValid = true;
                        _pendingWindowTopYValid = _windowResizeFromTop;
                        _pendingWindowLeftXValid = _windowResizeFromLeft;
                        _windowMoveDirty = true;
                    }
                    else if (_windowMoving)
                    {
                        var delta = screenMouse - _windowMoveStartMouse;
                        _pendingWindowPosition = new Vector2(
                            _windowMoveStartRect.x + delta.x,
                            _windowMoveStartRect.y + delta.y);
                        _pendingWindowPositionValid = true;
                        _windowMoveDirty = true;
                    }
                    e.Use();
                    break;

                case EventType.MouseUp:
                    if (GUIUtility.hotControl != controlId)
                        break;

                    ReleaseUiPointerControl();
                    _windowResizing = false;
                    _windowMoving = false;
                    _windowResizeFromTop = false;
                    _windowResizeFromLeft = false;
                    _windowMoveDirty = true;
                    e.Use();
                    break;
            }
        }

        private static void ApplyPendingWindowPosition()
        {
            if (!_pendingWindowPositionValid)
                return;

            _pendingWindowPositionValid = false;
            _windowRect.x = Mathf.Clamp(
                _pendingWindowPosition.x,
                0f,
                Mathf.Max(0f, Screen.width - _windowRect.width));
            _windowRect.y = Mathf.Clamp(
                _pendingWindowPosition.y,
                0f,
                Mathf.Max(0f, Screen.height - _windowRect.height));
        }

        private static void ApplyPendingWindowSize()
        {
            if (!_pendingWindowSizeValid)
                return;

            _pendingWindowSizeValid = false;
            var minWidth = Mathf.Min(820f, Mathf.Max(320f, Screen.width - 16f));
            var minHeight = Mathf.Min(540f, Mathf.Max(240f, Screen.height - 16f));
            var oldRight = _windowRect.xMax;
            var oldBottom = _windowRect.yMax;
            _windowRect.width = Mathf.Clamp(_pendingWindowSize.x, minWidth, Mathf.Max(minWidth, Screen.width - 16f));
            _windowRect.height = Mathf.Clamp(_pendingWindowSize.y, minHeight, Mathf.Max(minHeight, Screen.height - 16f));

            if (_pendingWindowLeftXValid)
            {
                _windowRect.x = Mathf.Clamp(oldRight - _windowRect.width, 0f, Mathf.Max(0f, Screen.width - _windowRect.width));
                _pendingWindowLeftXValid = false;
            }
            if (_pendingWindowTopYValid)
            {
                _windowRect.y = Mathf.Clamp(oldBottom - _windowRect.height, 0f, Mathf.Max(0f, Screen.height - _windowRect.height));
                _pendingWindowTopYValid = false;
            }
            EnsureWindowRect();
        }

        private static void HandleControlSplitter(Rect contentRect, float top, float height)
        {
            var x = contentRect.xMax - _controlColumnWidth - 116f;
            var splitter = new Rect(x - 6f, top + 48f, 12f, Mathf.Max(20f, height - 60f));
            HandleVerticalSplitter(splitter, false);
        }

        private static void HandleVerticalSplitter(Rect rect, bool sidebar)
        {
            var e = Event.current;
            if (e == null)
                return;

            var salt = sidebar ? 0x5171 : 0x5172;
            var controlId = GUIUtility.GetControlID(salt, FocusType.Passive);
            var interactionBlocked =
                _profilesOpen ||
                _interfacePreferencesOpen ||
                HasOpenColorPicker ||
                HasOpenSettingContextMenu ||
                HasOpenSelectionPopup;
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
                        if (sidebar)
                            _sidebarWidth += e.delta.x;
                        else
                            _controlColumnWidth -= e.delta.x;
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

        private static void SaveMainLayoutToConfig()
        {
            try
            {
                if (Plugin.UiMainWindowX != null) Plugin.UiMainWindowX.Value = _windowRect.x;
                if (Plugin.UiMainWindowY != null) Plugin.UiMainWindowY.Value = _windowRect.y;
                if (Plugin.UiMainWindowWidth != null) Plugin.UiMainWindowWidth.Value = _windowRect.width;
                if (Plugin.UiMainWindowHeight != null) Plugin.UiMainWindowHeight.Value = _windowRect.height;
                if (Plugin.UiSidebarWidth != null) Plugin.UiSidebarWidth.Value = _sidebarWidth;
                if (Plugin.UiValueColumnWidth != null) Plugin.UiValueColumnWidth.Value = _controlColumnWidth;
            }
            catch { }
        }

        private static void SaveHudPanelLayoutToConfig()
        {
            try
            {
                if (Plugin.UiHudPanelX != null) Plugin.UiHudPanelX.Value = _hudEditorRect.x;
                if (Plugin.UiHudPanelY != null) Plugin.UiHudPanelY.Value = _hudEditorRect.y;
                if (Plugin.UiHudPanelWidth != null) Plugin.UiHudPanelWidth.Value = _hudEditorRect.width;
                if (Plugin.UiHudPanelHeight != null) Plugin.UiHudPanelHeight.Value = _hudEditorRect.height;
            }
            catch { }
        }

        private static void CaptureAndUnlockCursor()
        {
            HudEditInputBlocker.RefreshCursorState();
        }

        private static void EnsureCursorAvailable()
        {
            HudEditInputBlocker.RefreshCursorState();
        }

        private static void RestoreCursor()
        {
            HudEditInputBlocker.RefreshCursorState();
        }
    }
}
