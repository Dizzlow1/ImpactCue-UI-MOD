using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static Texture2D _healthIconTexture;
        private static Texture2D _healthHealingIconTexture;
        private static Texture2D _healthDamagedIconTexture;
        private static Texture2D _weightIconTexture;
        private static Texture2D _breathIconTexture;
        private static Texture2D _hydrationIconTexture;
        private static Texture2D _energyIconTexture;
        private static Texture2D _ammoIconTexture;
        private static Texture2D _ammoAutoIconTexture;
        private static Texture2D _ammoSemiIconTexture;
        private static Texture2D _pmcExtractIconTexture;
        private static Texture2D _scavExtractIconTexture;
        private static Texture2D _transitIconTexture;
        private static Texture2D _questIconTexture;
        private static Texture2D _airdropIconTexture;
        private static Texture2D _btrIconTexture;
        private static Texture2D _trainIconTexture;
        private static Texture2D _extractOpenBadgeTexture;
        private static Texture2D _extractConditionalBadgeTexture;
        private static Texture2D _extractClosedBadgeTexture;
        private static Texture2D _grenadeFragIconTexture;
        private static Texture2D _grenadeSmokeGasIconTexture;
        private static bool _tacticalIconLoadAttempted;

        private static void DrawHealthIcon(Rect rect, Color color, HealthIconVisualState state)
        {
            EnsureTacticalIconTextures();
            var texture = _healthIconTexture;
            if (state == HealthIconVisualState.Healing && _healthHealingIconTexture != null)
                texture = _healthHealingIconTexture;
            else if (state == HealthIconVisualState.Damaged && _healthDamagedIconTexture != null)
                texture = _healthDamagedIconTexture;
            DrawTintedIcon(rect, texture, color);
        }

        internal static void DrawWeightFillIcon(Rect rect, float weightKg, float opacity)
        {
            EnsureTacticalIconTextures();
            if (_weightIconTexture == null)
                return;

            var fill = Mathf.Clamp01(weightKg / 70f);
            var danger = Mathf.Clamp01((weightKg - 25f) / 45f);
            var fillColor = Color.Lerp(Color.white, new Color(0.96f, 0.10f, 0.08f, 1f), danger);
            DrawVerticalFillIcon(rect, _weightIconTexture, fill, fillColor, opacity, 0.16f);
        }

        internal static void DrawBreathFillIcon(Rect rect, float breath01, float opacity)
        {
            DrawBreathFillIcon(rect, breath01, opacity, Color.white);
        }

        internal static void DrawBreathFillIcon(Rect rect, float breath01, float opacity, Color color)
        {
            EnsureTacticalIconTextures();
            if (_breathIconTexture == null)
                return;

            DrawVerticalFillIcon(rect, _breathIconTexture, Mathf.Clamp01(breath01), color, opacity, 0.16f);
        }

        private static void DrawHydrationFillIcon(Rect rect, float hydration, Color fillColor, float opacity)
        {
            EnsureTacticalIconTextures();
            DrawVerticalFillIcon(rect, _hydrationIconTexture, Mathf.Clamp01(hydration / 100f), fillColor, opacity, 0.14f);
        }

        private static void DrawEnergyFillIcon(Rect rect, float energy, Color fillColor, float opacity)
        {
            EnsureTacticalIconTextures();
            DrawVerticalFillIcon(rect, _energyIconTexture, Mathf.Clamp01(energy / 100f), fillColor, opacity, 0.14f);
        }

        private static void DrawVerticalFillIcon(Rect rect, Texture2D texture, float fill01, Color fillColor, float opacity, float emptyAlpha)
        {
            if (texture == null)
                return;

            DrawTintedIcon(rect, texture, new Color(1f, 1f, 1f, Mathf.Clamp01(opacity) * Mathf.Clamp01(emptyAlpha)));

            var fill = Mathf.Clamp01(fill01);
            if (fill <= 0.001f)
                return;

            fillColor.a = Mathf.Clamp01(opacity);
            var fillHeight = Mathf.Max(1f, rect.height * fill);
            var clipped = new Rect(rect.x, rect.yMax - fillHeight, rect.width, fillHeight);
            var previous = GUI.color;
            GUI.BeginGroup(clipped);
            try
            {
                GUI.color = fillColor;
                GUI.DrawTexture(
                    new Rect(0f, -(rect.height - fillHeight), rect.width, rect.height),
                    texture,
                    ScaleMode.ScaleToFit,
                    true);
            }
            finally
            {
                GUI.color = previous;
                GUI.EndGroup();
            }
        }

        internal static void DrawAmmoIcon(Rect rect, Color color)
        {
            EnsureTacticalIconTextures();
            DrawTintedIcon(rect, _ammoIconTexture, color);
        }

        private static void DrawBulletIcon(Rect rect, Color color, bool automatic)
        {
            EnsureTacticalIconTextures();
            var texture = automatic ? _ammoAutoIconTexture : _ammoSemiIconTexture;
            if (texture == null)
                texture = _ammoIconTexture;
            DrawTintedIcon(rect, texture, color);
        }

        internal static void DrawGrenadeIcon(Rect rect, Color color, GrenadeHudIconKind iconKind)
        {
            EnsureTacticalIconTextures();
            var texture = iconKind == GrenadeHudIconKind.SmokeGas
                ? _grenadeSmokeGasIconTexture
                : _grenadeFragIconTexture;
            if (texture == null)
                texture = _grenadeFragIconTexture;
            DrawTintedIcon(rect, texture, color);
        }

        private static void DrawExtractIcon(Rect rect, Color color, bool scav)
        {
            EnsureTacticalIconTextures();
            DrawColoredIcon(rect, scav ? _scavExtractIconTexture : _pmcExtractIconTexture, color.a);
        }

        private static void DrawTransitIcon(Rect rect, Color color)
        {
            EnsureTacticalIconTextures();
            DrawColoredIcon(rect, _transitIconTexture, color.a);
        }

        private static void DrawQuestIcon(Rect rect, Color color)
        {
            EnsureTacticalIconTextures();
            DrawTintedIcon(rect, _questIconTexture, color);
        }

        private static void DrawAirdropIcon(Rect rect, Color color)
        {
            EnsureTacticalIconTextures();
            DrawTintedIcon(rect, _airdropIconTexture, color);
        }

        private static void DrawBtrIcon(Rect rect, Color color)
        {
            EnsureTacticalIconTextures();
            DrawTintedIcon(rect, _btrIconTexture, color);
        }

        private static void DrawTrainIcon(Rect rect, Color color)
        {
            EnsureTacticalIconTextures();
            DrawTintedIcon(rect, _trainIconTexture, color);
        }

        private static void DrawExtractStatusBadge(Rect extractRect, CompassMarkerState state, float opacity)
        {
            if (state == CompassMarkerState.Unknown)
                return;
            EnsureTacticalIconTextures();
            Texture2D texture;
            Color color;
            switch (state)
            {
                case CompassMarkerState.Open:
                    texture = _extractOpenBadgeTexture;
                    color = new Color(0.16f, 0.86f, 0.30f, Mathf.Clamp01(opacity));
                    break;
                case CompassMarkerState.Conditional:
                    texture = _extractConditionalBadgeTexture;
                    color = new Color(1.00f, 0.74f, 0.10f, Mathf.Clamp01(opacity));
                    break;
                case CompassMarkerState.Closed:
                    texture = _extractClosedBadgeTexture;
                    color = new Color(0.95f, 0.10f, 0.08f, Mathf.Clamp01(opacity));
                    break;
                default:
                    return;
            }

            var badgeSize = Mathf.Max(7f, extractRect.width * 0.44f);
            var badgeRect = new Rect(extractRect.xMax - badgeSize * 0.78f, extractRect.yMin - badgeSize * 0.12f, badgeSize, badgeSize);

            if (state == CompassMarkerState.Open)
            {
                var a = new Vector2(badgeRect.x + badgeRect.width * 0.14f, badgeRect.y + badgeRect.height * 0.52f);
                var b = new Vector2(badgeRect.x + badgeRect.width * 0.40f, badgeRect.y + badgeRect.height * 0.76f);
                var c = new Vector2(badgeRect.x + badgeRect.width * 0.88f, badgeRect.y + badgeRect.height * 0.20f);
                var thickness = Mathf.Max(1.35f, badgeSize * 0.19f);
                var outline = new Color(0f, 0f, 0f, Mathf.Clamp01(color.a * 0.58f));
                DrawLineSegment(a, b, thickness + 1.10f, outline);
                DrawLineSegment(b, c, thickness + 1.10f, outline);
                DrawLineSegment(a, b, thickness, color);
                DrawLineSegment(b, c, thickness, color);
                return;
            }

            DrawTintedIcon(badgeRect, texture, color);
        }

        private static void DrawTintedIcon(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null)
                return;

            var previous = GUI.color;
            try
            {
                GUI.color = color;
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        private static void DrawColoredIcon(Rect rect, Texture2D texture, float alpha)
        {
            if (texture == null)
                return;

            var previous = GUI.color;
            try
            {
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        internal static void PreloadTacticalIcons()
        {
            EnsureTacticalIconTextures();
        }

        internal static void ReleaseTacticalIconResources()
        {
            var textures = new HashSet<Texture2D>();
            CollectTexture(textures, ref _healthIconTexture);
            CollectTexture(textures, ref _healthHealingIconTexture);
            CollectTexture(textures, ref _healthDamagedIconTexture);
            CollectTexture(textures, ref _weightIconTexture);
            CollectTexture(textures, ref _breathIconTexture);
            CollectTexture(textures, ref _hydrationIconTexture);
            CollectTexture(textures, ref _energyIconTexture);
            CollectTexture(textures, ref _ammoIconTexture);
            CollectTexture(textures, ref _ammoAutoIconTexture);
            CollectTexture(textures, ref _ammoSemiIconTexture);
            CollectTexture(textures, ref _pmcExtractIconTexture);
            CollectTexture(textures, ref _scavExtractIconTexture);
            CollectTexture(textures, ref _transitIconTexture);
            CollectTexture(textures, ref _questIconTexture);
            CollectTexture(textures, ref _airdropIconTexture);
            CollectTexture(textures, ref _btrIconTexture);
            CollectTexture(textures, ref _trainIconTexture);
            CollectTexture(textures, ref _extractOpenBadgeTexture);
            CollectTexture(textures, ref _extractConditionalBadgeTexture);
            CollectTexture(textures, ref _extractClosedBadgeTexture);
            CollectTexture(textures, ref _grenadeFragIconTexture);
            CollectTexture(textures, ref _grenadeSmokeGasIconTexture);

            foreach (var texture in textures)
            {
                if (texture == null)
                    continue;
                try { UnityEngine.Object.Destroy(texture); } catch { }
            }

            _tacticalIconLoadAttempted = false;
        }

        private static void CollectTexture(HashSet<Texture2D> textures, ref Texture2D texture)
        {
            if (texture != null)
                textures.Add(texture);
            texture = null;
        }

        private static void EnsureTacticalIconTextures()
        {
            if (_tacticalIconLoadAttempted)
                return;

            _tacticalIconLoadAttempted = true;

            _healthIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.HealthNormal.rgba", "ImpactCue Health Icon") ?? LoadEmbeddedRgba("ImpactCue.HudIcons.Health.rgba", "ImpactCue Health Icon");
            _healthHealingIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.HealthHealing.rgba", "ImpactCue Health Healing Icon");
            _healthDamagedIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.HealthDamaged.rgba", "ImpactCue Health Damaged Icon");
            _weightIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.Weight.rgba", "ImpactCue Weight Icon");
            _breathIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.Lungs.rgba", "ImpactCue Breath Lungs Icon");
            _hydrationIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.Hydration.rgba", "ImpactCue Hydration Icon");
            _energyIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.Energy.rgba", "ImpactCue Energy Icon");
            _ammoIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.Ammo.rgba", "ImpactCue Ammo Icon");
            _ammoAutoIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.AmmoAuto.rgba", "ImpactCue Ammo Auto Icon");
            _ammoSemiIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.AmmoSemi.rgba", "ImpactCue Ammo Semi Icon");
            _pmcExtractIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.PmcExtract.rgba", "ImpactCue PMC Extract Icon");
            _scavExtractIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.ScavExtract.rgba", "ImpactCue Scav Extract Icon");
            _transitIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.Transit.rgba", "ImpactCue Transit Icon");
            _questIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.Quest.rgba", "ImpactCue Quest Icon");
            _airdropIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.Airdrop.rgba", "ImpactCue Airdrop Icon");
            _btrIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.Btr.rgba", "ImpactCue BTR Icon");
            _trainIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.Train.rgba", "ImpactCue Train Icon");
            _grenadeFragIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.GrenadeFrag.rgba", "ImpactCue Frag Grenade Icon");
            _grenadeSmokeGasIconTexture = LoadEmbeddedRgba("ImpactCue.HudIcons.GrenadeSmokeGas.rgba", "ImpactCue Smoke Gas Grenade Icon");

            if (_healthIconTexture == null)
                _healthIconTexture = BuildFallbackCrossIcon();
            if (_ammoIconTexture == null)
                _ammoIconTexture = BuildFallbackAmmoIcon();
            if (_ammoAutoIconTexture == null)
                _ammoAutoIconTexture = _ammoIconTexture;
            if (_ammoSemiIconTexture == null)
                _ammoSemiIconTexture = _ammoIconTexture;
            if (_questIconTexture == null)
                _questIconTexture = BuildFallbackQuestIcon();
            if (_airdropIconTexture == null)
                _airdropIconTexture = BuildFallbackAirdropIcon();
            if (_btrIconTexture == null)
                _btrIconTexture = BuildFallbackBtrIcon();
            if (_trainIconTexture == null)
                _trainIconTexture = BuildFallbackTrainIcon();
            _extractOpenBadgeTexture = BuildFallbackCheckBadgeIcon();
            _extractConditionalBadgeTexture = BuildFallbackConditionalBadgeIcon();
            _extractClosedBadgeTexture = BuildFallbackClosedBadgeIcon();
            if (_grenadeFragIconTexture == null)
                _grenadeFragIconTexture = BuildFallbackGrenadeIcon();
            if (_grenadeSmokeGasIconTexture == null)
                _grenadeSmokeGasIconTexture = _grenadeFragIconTexture;
        }

        internal static Texture2D LoadEmbeddedRgba(string resourceName, string textureName)
        {
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                using (var stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                        return null;

                    using (var reader = new BinaryReader(stream))
                    {
                        var width = reader.ReadInt32();
                        var height = reader.ReadInt32();
                        if (width <= 0 || height <= 0 || width > 512 || height > 512)
                            return null;

                        var expected = checked(width * height * 4);
                        var raw = reader.ReadBytes(expected);
                        if (raw.Length != expected)
                            return null;

                        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                        texture.name = textureName;
                        texture.filterMode = FilterMode.Bilinear;
                        texture.wrapMode = TextureWrapMode.Clamp;
                        texture.hideFlags = HideFlags.HideAndDontSave;
                        texture.LoadRawTextureData(raw);
                        texture.Apply(false, true);
                        return texture;
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Debug("HUD icon resource load failed: " + resourceName + " - " + ex.GetType().Name);
                return null;
            }
        }

        private static Texture2D BuildFallbackCrossIcon()
        {
            return BuildHudIcon(
                "................",
                "......####......",
                "......####......",
                "..############..",
                "..############..",
                "......####......",
                "......####......",
                "................");
        }

        private static Texture2D BuildFallbackAmmoIcon()
        {
            return BuildHudIcon(
                "....########....",
                "...##########...",
                "...##......##...",
                "...##.##.##.#...",
                "...##.##.##.#...",
                "...##.##.##.#...",
                "...##########...",
                "....########....");
        }

        private static Texture2D BuildFallbackQuestIcon()
        {
            return BuildHudIcon(
                "....########....",
                "...##########...",
                "...##......##...",
                "...##.######....",
                "...##.######....",
                "...##.######....",
                "...##########...",
                "....########....");
        }

        private static Texture2D BuildFallbackGrenadeIcon()
        {
            return BuildHudIcon(
                "......####......",
                ".....######.....",
                "....########....",
                "...##########...",
                "...##########...",
                "....########....",
                ".....######.....",
                "......####......");
        }

        private static Texture2D BuildFallbackAirdropIcon()
        {
            return BuildHudIcon(
                ".....######.....",
                "...##########...",
                "..###..##..###..",
                ".##....##....##.",
                "......####......",
                ".......##.......",
                ".......##.......",
                ".....######.....",
                "....########....",
                "....########....",
                ".....######.....",
                "................");
        }

        private static Texture2D BuildFallbackBtrIcon()
        {
            return BuildHudIcon(
                "................",
                ".......####.....",
                ".....########...",
                "...############.",
                "..#############.",
                ".###############",
                ".###############",
                "..#############.",
                "...###..##..###.",
                "..####..##..####",
                "..####......####",
                "...##........##.");
        }

        private static Texture2D BuildFallbackTrainIcon()
        {
            return BuildHudIcon(
                "....########....",
                "...##########...",
                "...##......##...",
                "...##.####.##...",
                "...##.####.##...",
                "...##########...",
                "...##########...",
                "....##....##....",
                "...####..####...",
                "..###......###..",
                "................");
        }

        private static Texture2D BuildFallbackCheckBadgeIcon()
        {
            return BuildHudIcon(
                "........",
                "......##",
                ".....##.",
                ".#..##..",
                ".####...",
                "..##....",
                "........");
        }

        private static Texture2D BuildFallbackConditionalBadgeIcon()
        {
            return BuildHudIcon(
                "...##...",
                "...##...",
                "...##...",
                "...##...",
                "........",
                "...##...",
                "...##...");
        }

        private static Texture2D BuildFallbackClosedBadgeIcon()
        {
            return BuildHudIcon(
                "##....##",
                ".##..##.",
                "..####..",
                "...##...",
                "..####..",
                ".##..##.",
                "##....##");
        }

        private static Texture2D BuildHudIcon(params string[] rows)
        {
            if (rows == null || rows.Length == 0)
                return null;

            var height = rows.Length;
            var width = rows[0].Length;
            var pixels = new Color32[width * height];
            var transparent = new Color32(255, 255, 255, 0);
            var solid = new Color32(255, 255, 255, 255);
            for (var i = 0; i < pixels.Length; i++)
                pixels[i] = transparent;

            for (var y = 0; y < height; y++)
            {
                var row = rows[y];
                if (row == null)
                    continue;
                var limit = Mathf.Min(width, row.Length);
                for (var x = 0; x < limit; x++)
                {
                    if (row[x] == '#')
                        pixels[(height - 1 - y) * width + x] = solid;
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "ImpactCue Tactical HUD Fallback Icon";
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.hideFlags = HideFlags.HideAndDontSave;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
