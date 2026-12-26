using System;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class CrosshairAssets
    {
        private const int PresetTextureCount = 14;
        private static readonly Texture2D[] PresetTextures = new Texture2D[PresetTextureCount];
        private static bool _loadAttempted;

        internal static Texture2D GetTexture(CrosshairPreset preset)
        {
            var index = (int)preset;
            if (index < 0 || index >= PresetTextureCount)
                return null;

            EnsureLoaded();
            return PresetTextures[index];
        }

        internal static void Preload()
        {
            EnsureLoaded();
        }

        internal static void Release()
        {
            for (var i = 0; i < PresetTextures.Length; i++)
            {
                var texture = PresetTextures[i];
                if (texture == null)
                    continue;

                try { UnityEngine.Object.Destroy(texture); }
                catch { }
                PresetTextures[i] = null;
            }

            _loadAttempted = false;
        }

        internal static string GetDisplayName(CrosshairPreset preset)
        {
            switch (preset)
            {
                case CrosshairPreset.PrecisionDot: return "Precision Dot";
                case CrosshairPreset.ClassicCross: return "Classic Cross";
                case CrosshairPreset.Bracket: return "Bracket";
                case CrosshairPreset.ThreeDot: return "Three Dot";
                case CrosshairPreset.XStyle: return "X Style";
                case CrosshairPreset.MicroX: return "Micro X";
                case CrosshairPreset.RingCross: return "Ring Cross";
                case CrosshairPreset.PrecisionRing: return "Precision Ring";
                case CrosshairPreset.CircleDot: return "Circle + Dot";
                case CrosshairPreset.CrossCircle: return "Cross Circle";
                case CrosshairPreset.BracketDot: return "Bracket + Dot";
                case CrosshairPreset.PrecisionArc: return "Precision Arc";
                case CrosshairPreset.TacticalBracket: return "Tactical Bracket";
                case CrosshairPreset.DoubleRingCross: return "Double Ring Cross";
                case CrosshairPreset.Custom: return "Manual";
                case CrosshairPreset.UserImage: return "Image";
                default: return preset.ToString();
            }
        }

        internal static void DrawThumbnail(Rect rect, CrosshairPreset preset, Color color, float rotation = 0f)
        {
            if (rect.width <= 0f || rect.height <= 0f)
                return;

            if (preset == CrosshairPreset.Custom)
            {
                DrawCustomThumbnail(rect, color, rotation);
                return;
            }

            var texture = GetTexture(preset);
            if (texture == null)
            {
                DrawCustomThumbnail(rect, color, rotation);
                return;
            }

            var size = Mathf.Min(rect.width, rect.height);
            var drawRect = new Rect(
                rect.center.x - size * 0.5f,
                rect.center.y - size * 0.5f,
                size,
                size);

            var previousColor = GUI.color;
            var previousMatrix = GUI.matrix;
            try
            {
                GUI.color = color;
                if (Mathf.Abs(rotation) > 0.01f)
                    GUIUtility.RotateAroundPivot(rotation, rect.center);
                GUI.DrawTexture(drawRect, texture, ScaleMode.ScaleToFit, true);
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
            }
        }

        private static void DrawCustomThumbnail(Rect rect, Color color, float rotation)
        {
            var previousColor = GUI.color;
            var previousMatrix = GUI.matrix;
            try
            {
                GUI.color = color;
                if (Mathf.Abs(rotation) > 0.01f)
                    GUIUtility.RotateAroundPivot(rotation, rect.center);

                var previewSize = Mathf.Min(rect.width, rect.height);
                var unit = previewSize / 64f;
                var configuredScale = CrosshairSizing.GetScale();
                var configuredThickness = Plugin.CrosshairThickness != null ? Plugin.CrosshairThickness.Value : 2f;
                var configuredGap = Plugin.CrosshairGap != null ? Plugin.CrosshairGap.Value : 8f;
                var thickness = Mathf.Max(1f, configuredThickness * unit * configuredScale);
                var gap = Mathf.Max(0f, configuredGap * unit * configuredScale);
                var length = Mathf.Max(3f, 13f * unit * configuredScale);
                var maxRadius = previewSize * 0.46f;
                if (gap + length > maxRadius)
                    length = Mathf.Max(2f, maxRadius - gap);

                var c = rect.center;
                GUI.DrawTexture(new Rect(c.x - thickness * 0.5f, c.y - gap - length, thickness, length), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(c.x - thickness * 0.5f, c.y + gap, thickness, length), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(c.x - gap - length, c.y - thickness * 0.5f, length, thickness), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(c.x + gap, c.y - thickness * 0.5f, length, thickness), Texture2D.whiteTexture);

                if (Plugin.CrosshairCenterDot != null && Plugin.CrosshairCenterDot.Value)
                {
                    var dot = Mathf.Max(1.5f, thickness * 1.45f);
                    GUI.DrawTexture(new Rect(c.x - dot * 0.5f, c.y - dot * 0.5f, dot, dot), Texture2D.whiteTexture);
                }
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
            }
        }

        private static void EnsureLoaded()
        {
            if (_loadAttempted)
                return;

            _loadAttempted = true;
            for (var i = 0; i < PresetTextures.Length; i++)
            {
                var id = i.ToString("00");
                PresetTextures[i] = ImpactGui.LoadEmbeddedRgba(
                    "ImpactCue.Crosshair.Preset" + id + ".rgba",
                    "ImpactCue Crosshair " + id);
            }
        }
    }
}
