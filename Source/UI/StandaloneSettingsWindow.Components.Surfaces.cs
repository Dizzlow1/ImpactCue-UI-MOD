using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static void DrawMainWindowFrame(Rect rect)
        {

            DrawRoundedFillApprox(rect, SettingsUiTheme.Colors.WindowSurface, 15f);
        }

        private static void DrawRoundedPanelApprox(Rect rect, Color fill, Color border, float radius)
        {
            radius = Mathf.Clamp(radius, 1f, Mathf.Min(rect.width, rect.height) * 0.25f);
            DrawRoundedFillApprox(rect, border, radius);
            var inner = new Rect(rect.x + 1f, rect.y + 1f, Mathf.Max(0f, rect.width - 2f), Mathf.Max(0f, rect.height - 2f));
            DrawRoundedFillApprox(inner, fill, Mathf.Max(1f, radius - 1f));
        }

        private static void DrawRoundedFillApprox(Rect rect, Color color, float radius)
        {
            if (rect.width <= 0f || rect.height <= 0f)
                return;

            var maxRadius = Mathf.Max(1f, Mathf.Min(rect.width, rect.height) * 0.5f);
            var r = Mathf.Clamp(Mathf.RoundToInt(radius), 1, Mathf.RoundToInt(maxRadius));
            var style = GetRoundedFillStyle(r);
            var previous = GUI.color;
            try
            {
                GUI.color = color;
                GUI.Box(rect, GUIContent.none, style);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        private static GUIStyle GetRoundedFillStyle(int radius)
        {
            GUIStyle style;
            if (_roundedFillStyles.TryGetValue(radius, out style) && style != null)
                return style;

            var pad = Mathf.Max(2, radius + 2);
            var size = Mathf.Max(12, pad * 2 + 2);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            var rr = radius + 0.25f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = x < pad ? (pad - x - 0.5f) : (x >= size - pad ? (x - (size - pad) + 0.5f) : 0f);
                    var dy = y < pad ? (pad - y - 0.5f) : (y >= size - pad ? (y - (size - pad) + 0.5f) : 0f);
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var alpha = distance <= 0.001f ? 1f : Mathf.Clamp01(rr + 0.75f - distance);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            style = new GUIStyle(GUIStyle.none);
            style.normal.background = texture;
            style.border = new RectOffset(pad, pad, pad, pad);
            style.padding = new RectOffset(0, 0, 0, 0);
            style.margin = new RectOffset(0, 0, 0, 0);
            _roundedFillTextures[radius] = texture;
            _roundedFillStyles[radius] = style;
            return style;
        }

        private static Texture2D _folderTexture;
        private static GUIStyle _folderStyle;

        private const int TabFoot = 8;

        private static GUIStyle FolderTabStyle()
        {
            if (_folderStyle != null) return _folderStyle;
            const int width = 48, height = 32;
            const float radius = 9f;
            var pixels = new Color32[width * height];
            for (int x = 0; x < width; x++)
            {
                float edge = Mathf.Min(x + .5f, width - x - .5f);
                for (int y = 0; y < height; y++)
                {
                    float v = y + .5f;
                    float distance = edge - TabFoot;
                    if (v < radius && distance < radius)
                    {
                        float dx = radius - distance, dy = radius - v;
                        distance = radius - Mathf.Sqrt(dx * dx + dy * dy);
                    }
                    else if (v > height - TabFoot && distance < 0f)
                    {
                        float dy = v - (height - TabFoot);
                        distance = Mathf.Sqrt(edge * edge + dy * dy) - TabFoot;
                    }
                    float alpha = Mathf.Clamp01(distance + .5f);
                    pixels[(height - y - 1) * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * alpha));
                }
            }
            _folderTexture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _folderTexture.SetPixels32(pixels);
            _folderTexture.Apply(false, true);
            _folderStyle = new GUIStyle(GUIStyle.none)
            {
                border = new RectOffset(18, 18, 10, 9),
                normal = { background = _folderTexture }
            };
            return _folderStyle;
        }

        private static void DrawFolderTabSurface(Rect rect, bool selected, float hover)
        {
            if (!selected)
            {
                if (hover > .001f)
                    DrawRoundedFillApprox(new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f),
                        new Color(1f, 1f, 1f, .045f * hover), 7f);
                return;
            }

            var color = GUI.color;
            try
            {
                GUI.color = SettingsUiTheme.Colors.FolderSurface;
                GUI.Box(new Rect(rect.x - TabFoot, rect.y, rect.width + 2f * TabFoot, rect.height),
                    GUIContent.none, FolderTabStyle());
            }
            finally { GUI.color = color; }
        }

        private static void DrawFolderPanel(Rect rect, bool flushLeft, bool flushRight)
        {
            if (Event.current.type != EventType.Repaint) return;
            rect.yMin -= 1f;
            const float radius = 11f;
            var color = SettingsUiTheme.Colors.FolderSurface;
            DrawRoundedFillApprox(rect, color, radius);
            if (flushLeft) DrawSolidRect(new Rect(rect.x, rect.y, radius, radius), color);
            if (flushRight) DrawSolidRect(new Rect(rect.xMax - radius, rect.y, radius, radius), color);
        }

        private static void ReleaseRoundedFillResources()
        {
            if (_folderTexture != null) UnityEngine.Object.Destroy(_folderTexture);
            _folderTexture = null;
            _folderStyle = null;
            foreach (var pair in _roundedFillTextures)
            {
                try
                {
                    if (pair.Value != null)
                        UnityEngine.Object.Destroy(pair.Value);
                }
                catch { }
            }
            _roundedFillTextures.Clear();
            _roundedFillStyles.Clear();
        }

        private static void DrawContentPanel(Rect rect)
        {

            DrawRoundedFillApprox(rect, SettingsUiTheme.Colors.ContentSurface, SettingsUiTheme.Metrics.RadiusCard);
        }

        private static void DrawRowSeparator()
        {
            GUILayout.Space(4f);
        }

        private static void DrawSettingsSectionHeading(string label)
        {
            GUILayout.Label(label ?? string.Empty, _sectionCaptionStyle);
        }

        private static Texture2D MakeRoundedTex(Color color, int radius)
        {
            radius = Mathf.Max(1, radius);
            var pad = radius + 2;
            var size = Mathf.Max(16, pad * 2 + 2);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            var rr = radius + 0.25f;
            var rgb = (Color32)color;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = x < pad ? (pad - x - 0.5f) : (x >= size - pad ? (x - (size - pad) + 0.5f) : 0f);
                    var dy = y < pad ? (pad - y - 0.5f) : (y >= size - pad ? (y - (size - pad) + 0.5f) : 0f);
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var shapeAlpha = distance <= 0.001f ? 1f : Mathf.Clamp01(rr + 0.75f - distance);
                    pixels[y * size + x] = new Color32(rgb.r, rgb.g, rgb.b, (byte)Mathf.RoundToInt(rgb.a * shapeAlpha));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D MakeOutlinedRoundedTex(Color fill, Color outline, int radius)
        {
            radius = Mathf.Max(1, radius);
            var pad = radius + 2;
            var size = Mathf.Max(16, pad * 2 + 2);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = x < pad ? pad - x - 0.5f : (x >= size - pad ? x - (size - pad) + 0.5f : 0f);
                    var dy = y < pad ? pad - y - 0.5f : (y >= size - pad ? y - (size - pad) + 0.5f : 0f);
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var outer = Mathf.Clamp01(radius + 1f - distance);
                    var inner = Mathf.Clamp01(radius - distance);
                    inner *= Mathf.Clamp01(x - 0.5f) * Mathf.Clamp01(y - 0.5f);
                    inner *= Mathf.Clamp01(size - x - 1.5f) * Mathf.Clamp01(size - y - 1.5f);
                    var edgeMix = outer > 0.0001f ? Mathf.Clamp01((outer - inner) / outer) : 0f;
                    var rgb = (Color32)Color.Lerp(fill, outline, edgeMix);
                    pixels[y * size + x] = new Color32(rgb.r, rgb.g, rgb.b,
                        (byte)Mathf.RoundToInt(outer * Mathf.Lerp(fill.a, outline.a, edgeMix) * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D MakeTex(Color color)
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            texture.SetPixel(0, 0, color);
            texture.Apply(false, true);
            return texture;
        }

        private static void DrawSolidRect(Rect rect, Color color)
        {
            var currentEvent = Event.current;
            if (currentEvent != null && currentEvent.type != EventType.Repaint)
                return;

            var previous = GUI.color;
            try
            {
                GUI.color = color;
                GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill);
            }
            finally
            {
                GUI.color = previous;
            }
        }
    }
}
