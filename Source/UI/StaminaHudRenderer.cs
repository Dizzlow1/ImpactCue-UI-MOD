using System;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static GUIStyle _staminaHudLabelStyle;
        private static GUIStyle _staminaHudValueStyle;
        private static int _cachedStaminaValue = int.MinValue;
        private static bool _cachedStaminaAsPercent;
        private static string _cachedStaminaText = "100";
        private static string _cachedStaminaLabelLanguage = string.Empty;
        private static string _cachedStaminaLabel = "STAMINA";

        private static void DrawStaminaHud(bool editing, bool previewing)
        {
            if (!previewing && !HudTelemetryRuntime.CanRenderTacticalHudNow)
                return;

            var data = HudTelemetryRuntime.Snapshot;
            if (!previewing && !data.Valid)
                return;

            var showLabel = Plugin.StaminaHudShowLabel == null || Plugin.StaminaHudShowLabel.Value;
            var showBar = Plugin.StaminaHudShowBar == null || Plugin.StaminaHudShowBar.Value;
            var showNumber = Plugin.StaminaHudShowNumber == null || Plugin.StaminaHudShowNumber.Value;
            if (!showLabel && !showBar && !showNumber && !editing)
                return;

            var current = previewing ? 72f : Mathf.Max(0f, data.StaminaCurrent);
            var maximum = previewing ? 100f : Mathf.Max(1f, data.StaminaMaximum);
            var ratio = Mathf.Clamp01(current / maximum);
            var asPercent = Plugin.StaminaHudNumberAsPercent != null && Plugin.StaminaHudNumberAsPercent.Value;
            var rounded = asPercent ? HudSupplementPolicy.ResourcePercentage(current, previewing ? maximum : data.StaminaMaximum) : Mathf.RoundToInt(current);
            if (_cachedStaminaValue != rounded || _cachedStaminaAsPercent != asPercent)
            {
                _cachedStaminaValue = rounded;
                _cachedStaminaAsPercent = asPercent;
                _cachedStaminaText = rounded.ToString() + (asPercent ? "%" : string.Empty);
            }

            EnsureStaminaHudStyles();

            var screenScale = GetScreenScale() * Mathf.Max(0.1f, Plugin.GlobalHudScale.Value);
            var localScale = Plugin.StaminaHudScale != null ? Mathf.Clamp(Plugin.StaminaHudScale.Value, 0.60f, 1.80f) : 1f;
            var scale = screenScale * localScale;
            var opacity = (Plugin.StaminaHudOpacity != null ? Mathf.Clamp01(Plugin.StaminaHudOpacity.Value) : 0.92f) * _frameGlobalOpacity;
            var color = Plugin.StaminaHudColor != null ? Plugin.StaminaHudColor.Value : Color.white;
            if (Plugin.StaminaHudWarningEnabled != null && Plugin.StaminaHudWarningEnabled.Value &&
                HudSupplementPolicy.IsResourceLow(current, previewing ? maximum : data.StaminaMaximum,
                    Plugin.StaminaHudWarningThresholdPercent != null ? Plugin.StaminaHudWarningThresholdPercent.Value : 25f))
                color = Plugin.StaminaHudWarningColor != null ? Plugin.StaminaHudWarningColor.Value : new Color(1f, 0.26f, 0.22f, 1f);

            var barWidth = showBar ? 176f * scale : 0f;
            var numberWidth = showNumber ? 46f * scale : 0f;
            var gap = showBar && showNumber ? 9f * scale : 0f;
            var labelHeight = showLabel ? 13f * scale : 0f;
            var labelWidth = showLabel ? 90f * scale : 0f;
            var labelGap = showLabel && showBar ? 4f * scale : 0f;
            var barHeight = showBar ? Mathf.Max(4f, 5f * scale) : 0f;
            var contentHeight = showBar ? labelHeight + labelGap + barHeight : labelHeight;
            if (showNumber)
                contentHeight = Mathf.Max(contentHeight, 22f * scale);
            var totalWidth = Mathf.Max(56f * scale, Mathf.Max(labelWidth, barWidth + gap + numberWidth));
            var totalHeight = Mathf.Max(editing ? 22f * scale : 0f, contentHeight);

            var x = Mathf.Clamp01(Plugin.StaminaHudX != null ? Plugin.StaminaHudX.Value : 0.420f) * Screen.width;
            var y = Mathf.Clamp01(Plugin.StaminaHudY != null ? Plugin.StaminaHudY.Value : 0.925f) * Screen.height;
            x = Mathf.Clamp(x, 0f, Mathf.Max(0f, Screen.width - totalWidth));
            y = Mathf.Clamp(y, 0f, Mathf.Max(0f, Screen.height - totalHeight));
            var bounds = new Rect(x, y, totalWidth, totalHeight);

            _staminaHudLabelStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(9f * scale));
            _staminaHudValueStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(14f * scale));

            if (showLabel)
            {
                DrawLabelWithShadow(
                    new Rect(x, y, Mathf.Max(barWidth, 90f * scale), labelHeight + 2f * scale),
                    GetStaminaHudLabel(),
                    _staminaHudLabelStyle,
                    WithAlpha(color, opacity * 0.78f),
                    opacity,
                    Mathf.Max(1f, scale));
            }

            if (showBar)
            {
                var track = new Rect(x, y + labelHeight + labelGap, barWidth, barHeight);
                DrawSolid(track, WithAlpha(Color.black, opacity * 0.50f));
                if (ratio > 0f)
                    DrawSolid(new Rect(track.x, track.y, track.width * ratio, track.height), WithAlpha(color, opacity));

                for (var i = 1; i < 5; i++)
                {
                    var tickX = track.x + track.width * (i / 5f);
                    DrawSolid(new Rect(tickX, track.y, Mathf.Max(1f, 0.8f * scale), track.height), WithAlpha(Color.black, opacity * 0.58f));
                }
            }

            if (showNumber)
            {
                var valueX = showBar ? x + barWidth + gap : x;
                var valueY = y + Mathf.Max(0f, (contentHeight - 22f * scale) * 0.5f);
                DrawLabelWithShadow(
                    new Rect(valueX, valueY, numberWidth, 22f * scale),
                    _cachedStaminaText,
                    _staminaHudValueStyle,
                    WithAlpha(color, opacity),
                    opacity,
                    Mathf.Max(1f, scale));
            }

            if (editing)
            {
                DrawEditOutline(bounds, scale);
                DrawElementLabel(new Vector2(bounds.center.x, bounds.y - 9f * scale), GetStaminaHudLabel(), scale);
                HandleStaminaHudDrag(bounds);
            }
        }


        private static string GetStaminaHudLabel()
        {
            var language = LocalizationManager.ActiveLanguageCode ?? string.Empty;
            if (!string.Equals(_cachedStaminaLabelLanguage, language, StringComparison.Ordinal))
            {
                _cachedStaminaLabelLanguage = language;
                _cachedStaminaLabel = LocalizationManager.GetUiText("hud.stamina.label", "STAMINA");
            }
            return _cachedStaminaLabel;
        }

        private static void EnsureStaminaHudStyles()
        {
            if (_staminaHudLabelStyle == null)
            {
                _staminaHudLabelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.UpperLeft,
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Overflow
                };
            }

            if (_staminaHudValueStyle == null)
            {
                _staminaHudValueStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleRight,
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Overflow
                };
            }
        }
    }
}
