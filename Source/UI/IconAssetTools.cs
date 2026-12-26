using System;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class IconAssetTools
    {
        internal static Texture2D BuildMonochromeMask(Texture source, Rect sourceRect)
        {
            if (source == null || source.width <= 0 || source.height <= 0 || sourceRect.width < 2f || sourceRect.height < 2f)
                return null;

            var aspect = sourceRect.width / sourceRect.height;
            const int maxDimension = 256;
            var width = aspect >= 1f ? maxDimension : Math.Max(32, Mathf.RoundToInt(maxDimension * aspect));
            var height = aspect >= 1f ? Math.Max(32, Mathf.RoundToInt(maxDimension / aspect)) : maxDimension;

            var temporary = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
            var previous = RenderTexture.active;
            Texture2D readable = null;

            try
            {
                var scale = new Vector2(sourceRect.width / source.width, sourceRect.height / source.height);
                var offset = new Vector2(sourceRect.x / source.width, sourceRect.y / source.height);
                Graphics.Blit(source, temporary, scale, offset);

                RenderTexture.active = temporary;
                readable = new Texture2D(width, height, TextureFormat.RGBA32, false, false)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                readable.ReadPixels(new Rect(0f, 0f, width, height), 0, 0, false);
                readable.Apply(false, false);
            }
            catch
            {
                if (readable != null)
                    UnityEngine.Object.Destroy(readable);
                return null;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(temporary);
            }

            if (readable == null)
                return null;

            var pixels = readable.GetPixels32();
            if (pixels == null || pixels.Length == 0)
            {
                UnityEngine.Object.Destroy(readable);
                return null;
            }

            var hasTransparency = false;
            var hasOpaque = false;
            var sampleStep = Math.Max(1, pixels.Length / 512);
            for (var i = 0; i < pixels.Length; i += sampleStep)
            {
                if (pixels[i].a < 245) hasTransparency = true;
                if (pixels[i].a > 32) hasOpaque = true;
            }

            if (!hasOpaque)
            {
                UnityEngine.Object.Destroy(readable);
                return null;
            }

            var corner = AverageCorners(pixels, width, height);
            var mask = new Color32[pixels.Length];
            var minX = width;
            var minY = height;
            var maxX = -1;
            var maxY = -1;

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var index = y * width + x;
                    var p = pixels[index];
                    float alpha;

                    if (hasTransparency)
                    {
                        alpha = p.a / 255f;
                    }
                    else
                    {
                        var dr = (p.r - corner.r) / 255f;
                        var dg = (p.g - corner.g) / 255f;
                        var db = (p.b - corner.b) / 255f;
                        var distance = Mathf.Sqrt(dr * dr + dg * dg + db * db) / 1.7320508f;
                        alpha = Mathf.Clamp01((distance - 0.035f) / 0.22f);
                    }

                    var a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha) * 255f);
                    mask[index] = new Color32(255, 255, 255, a);

                    if (a > 18)
                    {
                        if (x < minX) minX = x;
                        if (x > maxX) maxX = x;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            UnityEngine.Object.Destroy(readable);

            if (maxX < minX || maxY < minY)
                return null;

            const int gutter = 3;
            minX = Math.Max(0, minX - gutter);
            minY = Math.Max(0, minY - gutter);
            maxX = Math.Min(width - 1, maxX + gutter);
            maxY = Math.Min(height - 1, maxY + gutter);

            var trimmedWidth = maxX - minX + 1;
            var trimmedHeight = maxY - minY + 1;
            var trimmed = new Color32[trimmedWidth * trimmedHeight];

            for (var y = 0; y < trimmedHeight; y++)
            {
                var sourceY = minY + y;
                Array.Copy(mask, sourceY * width + minX, trimmed, y * trimmedWidth, trimmedWidth);
            }

            var result = new Texture2D(trimmedWidth, trimmedHeight, TextureFormat.RGBA32, false, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            result.SetPixels32(trimmed);
            result.Apply(false, false);
            return result;
        }

        private static Color32 AverageCorners(Color32[] pixels, int width, int height)
        {
            var a = pixels[0];
            var b = pixels[width - 1];
            var c = pixels[(height - 1) * width];
            var d = pixels[(height - 1) * width + width - 1];
            return new Color32(
                (byte)((a.r + b.r + c.r + d.r) / 4),
                (byte)((a.g + b.g + c.g + d.g) / 4),
                (byte)((a.b + b.b + c.b + d.b) / 4),
                255);
        }

    }
}
