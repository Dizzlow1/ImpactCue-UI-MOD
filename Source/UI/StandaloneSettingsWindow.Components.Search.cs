using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static int _firstSearchSuggestion;
        private static ConfigEntryBase _directSearchEntry;

        private static void DrawSearchBar(Rect rect)
        {
            EnsureControlImageTextures();
            _searchBarRect = rect;
            _searchBarRectValid = true;

            var hasSearch = !string.IsNullOrEmpty(_search);
            var focused = GUI.GetNameOfFocusedControl() == "ImpactCueSearch";
            DrawRoundedPanelApprox(
                rect,
                SettingsUiTheme.Colors.SearchSurface,
                focused ? GetInterfaceAccentColor(0.64f) : SettingsUiTheme.Colors.BorderSubtle,
                SettingsUiTheme.Metrics.RadiusControl);

            var oldPadding = _searchFieldStyle.padding;
            var oldOffset = _searchFieldStyle.contentOffset;
            var newSearch = _search ?? string.Empty;
            try
            {
                _searchFieldStyle.padding = hasSearch ? SearchPaddingWithClear : SearchPaddingWithoutClear;
                _searchFieldStyle.contentOffset = Vector2.zero;
                GUI.SetNextControlName("ImpactCueSearch");
                newSearch = GUI.TextField(
                    new Rect(rect.x + 1f, rect.y + 1f, rect.width - 2f, rect.height - 2f),
                    _search ?? string.Empty,
                    _searchFieldStyle);
            }
            finally
            {
                _searchFieldStyle.padding = oldPadding;
                _searchFieldStyle.contentOffset = oldOffset;
            }

            if (!string.Equals(newSearch, _search, StringComparison.Ordinal))
            {
                _search = newSearch;
                _directSearchEntry = null;
                _keyboardSelectedEntry = _pendingSearchFocusEntry = null;
                _searchSuggestionsDirty = true;
                _searchResultsDirty = true;
                _searchSuggestionSelectedIndex = 0;
                _settingsScroll = Vector2.zero;
                hasSearch = !string.IsNullOrEmpty(_search);
            }

            if (_focusSearchRequested)
            {
                _focusSearchRequested = false;
                GUI.FocusControl("ImpactCueSearch");
            }

            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                var iconColor = focused
                    ? GetInterfaceAccentColor(0.96f)
                    : new Color(0.62f, 0.66f, 0.72f, 0.82f);
                MenuGlyph(MenuIcon.Search, new Rect(rect.x + 11f, rect.center.y - 8f, 16f, 16f),
                    iconColor);
            }

            if (!hasSearch && !focused && rect.width >= 160f)
            {
                DrawFittedMenuLabel(new Rect(rect.x + 34f, rect.y, rect.width - 44f, rect.height),
                    LocalizationManager.GetUiText("search.placeholder", "Search settings     Ctrl + F"), _smallStyle);
            }
            if (hasSearch)
            {
                var clearRect = new Rect(rect.xMax - 28f, rect.y + 3f, 24f, rect.height - 6f);
                var clear = GUI.Button(clearRect, GUIContent.none, _settingMenuButtonStyle);
                DrawCloseGlyph(clearRect);
                if (clear)
                {
                    ClearSearch(true);
                }
            }
        }

        private static void ClearSearch(bool keepFocus)
        {
            _search = string.Empty;
            _directSearchEntry = null;
            _keyboardSelectedEntry = _pendingSearchFocusEntry = null;
            _searchSuggestionsDirty = _searchResultsDirty = true;
            _searchSuggestionSelectedIndex = _firstSearchSuggestion = 0;
            _settingsScroll = Vector2.zero;
            GUI.FocusControl(keepFocus ? "ImpactCueSearch" : null);
        }

        private static bool SearchSuggestionsVisible()
        {
            return _searchBarRectValid &&
                   GUI.enabled &&
                   !_interfacePreferencesOpen &&
                   !HasOpenColorPicker &&
                   !HasOpenSettingContextMenu &&
                   !HasOpenSelectionPopup &&
                   !string.IsNullOrWhiteSpace(_search) &&
                   string.Equals(GUI.GetNameOfFocusedControl(), "ImpactCueSearch", StringComparison.Ordinal);
        }

        private static void BuildSearchSuggestions()
        {
            var query = GetNormalizedSearchQuery();
            if (!_searchSuggestionsDirty &&
                string.Equals(query, _searchSuggestionsQuery, StringComparison.Ordinal))
                return;

            _searchSuggestionsDirty = false;
            _searchSuggestionsQuery = query;
            SearchSuggestions.Clear();
            _firstSearchSuggestion = 0;
            SearchSuggestionKeys.Clear();
            _searchSuggestionSelectedIndex = 0;
            if (query.Length == 0)
                return;

            for (int i = 0; i < TacticalPresetLayout.PresetNames.Length; i++)
            {
                var name = TacticalPresetLayout.PresetNames[i];
                if (!StartsWithSearchIgnoreCase(name, query) && !StartsWithSearchIgnoreCase("Tactical HUD " + name, query))
                    continue;
                SearchSuggestions.Add(new SearchSuggestion
                {
                    Label = name,
                    Detail = "Tactical HUD",
                    MajorCategoryId = SettingsMajorCategoryId.TacticalHud,
                    CategoryId = "hud_general",
                    HudPreset = i
                });
            }

            for (var pass = 0; pass < 3 && SearchSuggestions.Count < 8; pass++)
            {
                for (var i = 0; i < Settings.Count && SearchSuggestions.Count < 8; i++)
                {
                    var view = Settings[i];
                    var name = view.Name ?? string.Empty;
                    var key = view.Entry != null ? view.Entry.Definition.Key : string.Empty;
                    var description = view.Description ?? string.Empty;
                    bool include;
                    if (pass == 0)
                    {
                        include = StartsWithSearchIgnoreCase(name, query);
                    }
                    else if (pass == 1)
                    {
                        include = ContainsIgnoreCase(name, query) &&
                                  !StartsWithSearchIgnoreCase(name, query);
                    }
                    else
                    {
                        include = !ContainsIgnoreCase(name, query) &&
                                  (ContainsIgnoreCase(key, query) ||
                                   ContainsIgnoreCase(description, query) || ContainsIgnoreCase(MenuSections.Aliases(view.SubcategoryId), query));
                    }
                    if (!include)
                        continue;

                    AddSearchSuggestion(
                        "setting:" + (view.Entry != null ? view.Entry.Definition.Section + ":" + view.Entry.Definition.Key : view.Name),
                        name,
                        BuildSearchBreadcrumb(view),
                        view.MajorCategoryId,
                        view.SubcategoryId,
                        view.Entry);
                }
            }

            for (var i = 0; i < Settings.Count && SearchSuggestions.Count < 8; i++)
            {
                var view = Settings[i];
                var label = view.SubcategoryLabel;
                if (!ContainsIgnoreCase(label, query) && !ContainsIgnoreCase(view.Category, query))
                    continue;
                AddSearchSuggestion(
                    "category:" + view.MajorCategoryId + ":" + view.SubcategoryId,
                    label,
                    (view.MajorCategory ?? string.Empty) + "  ›  " + LocalizationManager.GetUiText("settings.subcategory", "CATEGORY"),
                    view.MajorCategoryId,
                    view.SubcategoryId,
                    null);
            }

            for (var i = 0; i < MajorCategories.Count && SearchSuggestions.Count < 8; i++)
            {
                var major = MajorCategories[i];
                var majorLabel = SettingsMetadataCatalog.GetMajorCategoryLabel(major);
                if (!ContainsIgnoreCase(majorLabel, query))
                    continue;
                AddSearchSuggestion(
                    "major:" + major,
                    majorLabel,
                    LocalizationManager.GetUiText("settings.subcategory", "CATEGORY"),
                    major,
                    string.Empty,
                    null);
            }

            if (SearchSuggestions.Count > 0)
                _searchSuggestionSelectedIndex = Mathf.Clamp(_searchSuggestionSelectedIndex, 0, SearchSuggestions.Count - 1);
        }

        private static string BuildSearchBreadcrumb(SettingView view)
        {
            if (view == null)
                return string.Empty;

            var major = view.MajorCategory ?? string.Empty;
            var subcategory = view.SubcategoryLabel ?? string.Empty;
            if (string.IsNullOrEmpty(major))
                return subcategory;
            if (string.IsNullOrEmpty(subcategory))
                return major;
            return major + "  ›  " + subcategory;
        }

        private static void BuildSearchResults()
        {
            var query = GetNormalizedSearchQuery();
            if (!_searchResultsDirty &&
                string.Equals(query, _searchResultsQuery, StringComparison.Ordinal))
                return;

            _searchResultsDirty = false;
            _searchResultsQuery = query;
            SearchResultSettings.Clear();
            if (query.Length == 0)
                return;

            for (var i = 0; i < Settings.Count; i++)
            {
                var view = Settings[i];
                if (_directSearchEntry != null && ReferenceEquals(view.Entry, _directSearchEntry))
                {
                    SearchResultSettings.Clear();
                    SearchResultSettings.Add(view);
                    return;
                }
                if (MatchesSearch(view, query))
                    SearchResultSettings.Add(view);
            }
        }

        private static Rect GetSearchSuggestionsRect(out int visible)
        {
            var available = _windowRect.height - _searchBarRect.yMax - FooterHeight - 18f;
            visible = ClassicMenuValues.SearchRows(available, SearchSuggestions.Count);
            _firstSearchSuggestion = ClassicMenuValues.FirstRow(_firstSearchSuggestion,
                _searchSuggestionSelectedIndex, visible, SearchSuggestions.Count);
            var height = visible * 52f + 8f;
            var w = Mathf.Min(_windowRect.width - 32, Mathf.Max(_searchBarRect.width, 430 * GetInterfaceFontScale()));
            var x = Mathf.Clamp(_searchBarRect.xMax - w, 16, _windowRect.width - w - 16);
            return new Rect(x, _searchBarRect.yMax + 6f, w, height);
        }

        private static void HandleSearchSuggestionInput()
        {
            if (!GUI.enabled || !SearchSuggestionsVisible())
                return;

            BuildSearchSuggestions();
            if (SearchSuggestions.Count == 0)
                return;

            var currentEvent = Event.current;
            if (currentEvent == null)
                return;

            if (currentEvent.type == EventType.KeyDown)
            {
                if (currentEvent.keyCode == KeyCode.UpArrow)
                {
                    _searchSuggestionSelectedIndex = (_searchSuggestionSelectedIndex - 1 + SearchSuggestions.Count) % SearchSuggestions.Count;
                    currentEvent.Use();
                }
                else if (currentEvent.keyCode == KeyCode.DownArrow)
                {
                    _searchSuggestionSelectedIndex = (_searchSuggestionSelectedIndex + 1) % SearchSuggestions.Count;
                    currentEvent.Use();
                }
                else if (currentEvent.keyCode == KeyCode.Return || currentEvent.keyCode == KeyCode.KeypadEnter)
                {
                    var selected = Mathf.Clamp(_searchSuggestionSelectedIndex, 0, SearchSuggestions.Count - 1);
                    SelectSearchSuggestion(SearchSuggestions[selected]);
                    currentEvent.Use();
                }
                else if (currentEvent.keyCode == KeyCode.Escape)
                {
                    ClearSearch(false);
                    currentEvent.Use();
                }
                return;
            }

            if (currentEvent.type != EventType.MouseDown && currentEvent.type != EventType.ScrollWheel)
                return;
            var popupRect = GetSearchSuggestionsRect(out var visible);
            if (visible == 0 || !popupRect.Contains(currentEvent.mousePosition)) return;
            if (currentEvent.type == EventType.ScrollWheel)
            {
                if (visible < SearchSuggestions.Count)
                {
                    var next = Mathf.Clamp(_firstSearchSuggestion + Math.Sign(currentEvent.delta.y), 0, SearchSuggestions.Count - visible);
                    _searchSuggestionSelectedIndex += next - _firstSearchSuggestion;
                    _firstSearchSuggestion = next;
                }
            }
            else if (currentEvent.button == 0)
            {
                var row = Mathf.FloorToInt((currentEvent.mousePosition.y - popupRect.y - 4f) / 52f);
                if (row >= 0 && row < visible) SelectSearchSuggestion(SearchSuggestions[_firstSearchSuggestion + row]);
            }
            currentEvent.Use();
        }

        private static void DrawSearchSuggestionsOverlay()
        {
            if (!SearchSuggestionsVisible())
                return;

            BuildSearchSuggestions();
            if (SearchSuggestions.Count == 0)
                return;

            var popupRect = GetSearchSuggestionsRect(out var visible);
            if (visible < 1) return;
            DrawRoundedPanelApprox(
                popupRect,
                SettingsUiTheme.Colors.PopupSurface,
                new Color(1f, 1f, 1f, 0.075f),
                8f);

            const float rowHeight = 52f;
            var currentEvent = Event.current;
            var oldTitleColor = _searchSuggestionTitleStyle.normal.textColor;
            var oldDetailColor = _searchSuggestionDetailStyle.normal.textColor;
            try
            {
                for (var row = 0; row < visible; row++)
                {
                    int i = _firstSearchSuggestion + row;
                    var suggestion = SearchSuggestions[i];
                    var rowRect = new Rect(popupRect.x + 4f, popupRect.y + 4f + row * rowHeight, popupRect.width - 8f, rowHeight);
                    var hovered = GUI.enabled && currentEvent != null && rowRect.Contains(currentEvent.mousePosition);
                    var selected = i == _searchSuggestionSelectedIndex;
                    if (selected)
                    {
                        DrawRoundedFillApprox(rowRect, GetInterfaceAccentColor(0.12f), 5f);
                        MenuGlyph(MenuIcon.ChevronRight, new Rect(rowRect.xMax - 26f, rowRect.center.y - 8, 16, 16), GetInterfaceAccentColor());
                    }
                    else if (hovered)
                    {
                        DrawRoundedFillApprox(rowRect, new Color(1f, 1f, 1f, 0.07f), 5f);
                    }

                    _searchSuggestionTitleStyle.normal.textColor = selected || hovered
                        ? Color.white
                        : new Color(0.92f, 0.94f, 0.97f, 0.98f);
                    _searchSuggestionDetailStyle.normal.textColor = selected || hovered
                        ? new Color(0.78f, 0.81f, 0.86f, 0.94f)
                        : new Color(0.62f, 0.66f, 0.73f, 0.88f);
                    DrawFittedMenuLabel(new Rect(rowRect.x + 12f, rowRect.y + 3f, rowRect.width - 44f, 24f), suggestion.Label, _searchSuggestionTitleStyle);
                    DrawFittedMenuLabel(new Rect(rowRect.x + 12f, rowRect.y + 26f, rowRect.width - 44f, 22f), suggestion.Detail, _searchSuggestionDetailStyle);
                }
            }
            finally
            {
                _searchSuggestionTitleStyle.normal.textColor = oldTitleColor;
                _searchSuggestionDetailStyle.normal.textColor = oldDetailColor;
            }
        }

        private static void SelectSearchSuggestion(SearchSuggestion suggestion)
        {
            if (suggestion == null)
                return;

            _directSearchEntry = suggestion.MajorCategoryId == SettingsMajorCategoryId.TacticalHud &&
                (suggestion.CategoryId == "hud_general" || IsCompactHudInspectorSubcategory(suggestion.CategoryId))
                ? suggestion.Entry : null;
            _search = _directSearchEntry == null ? string.Empty : suggestion.Label;
            _searchSuggestionsDirty = true;
            _searchResultsDirty = true;
            _searchSuggestionSelectedIndex = 0;
            if (suggestion.MajorCategoryId != SettingsMajorCategoryId.None)
            {
                _selectedMajorCategory = suggestion.MajorCategoryId;
                RefreshSubcategories();
            }
            var category = suggestion.MajorCategoryId == SettingsMajorCategoryId.TacticalHud
                ? NormalizeTacticalHudSubcategory(suggestion.CategoryId) : suggestion.CategoryId;
            if (!string.IsNullOrEmpty(category) && Categories.Contains(category))
            {
                _selectedCategory = category;
                _subCategoryCenterPending = true;
            }

            _settingsScroll = Vector2.zero;
            _subCategoryScroll = Vector2.zero;
            _subCategoryScrollTargetX = 0f;
            if (suggestion.HudPreset >= 0) OpenHudGallery(suggestion.HudPreset);
            _pendingSearchFocusEntry = suggestion.Entry;
            _keyboardSelectedEntry = suggestion.Entry;
            _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
            _settingsVisualPreviewUntil = 0f;
            GUI.FocusControl(null);
            ClearResetConfirmation();
        }

        private static bool MatchesSearch(SettingView view, string query)
        {
            if (view == null || string.IsNullOrWhiteSpace(query))
                return true;

            return ContainsIgnoreCase(MenuSections.Aliases(view.SubcategoryId), query) ||
                   ContainsIgnoreCase(view.Name, query) ||
                   ContainsIgnoreCase(view.Description, query) ||
                   ContainsIgnoreCase(view.MajorCategory, query) ||
                   ContainsIgnoreCase(view.SubcategoryLabel, query) ||
                   ContainsIgnoreCase(view.Category, query) ||
                   ContainsIgnoreCase(view.Entry != null ? view.Entry.Definition.Section : string.Empty, query) ||
                   ContainsIgnoreCase(view.Entry != null ? view.Entry.Definition.Key : string.Empty, query);
        }

        private static string _searchComparisonLanguageCode = string.Empty;
        private static CompareInfo _searchCompareInfo;
        private static bool _searchComparisonCultureResolved;

        private static bool StartsWithSearchIgnoreCase(string value, string query)
        {
            if (string.IsNullOrEmpty(value) || string.IsNullOrEmpty(query))
                return false;

            var compareInfo = GetSearchCompareInfo();
            if (compareInfo != null)
            {
                try
                {
                    if (compareInfo.IsPrefix(value, query, CompareOptions.IgnoreCase))
                        return true;
                }
                catch { }
            }

            return value.StartsWith(query, StringComparison.OrdinalIgnoreCase);
        }

        private static bool ContainsIgnoreCase(string value, string query)
        {
            return IndexOfSearchIgnoreCase(value, query, 0) >= 0;
        }

        private static int IndexOfSearchIgnoreCase(string value, string query, int startIndex)
        {
            if (string.IsNullOrEmpty(value) || string.IsNullOrEmpty(query))
                return -1;
            if (startIndex < 0 || startIndex > value.Length)
                return -1;

            var compareInfo = GetSearchCompareInfo();
            if (compareInfo != null)
            {
                try
                {
                    var match = compareInfo.IndexOf(value, query, startIndex, CompareOptions.IgnoreCase);
                    if (match >= 0)
                        return match;
                }
                catch { }
            }

            return value.IndexOf(query, startIndex, StringComparison.OrdinalIgnoreCase);
        }

        private static CompareInfo GetSearchCompareInfo()
        {
            var languageCode = LocalizationManager.ActiveLanguageCode ?? string.Empty;
            if (string.Equals(_searchComparisonLanguageCode, languageCode, StringComparison.Ordinal) &&
                _searchComparisonCultureResolved)
            {
                return _searchCompareInfo;
            }

            _searchComparisonLanguageCode = languageCode;
            _searchCompareInfo = null;
            _searchComparisonCultureResolved = true;
            if (string.IsNullOrWhiteSpace(languageCode))
                return null;

            try
            {
                _searchCompareInfo = CultureInfo.GetCultureInfo(languageCode).CompareInfo;
            }
            catch (CultureNotFoundException)
            {
            }
            catch
            {
            }

            return _searchCompareInfo;
        }
    }
}
