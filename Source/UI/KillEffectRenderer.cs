using System;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static void DrawKillEffect(bool editing, bool previewing, bool settingsPreview = false, float settingsPreviewElapsed = -1f)
        {
            var forcedPreview = previewing || settingsPreview;
            if (!forcedPreview && (Plugin.KillEffectEnabled == null || !Plugin.KillEffectEnabled.Value))
                return;

            var effect = CombatRuntime.CurrentKillEffect;
            if (!forcedPreview && effect == null)
                return;

            if (!forcedPreview && effect.WasAiming && Plugin.KillEffectShowWhileScoped != null && !Plugin.KillEffectShowWhileScoped.Value)
                return;

            var duration = Plugin.KillEffectDuration != null ? Math.Max(0.08f, Plugin.KillEffectDuration.Value) : 0.34f;
            if (settingsPreview)
                duration = Mathf.Max(0.40f, duration);

            var started = effect != null ? effect.Started : Plugin.HudTime;
            var age = previewing
                ? 0.08f
                : settingsPreview
                    ? Mathf.Repeat(Mathf.Max(0f, settingsPreviewElapsed >= 0f ? settingsPreviewElapsed : Time.unscaledTime), duration)
                    : Plugin.HudTime - started;
            if (!forcedPreview && (age < 0f || age > duration))
                return;

            var t = previewing ? 0.28f : Mathf.Clamp01(age / duration);
            var fadeIn = previewing ? 1f : Mathf.Clamp01(age / 0.045f);
            var fadeOut = previewing ? 1f : Mathf.Clamp01((duration - age) / Mathf.Max(0.08f, duration * 0.42f));
            var envelope = Mathf.Min(fadeIn, fadeOut);
            var opacity = (Plugin.KillEffectOpacity != null ? Mathf.Clamp01(Plugin.KillEffectOpacity.Value) : 0.9f) * envelope;

            var screenScale = Mathf.Clamp(Screen.height / 1080f, 0.70f, 1.60f);
            var sizeScale = Plugin.KillEffectSize != null ? Mathf.Max(0.25f, Plugin.KillEffectSize.Value) : 1f;
            var scale = screenScale * sizeScale * Plugin.GlobalHudScale.Value;

            var follow = Plugin.KillEffectFollowHitMarker == null || Plugin.KillEffectFollowHitMarker.Value;
            var nx = follow ? Plugin.HitMarkerX.Value : Plugin.KillEffectX.Value;
            var ny = follow ? Plugin.HitMarkerY.Value : Plugin.KillEffectY.Value;
            var center = new Vector2(Mathf.Clamp01(nx) * Screen.width, Mathf.Clamp01(ny) * Screen.height);

            var preset = Plugin.KillEffectPresetEntry != null ? Plugin.KillEffectPresetEntry.Value : KillEffectPreset.CleanPulse;
            var isSample = previewing || settingsPreview || effect == null;
            var baseColor = ResolveKillEffectColor(
                preset,
                isSample ? false : effect.Boss,
                isSample ? false : effect.Headshot);
            var color = WithAlpha(baseColor, opacity);

            if (!settingsPreview && Plugin.KillEffectScreenFlash != null && Plugin.KillEffectScreenFlash.Value)
            {
                var strength = Plugin.KillEffectScreenFlashStrength != null
                    ? Mathf.Clamp(Plugin.KillEffectScreenFlashStrength.Value, 0f, 0.20f)
                    : 0.055f;
                var flashCurve = Mathf.Pow(1f - t, 3f);
                DrawSolid(new Rect(0f, 0f, Screen.width, Screen.height), WithAlpha(baseColor, strength * flashCurve));
            }

            var pop = 1f + Mathf.Sin(Mathf.Clamp01(t * 1.35f) * Mathf.PI) * 0.12f;
            if (!forcedPreview && effect.Boss && Plugin.KillEffectBossAccent != null && Plugin.KillEffectBossAccent.Value)
                pop += Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI) * 0.08f;

            var radius = 28f * scale * pop;
            var line = Mathf.Max(1.1f, 2.0f * scale);
            var glowEnabled = Plugin.KillEffectGlow != null && Plugin.KillEffectGlow.Value;
            var glowStrength = Plugin.KillEffectGlowStrength != null ? Mathf.Clamp01(Plugin.KillEffectGlowStrength.Value) : 0.20f;

            if (glowEnabled && glowStrength > 0.001f)
            {
                var glow = WithAlpha(baseColor, opacity * glowStrength);
                DrawKillEffectShape(preset, center, radius * 1.05f, line * 3.2f, glow, t);
                DrawKillEffectShape(preset, center, radius * 1.02f, line * 1.9f, WithAlpha(baseColor, opacity * glowStrength * 0.75f), t);
            }

            DrawKillEffectShape(preset, center, radius, line, color, t);

            if (editing)
            {
                DrawElementLabel(center + new Vector2(0f, -52f * scale), "KILL EFFECT", scale);
            }
        }

        internal static void DrawKillEffectSettingsPreviewOverlay(float previewElapsed)
        {
            var previousColor = GUI.color;
            var previousBackgroundColor = GUI.backgroundColor;
            var previousContentColor = GUI.contentColor;
            var previousMatrix = GUI.matrix;
            var previousEnabled = GUI.enabled;
            var previousOpacity = _frameGlobalOpacity;
            try
            {
                _frameGlobalOpacity = Plugin.GlobalHudOpacity != null
                    ? Mathf.Clamp01(Plugin.GlobalHudOpacity.Value)
                    : 1f;
                DrawKillEffect(false, false, true, previewElapsed);
            }
            finally
            {
                _frameGlobalOpacity = previousOpacity;
                GUI.color = previousColor;
                GUI.backgroundColor = previousBackgroundColor;
                GUI.contentColor = previousContentColor;
                GUI.matrix = previousMatrix;
                GUI.enabled = previousEnabled;
            }
        }

        private static Color ResolveKillEffectColor(KillEffectPreset preset, bool boss, bool headshot)
        {
            Color color;
            if (Plugin.KillEffectUsePresetColor != null && !Plugin.KillEffectUsePresetColor.Value)
            {
                color = Plugin.KillEffectColor != null ? Plugin.KillEffectColor.Value : Color.white;
            }
            else
            {
                switch (preset)
                {
                    case KillEffectPreset.CrossSnap:
                        color = new Color(0.93f, 0.88f, 0.74f, 1f);
                        break;
                    case KillEffectPreset.RadialBurst:
                        color = new Color(1.00f, 0.48f, 0.16f, 1f);
                        break;
                    case KillEffectPreset.DiamondBurst:
                        color = new Color(0.30f, 0.92f, 1.00f, 1f);
                        break;
                    case KillEffectPreset.StarBurst:
                        color = new Color(0.67f, 0.49f, 1.00f, 1f);
                        break;
                    default:
                        color = Color.white;
                        break;
                }
            }

            if (boss && Plugin.KillEffectBossAccent != null && Plugin.KillEffectBossAccent.Value)
                color = Color.Lerp(color, new Color(1.00f, 0.18f, 0.18f, 1f), 0.72f);
            else if (headshot && Plugin.KillEffectHeadshotAccent != null && Plugin.KillEffectHeadshotAccent.Value)
                color = Color.Lerp(color, Color.white, 0.30f);

            return color;
        }

        private static void DrawKillEffectShape(KillEffectPreset preset, Vector2 center, float radius, float thickness, Color color, float t)
        {
            switch (preset)
            {
                case KillEffectPreset.CrossSnap:
                    DrawCardinalSnap(center, radius, thickness, color, t);
                    break;
                case KillEffectPreset.RadialBurst:
                    DrawRadialBurst(center, radius, thickness, color, 6, t, 0f);
                    break;
                case KillEffectPreset.DiamondBurst:
                    DrawDiamondBurst(center, radius, thickness, color, t);
                    break;
                case KillEffectPreset.StarBurst:
                    DrawRadialBurst(center, radius, thickness, color, 8, t, 22.5f);
                    break;
                default:
                    DrawCleanPulse(center, radius, thickness, color, t);
                    break;
            }
        }

        private static void DrawCleanPulse(Vector2 center, float radius, float thickness, Color color, float t)
        {
            var travel = Mathf.Lerp(radius * 0.65f, radius * 1.15f, Mathf.SmoothStep(0f, 1f, t));
            var length = radius * 0.34f;
            DrawRotatedBar(center + new Vector2(-travel, -travel), length, thickness, 45f, color);
            DrawRotatedBar(center + new Vector2(travel, -travel), length, thickness, -45f, color);
            DrawRotatedBar(center + new Vector2(-travel, travel), length, thickness, -45f, color);
            DrawRotatedBar(center + new Vector2(travel, travel), length, thickness, 45f, color);
        }

        private static void DrawCardinalSnap(Vector2 center, float radius, float thickness, Color color, float t)
        {
            var travel = Mathf.Lerp(radius * 1.18f, radius * 0.78f, Mathf.Clamp01(t * 1.8f));
            var length = radius * 0.46f;
            DrawRotatedBar(center + new Vector2(0f, -travel), length, thickness, 0f, color);
            DrawRotatedBar(center + new Vector2(0f, travel), length, thickness, 0f, color);
            DrawRotatedBar(center + new Vector2(-travel, 0f), length, thickness, 90f, color);
            DrawRotatedBar(center + new Vector2(travel, 0f), length, thickness, 90f, color);
        }

        private static void DrawDiamondBurst(Vector2 center, float radius, float thickness, Color color, float t)
        {
            var r = radius * Mathf.Lerp(0.72f, 1.08f, Mathf.SmoothStep(0f, 1f, t));
            var side = r * 0.82f;
            DrawRotatedBar(center + new Vector2(0f, -r * 0.52f), side, thickness, 45f, color);
            DrawRotatedBar(center + new Vector2(r * 0.52f, 0f), side, thickness, -45f, color);
            DrawRotatedBar(center + new Vector2(0f, r * 0.52f), side, thickness, 45f, color);
            DrawRotatedBar(center + new Vector2(-r * 0.52f, 0f), side, thickness, -45f, color);
        }

        private static void DrawRadialBurst(Vector2 center, float radius, float thickness, Color color, int rays, float t, float angleOffset)
        {
            var travel = Mathf.Lerp(radius * 0.55f, radius * 1.10f, Mathf.SmoothStep(0f, 1f, t));
            var length = radius * Mathf.Lerp(0.42f, 0.25f, t);
            for (var i = 0; i < rays; i++)
            {
                var angle = angleOffset + i * (360f / rays);
                var radians = angle * Mathf.Deg2Rad;
                var direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));
                DrawRotatedBar(center + direction * travel, length, thickness, angle, color);
            }
        }
    }
}
