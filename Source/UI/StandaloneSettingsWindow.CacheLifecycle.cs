using System;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static bool _transientCacheReleasePending;

        private static void ScheduleTransientCacheRelease()
        {
            _transientCacheReleasePending = true;
        }

        private static void ReleasePendingTransientCaches()
        {
            if (!_transientCacheReleasePending)
                return;
            _transientCacheReleasePending = false;
            InvalidateLocalizedSearchCaches();

            Settings.Clear();
            MajorCategories.Clear();
            Categories.Clear();
            SubcategoryViews.Clear();
            RangeMetadataCache.Clear();
            AcceptableListCache.Clear();
            EnumValuesCache.Clear();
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
            _searchSuggestionsDirty = true;
            _searchResultsDirty = true;
            _searchSuggestionsQuery = string.Empty;
            _searchResultsQuery = string.Empty;

            FavoriteSettingsBuffer.Clear();
            _favoriteSettingsBufferLayoutVersion = -1;
            _favoriteSettingsBufferSnapshot = string.Empty;
            ResponsiveSettingsBuffer.Clear();
            _responsiveSettingsLayoutVersion = -1;
            _responsiveSettingsCategory = string.Empty;
            HudEditorVisibleSettings.Clear();
            _hudEditorVisibleSettingsLayoutVersion = -1;
            _hudEditorVisibleSettingsSearch = string.Empty;
            SubcategoryTabWidthCache.Clear();
            ResetCompactSettingCardHeightCache();
            ResetF10LayoutOptionCaches();
            if (_open || _hudEditorOpen)
                _layoutDirty = true;
        }

        private static void InvalidateLocalizedSearchCaches()
        {
            SearchHighlightCache.Clear();
            SearchHighlightBuilder.Length = 0;
            if (SearchHighlightBuilder.Capacity > 2048)
                SearchHighlightBuilder.Capacity = 256;
            _normalizedSearchInput = null;
            _normalizedSearchQuery = string.Empty;
        }
    }
}
