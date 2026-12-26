using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static readonly HashSet<string> FavoriteSettingIds =
            new HashSet<string>(StringComparer.Ordinal);
        private static readonly List<string> FavoriteSettingIdSaveBuffer =
            new List<string>(64);
        private static readonly List<SettingView> FavoriteSettingsBuffer =
            new List<SettingView>(96);
        private static readonly Dictionary<ConfigEntryBase, string> FavoriteSettingIdCache =
            new Dictionary<ConfigEntryBase, string>();
        private static Texture2D _favoriteStarTexture;
        private static bool _favoriteSettingsLoaded;
        private static string _favoriteSettingsSnapshot = string.Empty;
        private static int _favoriteSettingsBufferLayoutVersion = -1;
        private static string _favoriteSettingsBufferSnapshot = string.Empty;

        private static string GetFavoriteSettingId(ConfigEntryBase entry)
        {
            if (entry == null)
                return string.Empty;

            if (FavoriteSettingIdCache.TryGetValue(entry, out var cached))
                return cached;

            var section = Uri.EscapeDataString(entry.Definition.Section ?? string.Empty);
            var key = Uri.EscapeDataString(entry.Definition.Key ?? string.Empty);
            var id = section + "|" + key;
            FavoriteSettingIdCache[entry] = id;
            return id;
        }

        private static void EnsureFavoriteSettingsLoaded()
        {
            var serialized = Plugin.UiFavoriteSettings != null
                ? Plugin.UiFavoriteSettings.Value ?? string.Empty
                : string.Empty;

            if (_favoriteSettingsLoaded &&
                string.Equals(_favoriteSettingsSnapshot, serialized, StringComparison.Ordinal))
                return;

            FavoriteSettingIds.Clear();
            if (!string.IsNullOrWhiteSpace(serialized))
            {
                var items = serialized.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                for (var i = 0; i < items.Length; i++)
                {
                    var id = items[i].Trim();
                    if (id.Length > 0)
                        FavoriteSettingIds.Add(id);
                }
            }

            _favoriteSettingsSnapshot = serialized;
            _favoriteSettingsLoaded = true;
        }

        private static bool IsFavoriteSetting(ConfigEntryBase entry)
        {
            EnsureFavoriteSettingsLoaded();
            var id = GetFavoriteSettingId(entry);
            return id.Length > 0 && FavoriteSettingIds.Contains(id);
        }

        private static void ToggleFavoriteSetting(ConfigEntryBase entry)
        {
            if (entry == null)
                return;

            EnsureFavoriteSettingsLoaded();
            var id = GetFavoriteSettingId(entry);
            if (id.Length == 0)
                return;

            if (!FavoriteSettingIds.Add(id))
                FavoriteSettingIds.Remove(id);

            FavoriteSettingIdSaveBuffer.Clear();
            FavoriteSettingIdSaveBuffer.AddRange(FavoriteSettingIds);
            FavoriteSettingIdSaveBuffer.Sort(StringComparer.Ordinal);
            var serialized = string.Join(";", FavoriteSettingIdSaveBuffer.ToArray());
            _favoriteSettingsSnapshot = serialized;

            if (Plugin.UiFavoriteSettings != null)
                Plugin.UiFavoriteSettings.Value = serialized;

            try { Plugin.SaveConfig(); } catch { }

            if (_selectedMajorCategory == SettingsMajorCategoryId.Favorites)
                _settingsScroll = Vector2.zero;
        }

        private static void BuildFavoriteSettingsBuffer()
        {
            EnsureFavoriteSettingsLoaded();
            if (_favoriteSettingsBufferLayoutVersion == _settingsLayoutVersion &&
                string.Equals(_favoriteSettingsBufferSnapshot, _favoriteSettingsSnapshot, StringComparison.Ordinal))
                return;

            FavoriteSettingsBuffer.Clear();
            for (var i = 0; i < Settings.Count; i++)
            {
                var view = Settings[i];
                if (view == null || view.Entry == null)
                    continue;

                var id = GetFavoriteSettingId(view.Entry);
                if (FavoriteSettingIds.Contains(id))
                    FavoriteSettingsBuffer.Add(view);
            }

            _favoriteSettingsBufferLayoutVersion = _settingsLayoutVersion;
            _favoriteSettingsBufferSnapshot = _favoriteSettingsSnapshot;
        }

        private static void DrawFavoriteStarGlyph(Rect rect, Color color)
        {
            EnsureFavoriteStarTexture();
            if (_favoriteStarTexture == null)
                return;

            var size = Mathf.Min(18f, Mathf.Min(rect.width, rect.height));
            var drawRect = new Rect(
                rect.center.x - size * 0.5f,
                rect.center.y - size * 0.5f,
                size,
                size);
            var oldColor = GUI.color;
            try
            {
                GUI.color = color;
                GUI.DrawTexture(drawRect, _favoriteStarTexture, ScaleMode.ScaleToFit, true);
            }
            finally
            {
                GUI.color = oldColor;
            }
        }

        private static void EnsureFavoriteStarTexture()
        {
            if (_favoriteStarTexture != null)
                return;

            const int size = 64;
            var pixels = new Color32[size * size];
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var outerRadius = size * 0.44f;
            var innerRadius = outerRadius * 0.46f;
            var points = new Vector2[10];
            for (var i = 0; i < points.Length; i++)
            {
                var angle = -Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                var radius = (i & 1) == 0 ? outerRadius : innerRadius;
                points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var inside = IsPointInsideFavoriteStar(new Vector2(x + 0.5f, y + 0.5f), points);
                    pixels[y * size + x] = inside
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(255, 255, 255, 0);
                }
            }

            _favoriteStarTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "ImpactCue Favorite Star",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            _favoriteStarTexture.SetPixels32(pixels);
            _favoriteStarTexture.Apply(false, true);
        }

        private static bool IsPointInsideFavoriteStar(Vector2 point, Vector2[] polygon)
        {
            var inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = polygon[i];
                var b = polygon[j];
                var intersects = ((a.y > point.y) != (b.y > point.y)) &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x;
                if (intersects)
                    inside = !inside;
            }
            return inside;
        }

        private static void ReleaseFavoriteResources()
        {
            if (_favoriteStarTexture == null)
                return;

            try { UnityEngine.Object.Destroy(_favoriteStarTexture); } catch { }
            _favoriteStarTexture = null;
        }
    }
}
