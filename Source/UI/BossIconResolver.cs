using UnityEngine;

namespace Dizzlow.ImpactCue
{

    internal static class BossIconResolver
    {
        private static Texture2D _star;

        internal static void Initialize()
        {
            if (_star == null)
                _star = BuildStarTexture(64);
        }

        internal static Texture2D GetBossIcon(ImpactBoss boss)
        {
            if (boss == ImpactBoss.None)
                return null;

            Initialize();
            return _star;
        }

        internal static void Shutdown()
        {
            if (_star == null)
                return;

            try { Object.Destroy(_star); } catch { }
            _star = null;
        }

        private static Texture2D BuildStarTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, false)
            {
                name = "ImpactCue_Boss_Star",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            var outer = size * 0.455f;
            var inner = outer * 0.405f;
            var points = new Vector2[10];

            for (var i = 0; i < points.Length; i++)
            {
                var radius = (i & 1) == 0 ? outer : inner;
                var angle = (-90f + i * 36f) * Mathf.Deg2Rad;
                points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }

            var pixels = new Color32[size * size];
            const int samples = 4;
            const float sampleWeight = 1f / (samples * samples);

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var coverage = 0f;
                    for (var sy = 0; sy < samples; sy++)
                    {
                        for (var sx = 0; sx < samples; sx++)
                        {
                            var sample = new Vector2(
                                x + (sx + 0.5f) / samples,
                                y + (sy + 0.5f) / samples);

                            if (PointInStar(sample, center, points))
                                coverage += sampleWeight;
                        }
                    }

                    var alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(coverage) * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static bool PointInStar(Vector2 point, Vector2 center, Vector2[] points)
        {
            for (var i = 0; i < points.Length; i++)
            {
                var next = (i + 1) % points.Length;
                if (PointInTriangle(point, center, points[i], points[next]))
                    return true;
            }

            return false;
        }

        private static bool PointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            var v0 = c - a;
            var v1 = b - a;
            var v2 = p - a;

            var dot00 = Vector2.Dot(v0, v0);
            var dot01 = Vector2.Dot(v0, v1);
            var dot02 = Vector2.Dot(v0, v2);
            var dot11 = Vector2.Dot(v1, v1);
            var dot12 = Vector2.Dot(v1, v2);

            var denominator = dot00 * dot11 - dot01 * dot01;
            if (Mathf.Abs(denominator) < 0.000001f)
                return false;

            var inv = 1f / denominator;
            var u = (dot11 * dot02 - dot01 * dot12) * inv;
            var v = (dot00 * dot12 - dot01 * dot02) * inv;
            return u >= 0f && v >= 0f && u + v <= 1f;
        }
    }
}
