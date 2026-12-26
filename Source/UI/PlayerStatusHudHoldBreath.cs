using System;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static Rect _holdBreathIndicatorBounds;
        private static GUIStyle _holdBreathLabelStyle;
        private static GUIStyle _holdBreathValueStyle;
        private static int _cachedHoldBreathValue = int.MinValue;
        private static string _cachedHoldBreathText = "72";
        private static string _cachedHoldBreathLabelLanguage = string.Empty;
        private static string _cachedHoldBreathLabel = "BREATH";

        private static void DrawHoldBreathBar(
            bool editing,
            bool previewing,
            bool active,
            float oxygenCurrent,
            float oxygenMaximum,
            float baseScale,
            float opacity)
        {
            if (Plugin.StatusShowHoldBreath != null && !Plugin.StatusShowHoldBreath.Value)
            {
                _holdBreathIndicatorBounds = new Rect();
                return;
            }

            var onlyWhenHolding = Plugin.StatusHoldBreathOnlyWhenHolding == null || Plugin.StatusHoldBreathOnlyWhenHolding.Value;
            if (onlyWhenHolding && !active && !editing && !previewing)
            {
                _holdBreathIndicatorBounds = new Rect();
                return;
            }

            EnsureHoldBreathStyles();

            var scale = GetStatusElementScale(baseScale, Plugin.StatusHoldBreathScale);
            var position = GetStatusElementPosition(Plugin.StatusHoldBreathX, Plugin.StatusHoldBreathY);
            var elementOpacity = opacity * (Plugin.StatusHoldBreathOpacity != null
                ? Mathf.Clamp01(Plugin.StatusHoldBreathOpacity.Value)
                : 1f);

            var maximum = previewing ? 100f :
                (!float.IsNaN(oxygenMaximum) && !float.IsInfinity(oxygenMaximum) && oxygenMaximum > 0.01f
                    ? oxygenMaximum : 100f);
            var current = previewing ? 72f :
                (!float.IsNaN(oxygenCurrent) && !float.IsInfinity(oxygenCurrent)
                    ? Mathf.Clamp(oxygenCurrent, 0f, maximum) : 0f);
            var ratio = Mathf.Clamp01(current / maximum);
            var singleIcon = Plugin.StatusHoldBreathSingleIcon != null && Plugin.StatusHoldBreathSingleIcon.Value;
            var showLabel = Plugin.StatusHoldBreathShowLabel == null || Plugin.StatusHoldBreathShowLabel.Value;
            var showBar = Plugin.StatusHoldBreathShowBar == null || Plugin.StatusHoldBreathShowBar.Value;
            var showNumber = Plugin.StatusHoldBreathShowNumber == null || Plugin.StatusHoldBreathShowNumber.Value;
            var color = Plugin.StatusHoldBreathColor != null ? Plugin.StatusHoldBreathColor.Value : Color.white;
            if (Plugin.StatusHoldBreathWarningEnabled != null && Plugin.StatusHoldBreathWarningEnabled.Value &&
                HudSupplementPolicy.IsResourceLow(current, previewing ? maximum : oxygenMaximum,
                    Plugin.StatusHoldBreathWarningThresholdPercent != null ? Plugin.StatusHoldBreathWarningThresholdPercent.Value : 25f))
                color = Plugin.StatusHoldBreathWarningColor != null ? Plugin.StatusHoldBreathWarningColor.Value : new Color(1f, 0.26f, 0.22f, 1f);

            var iconSize = 30f * scale;
            if (singleIcon || (!showLabel && !showBar && !showNumber))
            {
                var iconX = Mathf.Clamp(position.x, 0f, Mathf.Max(0f, Screen.width - iconSize));
                var iconY = Mathf.Clamp(position.y, 0f, Mathf.Max(0f, Screen.height - iconSize));
                var iconBounds = new Rect(iconX, iconY, iconSize, iconSize);
                _holdBreathIndicatorBounds = iconBounds;
                DrawBreathFillIcon(iconBounds, ratio, elementOpacity * color.a, color);

                if (editing)
                {
                    DrawEditOutline(iconBounds, scale);
                    DrawElementLabel(new Vector2(iconBounds.center.x, iconBounds.y - 9f * scale), GetHoldBreathLabel(), scale);
                    HandlePlayerStatusElementDrag(
                        iconBounds,
                        DragTarget.PlayerStatusHoldBreath,
                        Plugin.StatusHoldBreathX,
                        Plugin.StatusHoldBreathY,
                        Plugin.StatusHoldBreathScale,
                        LocalizedCompactHudSetting("Show Hold Breath"));
                }
                return;
            }

            var rounded = Mathf.RoundToInt(current);
            if (_cachedHoldBreathValue != rounded)
            {
                _cachedHoldBreathValue = rounded;
                _cachedHoldBreathText = rounded.ToString();
            }

            var iconGap = 8f * scale;
            var barWidth = showBar ? 132f * scale : 0f;
            var numberWidth = showNumber ? 38f * scale : 0f;
            var gap = showNumber && (showBar || showLabel) ? 8f * scale : 0f;
            var labelHeight = showLabel ? 13f * scale : 0f;
            var labelWidth = showLabel ? (showBar ? barWidth : 90f * scale) : 0f;
            var labelGap = showLabel && showBar ? 4f * scale : 0f;
            var barHeight = showBar ? Mathf.Max(4f, 5f * scale) : 0f;
            var contentHeight = labelHeight + labelGap + barHeight;
            var barBlockWidth = Mathf.Max(barWidth, labelWidth) + gap + numberWidth;
            var totalWidth = iconSize + iconGap + barBlockWidth;
            var totalHeight = Mathf.Max(iconSize, Mathf.Max(contentHeight, 22f * scale));

            var x = Mathf.Clamp(position.x, 0f, Mathf.Max(0f, Screen.width - totalWidth));
            var y = Mathf.Clamp(position.y, 0f, Mathf.Max(0f, Screen.height - totalHeight));
            var bounds = new Rect(x, y, totalWidth, totalHeight);
            _holdBreathIndicatorBounds = bounds;

            var iconBoundsFull = new Rect(x, y + (totalHeight - iconSize) * 0.5f, iconSize, iconSize);
            DrawBreathFillIcon(iconBoundsFull, ratio, elementOpacity * color.a, color);

            var contentX = x + iconSize + iconGap;
            var contentY = y + (totalHeight - contentHeight) * 0.5f;

            _holdBreathLabelStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(9f * scale));
            _holdBreathValueStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(14f * scale));

            if (showLabel)
                DrawLabelWithShadow(
                    new Rect(contentX, contentY, labelWidth, labelHeight + 2f * scale),
                    GetHoldBreathLabel(),
                    _holdBreathLabelStyle,
                    WithAlpha(color, elementOpacity * 0.78f),
                    elementOpacity,
                    Mathf.Max(1f, scale));

            if (showBar)
            {
                var track = new Rect(contentX, contentY + labelHeight + labelGap, barWidth, barHeight);
                DrawSolid(track, WithAlpha(Color.black, elementOpacity * 0.50f));
                if (ratio > 0f)
                    DrawSolid(new Rect(track.x, track.y, track.width * ratio, track.height), WithAlpha(color, elementOpacity));

                for (var i = 1; i < 5; i++)
                {
                    var tickX = track.x + track.width * (i / 5f);
                    DrawSolid(new Rect(tickX, track.y, Mathf.Max(1f, 0.8f * scale), track.height), WithAlpha(Color.black, elementOpacity * 0.58f));
                }
            }

            var valueY = contentY + Mathf.Max(0f, (contentHeight - 22f * scale) * 0.5f);
            if (showNumber)
                DrawLabelWithShadow(
                    new Rect(contentX + Mathf.Max(barWidth, labelWidth) + gap, valueY, numberWidth, 22f * scale),
                    _cachedHoldBreathText,
                    _holdBreathValueStyle,
                    WithAlpha(color, elementOpacity),
                    elementOpacity,
                    Mathf.Max(1f, scale));

            if (!editing)
                return;

            DrawEditOutline(bounds, scale);
            DrawElementLabel(new Vector2(bounds.center.x, bounds.y - 9f * scale), GetHoldBreathLabel(), scale);
            HandlePlayerStatusElementDrag(
                bounds,
                DragTarget.PlayerStatusHoldBreath,
                Plugin.StatusHoldBreathX,
                Plugin.StatusHoldBreathY,
                Plugin.StatusHoldBreathScale,
                LocalizedCompactHudSetting("Show Hold Breath"));
        }

        private static string GetHoldBreathLabel()
        {
            var language = LocalizationManager.ActiveLanguageCode ?? string.Empty;
            if (!string.Equals(_cachedHoldBreathLabelLanguage, language, StringComparison.Ordinal))
            {
                _cachedHoldBreathLabelLanguage = language;
                _cachedHoldBreathLabel = LocalizationManager.GetUiText("hud.hold_breath.label", "BREATH");
            }
            return _cachedHoldBreathLabel;
        }

        private static void EnsureHoldBreathStyles()
        {
            if (_holdBreathLabelStyle == null)
            {
                _holdBreathLabelStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.UpperLeft,
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Overflow
                };
            }

            if (_holdBreathValueStyle == null)
            {
                _holdBreathValueStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleRight,
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Overflow
                };
            }
        }
    }
}
