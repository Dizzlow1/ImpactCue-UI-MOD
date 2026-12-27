using EFT;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static float _crosshairPreviewUntil;

        internal static void PreviewCrosshair(float seconds = 2.0f)
        {
            _crosshairPreviewUntil = Mathf.Max(
                _crosshairPreviewUntil,
                Time.unscaledTime + Mathf.Max(0.25f, seconds));
        }

        internal static void PreloadCrosshairResources()
        {
            CrosshairAssets.Preload();
        }

        internal static void ReleaseCrosshairResources()
        {
            _crosshairPreviewUntil = 0f;
            CrosshairTargetDetector.Reset();
            CrosshairAssets.Release();
        }

        private static bool CrosshairPreviewActive => Time.unscaledTime < _crosshairPreviewUntil;

        private static void DrawCrosshair(bool previewing)
        {
            var forcedPreview = CrosshairPreviewActive ||
                (previewing && Plugin.CrosshairEnabled.Value);
            if (!forcedPreview && (Plugin.CrosshairEnabled == null || !Plugin.CrosshairEnabled.Value))
                return;

            if (!forcedPreview && !HudTelemetryRuntime.CanRenderTacticalHudNow)
                return;

            Player player = null;
            if (!forcedPreview)
            {
                player = CombatIntrospection.GetLocalPlayer();
                if (player != null)
                {
                    var scoped = CombatIntrospection.IsScoped(player);
                    var aiming = CombatIntrospection.IsAiming(player);

                    if (scoped && Plugin.CrosshairShowWhileScoped != null && !Plugin.CrosshairShowWhileScoped.Value)
                        return;

                    if (aiming && !scoped && Plugin.CrosshairShowWhileAds != null && !Plugin.CrosshairShowWhileAds.Value)
                        return;
                }
            }

            var resolutionScale = CrosshairSizing.GetResolutionScale();
            var scale = CrosshairSizing.GetScale();
            var opacity = Plugin.CrosshairOpacity != null ? Mathf.Clamp01(Plugin.CrosshairOpacity.Value) : 1f;
            var rotation = Plugin.CrosshairRotation != null ? Plugin.CrosshairRotation.Value : 0f;
            var xOffset = Plugin.CrosshairOffsetX != null ? Plugin.CrosshairOffsetX.Value * resolutionScale : 0f;
            var yOffset = Plugin.CrosshairOffsetY != null ? Plugin.CrosshairOffsetY.Value * resolutionScale : 0f;
            var center = new Vector2(Screen.width * 0.5f + xOffset, Screen.height * 0.5f + yOffset);

            if (!forcedPreview && Plugin.FollowMuzzle.Value && CrosshairTargetDetector.TryMuzzlePoint(player, out var position))
                center = position + new Vector2(xOffset, yOffset);

            var configuredColor = Plugin.CrosshairColor != null ? Plugin.CrosshairColor.Value : Color.white;
            if (!forcedPreview && Plugin.CrosshairEnemyColorChangeEnabled != null &&
                Plugin.CrosshairEnemyColorChangeEnabled.Value &&
                CrosshairTargetDetector.IsEnemyUnderCrosshair(center))
            {
                configuredColor = Plugin.CrosshairEnemyHoverColor != null
                    ? Plugin.CrosshairEnemyHoverColor.Value
                    : Color.red;
            }
            var mainColor = WithAlpha(configuredColor, opacity);
            var outlineEnabled = Plugin.CrosshairOutline != null && Plugin.CrosshairOutline.Value;
            var outlineOpacity = Plugin.CrosshairOutlineOpacity != null
                ? Mathf.Clamp01(Plugin.CrosshairOutlineOpacity.Value)
                : 0.75f;
            var outlineColor = WithAlpha(Color.black, opacity * outlineOpacity);
            var preset = Plugin.CrosshairPresetEntry != null
                ? Plugin.CrosshairPresetEntry.Value
                : CrosshairPreset.ClassicCross;

            if (preset == CrosshairPreset.Custom)
            {
                DrawCustomCrosshair(center, resolutionScale, scale, mainColor, outlineColor, outlineEnabled, rotation);
                return;
            }

            if (preset == CrosshairPreset.UserImage)
            {
                var selectedFile = Plugin.CrosshairImageFile != null ? Plugin.CrosshairImageFile.Value : string.Empty;
                if (ExternalCrosshairManager.TryGetTexture(selectedFile, out var externalTexture) && externalTexture != null)
                {
                    DrawExternalCrosshairTexture(
                        externalTexture,
                        center,
                        CrosshairSizing.GetTextureBoxSize(resolutionScale, scale),
                        rotation,
                        mainColor,
                        outlineColor,
                        outlineEnabled,
                        outlineOpacity,
                        resolutionScale,
                        scale);
                    return;
                }

                preset = CrosshairPreset.ClassicCross;
            }

            var texture = CrosshairAssets.GetTexture(preset);
            if (texture == null)
                return;

            var size = CrosshairSizing.GetTextureBoxSize(resolutionScale, scale);
            if (outlineEnabled && outlineOpacity > 0.001f)
            {
                var outlineOffset = CrosshairSizing.GetOutlineOffset(resolutionScale, scale);
                DrawPresetOutline(texture, center, size, rotation, outlineOffset, outlineColor);
            }

            DrawPresetTexture(texture, center, size, rotation, mainColor);
        }

        private static void DrawExternalCrosshairTexture(
            Texture2D texture,
            Vector2 center,
            float boxSize,
            float rotation,
            Color mainColor,
            Color outlineColor,
            bool outlineEnabled,
            float outlineOpacity,
            float resolutionScale,
            float scale)
        {
            if (texture == null || boxSize <= 0f)
                return;

            var width = Mathf.Max(1f, texture.width);
            var height = Mathf.Max(1f, texture.height);
            var max = Mathf.Max(width, height);
            var drawWidth = boxSize * width / max;
            var drawHeight = boxSize * height / max;

            if (outlineEnabled && outlineOpacity > 0.001f)
            {
                var offset = CrosshairSizing.GetOutlineOffset(resolutionScale, scale);
                DrawPresetTextureRect(texture, center + new Vector2(-offset, 0f), drawWidth, drawHeight, rotation, outlineColor);
                DrawPresetTextureRect(texture, center + new Vector2(offset, 0f), drawWidth, drawHeight, rotation, outlineColor);
                DrawPresetTextureRect(texture, center + new Vector2(0f, -offset), drawWidth, drawHeight, rotation, outlineColor);
                DrawPresetTextureRect(texture, center + new Vector2(0f, offset), drawWidth, drawHeight, rotation, outlineColor);
            }

            DrawPresetTextureRect(texture, center, drawWidth, drawHeight, rotation, mainColor);
        }

        private static void DrawPresetTextureRect(
            Texture2D texture,
            Vector2 center,
            float width,
            float height,
            float rotation,
            Color color)
        {
            if (texture == null || width <= 0f || height <= 0f)
                return;

            var previousMatrix = GUI.matrix;
            var previousColor = GUI.color;
            try
            {
                if (Mathf.Abs(rotation) > 0.01f)
                    GUIUtility.RotateAroundPivot(rotation, center);
                GUI.color = color;
                GUI.DrawTexture(
                    new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height),
                    texture,
                    ScaleMode.ScaleToFit,
                    true);
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
            }
        }

        private static void DrawPresetOutline(
            Texture2D texture,
            Vector2 center,
            float size,
            float rotation,
            float offset,
            Color color)
        {
            DrawPresetTexture(texture, center + new Vector2(-offset, 0f), size, rotation, color);
            DrawPresetTexture(texture, center + new Vector2(offset, 0f), size, rotation, color);
            DrawPresetTexture(texture, center + new Vector2(0f, -offset), size, rotation, color);
            DrawPresetTexture(texture, center + new Vector2(0f, offset), size, rotation, color);
            DrawPresetTexture(texture, center + new Vector2(-offset, -offset), size, rotation, color);
            DrawPresetTexture(texture, center + new Vector2(offset, -offset), size, rotation, color);
            DrawPresetTexture(texture, center + new Vector2(-offset, offset), size, rotation, color);
            DrawPresetTexture(texture, center + new Vector2(offset, offset), size, rotation, color);
        }

        private static void DrawPresetTexture(Texture2D texture, Vector2 center, float size, float rotation, Color color)
        {
            if (texture == null || size <= 0f)
                return;

            var previousMatrix = GUI.matrix;
            var previousColor = GUI.color;
            try
            {
                if (Mathf.Abs(rotation) > 0.01f)
                    GUIUtility.RotateAroundPivot(rotation, center);
                GUI.color = color;
                GUI.DrawTexture(
                    new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size),
                    texture,
                    ScaleMode.ScaleToFit,
                    true);
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
            }
        }

        private static void DrawCustomCrosshair(
            Vector2 center,
            float resolutionScale,
            float scale,
            Color mainColor,
            Color outlineColor,
            bool outlineEnabled,
            float rotation)
        {
            var thicknessSetting = Plugin.CrosshairThickness != null ? Plugin.CrosshairThickness.Value : 2f;
            var gapSetting = Plugin.CrosshairGap != null ? Plugin.CrosshairGap.Value : 8f;
            var thickness = Mathf.Max(0.75f, thicknessSetting * resolutionScale * scale);
            var gap = Mathf.Max(0f, gapSetting * resolutionScale * scale);
            var armLength = Mathf.Max(5f * resolutionScale, 13f * resolutionScale * scale);
            var centerDot = Plugin.CrosshairCenterDot != null && Plugin.CrosshairCenterDot.Value;

            var previousMatrix = GUI.matrix;
            try
            {
                if (Mathf.Abs(rotation) > 0.01f)
                    GUIUtility.RotateAroundPivot(rotation, center);

                if (outlineEnabled && outlineColor.a > 0.001f)
                {
                    var border = Mathf.Max(1f, 1.20f * resolutionScale * Mathf.Max(0.75f, scale));
                    DrawCustomCrosshairShape(
                        center,
                        armLength + border,
                        thickness + border * 2f,
                        Mathf.Max(0f, gap - border * 0.35f),
                        centerDot,
                        outlineColor,
                        border);
                }

                DrawCustomCrosshairShape(center, armLength, thickness, gap, centerDot, mainColor, 0f);
            }
            finally
            {
                GUI.matrix = previousMatrix;
            }
        }

        private static void DrawCustomCrosshairShape(
            Vector2 center,
            float armLength,
            float thickness,
            float gap,
            bool centerDot,
            Color color,
            float dotExtra)
        {
            DrawSolid(new Rect(center.x - thickness * 0.5f, center.y - gap - armLength, thickness, armLength), color);
            DrawSolid(new Rect(center.x - thickness * 0.5f, center.y + gap, thickness, armLength), color);
            DrawSolid(new Rect(center.x - gap - armLength, center.y - thickness * 0.5f, armLength, thickness), color);
            DrawSolid(new Rect(center.x + gap, center.y - thickness * 0.5f, armLength, thickness), color);

            if (!centerDot)
                return;

            var dot = Mathf.Max(thickness * 1.45f, 2.5f) + dotExtra * 2f;
            DrawSolid(new Rect(center.x - dot * 0.5f, center.y - dot * 0.5f, dot, dot), color);
        }
    }
}
