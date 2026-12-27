using System;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static void DrawHitMarker(bool editing, bool previewing)
        {
            var hit = CombatRuntime.CurrentHit;
            if (!previewing && hit == null)
                return;

            if (!previewing && !Plugin.ShowHitMarkerWhileAiming.Value && hit.WasAiming)
                return;

            var duration = Math.Max(0.05f, Plugin.HitDuration.Value);
            var age = previewing ? 0.09f : Plugin.HudTime - hit.Started;
            if (!previewing && (age < 0f || age > duration))
                return;

            var t = previewing ? 1f : Mathf.Clamp01(age / duration);
            var fadeIn = previewing ? 1f : Mathf.Clamp01(age / 0.035f);
            var fadeOut = previewing ? 1f : Mathf.Clamp01((duration - age) / 0.09f);
            var alpha = previewing ? 0.95f : Mathf.Min(fadeIn, fadeOut);
            var settleProgress = Mathf.Clamp01(t * 1.8f);
            var settleRemaining = 1f - settleProgress;
            var settle = 1f - settleRemaining * settleRemaining * settleRemaining;
            var screenWidth = Screen.width;
            var screenHeight = Screen.height;
            var scale = Mathf.Clamp(screenHeight / 1080f, 0.70f, 1.60f)
                        * Plugin.MarkerScale.Value * Plugin.GlobalHudScale.Value;

            var center = new Vector2(
                Mathf.Clamp01(Plugin.HitMarkerX.Value) * screenWidth,
                Mathf.Clamp01(Plugin.HitMarkerY.Value) * screenHeight);

            if (!previewing && Plugin.DynamicMarker.Value && hit.Point.sqrMagnitude > 0.00001f)
            {
                var camera = CrosshairTargetDetector.ResolveCamera();
                if (camera != null)
                {
                    var point = camera.WorldToViewportPoint(hit.Point);
                    if (point.z > 0f && point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f)
                        center = new Vector2(point.x * screenWidth, (1f - point.y) * screenHeight);
                }
            }

            var finalGap = Math.Max(2f, Plugin.MarkerGap.Value) * scale;
            var gap = Mathf.Lerp(finalGap + 10f * scale, finalGap, settle);
            var length = 11f * scale;
            var thickness = Mathf.Max(0.8f, Plugin.MarkerThickness.Value * scale);

            var baseColor = Plugin.HitMarkerColor.Value;
            var customHead = !previewing && hit.IsHeadshot && Plugin.SeparateHead.Value;
            if (customHead && Plugin.UseHeadshotMarkerColor.Value)
                baseColor = Plugin.HeadshotHitMarkerColor.Value;
            else if (!previewing && hit.Kind == ImpactKind.Kill && Plugin.UseKillMarkerColor.Value)
                baseColor = Plugin.KillMarkerColor.Value;
            else if (!previewing && hit.Kind == ImpactKind.Head && Plugin.UseHeadshotMarkerColor.Value)
                baseColor = Plugin.HeadshotHitMarkerColor.Value;

            var color = WithAlpha(baseColor, alpha);
            var opacity = Mathf.Clamp01(Plugin.GlobalHudOpacity.Value);
            var shadow = new Color(0f, 0f, 0f, 0.50f * alpha * opacity);

            var markerStyle = customHead ? Plugin.HeadStyle.Value : Plugin.HitMarkerStyle.Value;
            DrawMarkerStyle(center, gap, length, thickness, shadow, scale, true, markerStyle);
            DrawMarkerStyle(center, gap, length, thickness, color, scale, false, markerStyle);

            if (editing)
            {
                var bounds = new Rect(center.x - 52f * scale, center.y - 52f * scale, 104f * scale, 104f * scale);
                HandleMarkerDrag(bounds);
                DrawElementLabel(center + new Vector2(0f, -62f * scale), "HIT MARKER", scale);
            }
        }

        private static void DrawMarkerStyle(Vector2 center, float gap, float length, float thickness, Color color, float scale, bool shadow, MarkerStyleMode markerStyle)
        {
            switch (markerStyle)
            {
                case MarkerStyleMode.Cross:
                    DrawMarkerSlash(center + new Vector2(0f, -gap), 90f, length, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(0f, gap), 90f, length, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(-gap, 0f), 0f, length, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(gap, 0f), 0f, length, thickness, color, scale, shadow);
                    break;

                case MarkerStyleMode.Corner:
                    var arm = length * 0.72f;
                    DrawMarkerSlash(center + new Vector2(-gap, -gap), 0f, arm, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(-gap, -gap), 90f, arm, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(gap, -gap), 0f, arm, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(gap, -gap), 90f, arm, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(-gap, gap), 0f, arm, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(-gap, gap), 90f, arm, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(gap, gap), 0f, arm, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(gap, gap), 90f, arm, thickness, color, scale, shadow);
                    break;

                case MarkerStyleMode.Minimal:
                    DrawMarkerSlash(center + new Vector2(-gap, -gap), 45f, length, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(gap, gap), 45f, length, thickness, color, scale, shadow);
                    break;

                default:
                    DrawMarkerSlash(center + new Vector2(-gap, -gap), 45f, length, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(gap, -gap), -45f, length, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(-gap, gap), -45f, length, thickness, color, scale, shadow);
                    DrawMarkerSlash(center + new Vector2(gap, gap), 45f, length, thickness, color, scale, shadow);
                    break;
            }
        }

        private static void DrawMarkerSlash(Vector2 pivot, float angle, float length, float thickness, Color color, float scale, bool shadow)
        {
            var offset = shadow ? new Vector2(1.1f * scale, 1.1f * scale) : Vector2.zero;
            DrawRotatedBar(pivot + offset, length, thickness, angle, color);
        }
    }
}
