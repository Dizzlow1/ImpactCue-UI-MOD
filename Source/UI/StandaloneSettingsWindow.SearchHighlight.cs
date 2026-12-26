using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private const int MaxSearchHighlightCacheEntries = 256;
        private static string _normalizedSearchInput;
        private static string _normalizedSearchQuery = string.Empty;

        private static string GetNormalizedSearchQuery()
        {
            var raw = _search ?? string.Empty;
            if (!string.Equals(raw, _normalizedSearchInput, StringComparison.Ordinal))
            {
                _normalizedSearchInput = raw;
                _normalizedSearchQuery = raw.Trim();
            }
            return _normalizedSearchQuery;
        }

        private static readonly StringBuilder SearchHighlightBuilder = new StringBuilder(256);
        private static readonly Dictionary<string, SearchHighlightCacheEntry> SearchHighlightCache =
            new Dictionary<string, SearchHighlightCacheEntry>(StringComparer.Ordinal);

        private struct SearchHighlightCacheEntry
        {
            internal string Query;
            internal Color32 Accent;
            internal string Result;
        }

        private static void DrawSearchAwareLabel(string text, GUIStyle style, params GUILayoutOption[] options)
        {
            if (style == null)
                return;

            var query = GetNormalizedSearchQuery();
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(query) ||
                IndexOfSearchIgnoreCase(text, query, 0) < 0 ||
                text.IndexOf('<') >= 0 || text.IndexOf('>') >= 0)
            {
                GUILayout.Label(text ?? string.Empty, style, options);
                return;
            }

            var previousRichText = style.richText;
            try
            {
                style.richText = true;
                GUILayout.Label(BuildHighlightedSearchText(text, query), style, options);
            }
            finally
            {
                style.richText = previousRichText;
            }
        }

        private static string BuildHighlightedSearchText(string text, string query)
        {
            if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(query))
                return text ?? string.Empty;

            var accentColor = GetInterfaceAccentColor();
            var accent = (Color32)accentColor;
            if (SearchHighlightCache.TryGetValue(text, out var cached) &&
                string.Equals(cached.Query, query, StringComparison.OrdinalIgnoreCase) &&
                cached.Accent.Equals(accent))
            {
                return cached.Result;
            }

            var accentHex = ColorUtility.ToHtmlStringRGB(accentColor);
            SearchHighlightBuilder.Length = 0;

            var index = 0;
            while (index < text.Length)
            {
                var match = IndexOfSearchIgnoreCase(text, query, index);
                if (match < 0)
                {
                    SearchHighlightBuilder.Append(text, index, text.Length - index);
                    break;
                }

                if (match > index)
                    SearchHighlightBuilder.Append(text, index, match - index);

                SearchHighlightBuilder.Append("<color=#");
                SearchHighlightBuilder.Append(accentHex);
                SearchHighlightBuilder.Append("><b>");
                SearchHighlightBuilder.Append(text, match, query.Length);
                SearchHighlightBuilder.Append("</b></color>");
                index = match + query.Length;
            }

            var result = SearchHighlightBuilder.ToString();
            if (SearchHighlightCache.Count >= MaxSearchHighlightCacheEntries &&
                !SearchHighlightCache.ContainsKey(text))
            {
                SearchHighlightCache.Clear();
            }

            SearchHighlightCache[text] = new SearchHighlightCacheEntry
            {
                Query = query,
                Accent = accent,
                Result = result
            };
            return result;
        }
    }
}
