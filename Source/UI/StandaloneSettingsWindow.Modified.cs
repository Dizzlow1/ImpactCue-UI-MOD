using System;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static readonly GUIContent HintContent = new GUIContent();
        private static string _hintText;
        private static string _hoveredHint;
        private static float _hintSince;
        private static float _tooltipWidthLimit;

        private static void SettingHint(string description)
        {
            if (Event.current.type != EventType.Repaint || !GUI.enabled || string.IsNullOrWhiteSpace(description)) return;
            var rect = GUILayoutUtility.GetLastRect();
            if (rect.Contains(Event.current.mousePosition)) DrawSettingHint(rect, description);
        }

        private static void DrawSettingHint(Rect rect, string description)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (_hintText != description)
            {
                _hintText = description;
                HintContent.tooltip = ModifiedTooltipPrefix + description;
            }
            GUI.Label(rect, HintContent, GUIStyle.none);
        }

        private const string ModifiedTooltipPrefix = "ImpactCueModified|";
        private static readonly GUIContent ModifiedMarkerTooltipContent = new GUIContent();
        private static readonly GUIContent ModifiedTooltipMeasureContent = new GUIContent();
        private static readonly RectOffset ModifiedTooltipZeroPadding = new RectOffset(0, 0, 0, 0);
        private static string _modifiedTooltipCachedSource = string.Empty;
        private static string _modifiedTooltipCachedText = string.Empty;
        private static float _modifiedTooltipCachedWidth;
        private static float _modifiedTooltipCachedHeight;
        private static Font _modifiedTooltipCachedFont;
        private static int _modifiedTooltipCachedFontSize = -1;

        private static bool IsSettingModified(ConfigEntryBase entry)
        {
            if (entry == null)
                return false;

            return !AreSettingValuesEquivalent(entry.BoxedValue, entry.DefaultValue, entry.SettingType);
        }

        private static bool AreSettingValuesEquivalent(object current, object defaultValue, Type settingType)
        {
            if (ReferenceEquals(current, defaultValue))
                return true;
            if (current == null || defaultValue == null)
                return false;

            if (settingType == typeof(float) && current is float currentFloat && defaultValue is float defaultFloat)
                return Mathf.Approximately(currentFloat, defaultFloat);

            if (settingType == typeof(double) && current is double currentDouble && defaultValue is double defaultDouble)
                return Math.Abs(currentDouble - defaultDouble) <= 0.000001d;

            if (settingType == typeof(Color) && current is Color currentColor && defaultValue is Color defaultColor)
            {
                return Mathf.Approximately(currentColor.r, defaultColor.r) &&
                       Mathf.Approximately(currentColor.g, defaultColor.g) &&
                       Mathf.Approximately(currentColor.b, defaultColor.b) &&
                       Mathf.Approximately(currentColor.a, defaultColor.a);
            }

            return current.Equals(defaultValue);
        }

        private static void DrawModifiedSettingMarker(ConfigEntryBase entry, bool compact, bool reserve = false)
        {
            var width = compact ? 16f : 18f;
            var modified = IsSettingModified(entry);
            if (!modified && !reserve) return;

            const float height = 30f;
            var rect = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            if (!modified) return;
            var dotSize = 6f;
            var dotRect = new Rect(
                Mathf.Round(rect.center.x - dotSize * 0.5f),
                Mathf.Round(rect.center.y - dotSize * 0.5f),
                dotSize,
                dotSize);

            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                var accent = GetInterfaceAccentColor(0.90f);
                DrawRoundedFillApprox(dotRect, accent, dotSize * 0.5f);
            }

            var tooltip = BuildModifiedSettingTooltip(entry);
            ModifiedMarkerTooltipContent.text = string.Empty;
            ModifiedMarkerTooltipContent.tooltip = ModifiedTooltipPrefix + tooltip;
            GUI.Label(rect, ModifiedMarkerTooltipContent, GUIStyle.none);
        }

        private static string BuildModifiedSettingTooltip(ConfigEntryBase entry)
        {
            var modified = LocalizationManager.GetUiText("settings.modified", "Modified");
            var defaultLabel = LocalizationManager.GetUiText("settings.context.default_value", "Default");
            var currentLabel = LocalizationManager.GetUiText("settings.current_value", "Current");
            var defaultValue = TruncateSettingContextValue(GetEntryDefaultDisplayValue(entry), 34);
            var currentValue = TruncateSettingContextValue(GetEntryDisplayValue(entry), 34);
            return modified + "\n" + defaultLabel + ": " + defaultValue + "\n" + currentLabel + ": " + currentValue;
        }

        private static void DrawModifiedTooltipOverlay(Rect fullRect)
        {
            if (Event.current.type != EventType.Repaint) return;
            var tooltip = GUI.tooltip;
            var hint = !string.IsNullOrEmpty(tooltip) && tooltip == HintContent.tooltip;
            if (!hint) _hoveredHint = null;
            else
            {
                if (_hoveredHint != tooltip)
                {
                    _hoveredHint = tooltip;
                    _hintSince = Time.realtimeSinceStartup;
                }
                if (Time.realtimeSinceStartup - _hintSince < .34f) return;
            }
            if (string.IsNullOrEmpty(tooltip) || !tooltip.StartsWith(ModifiedTooltipPrefix, StringComparison.Ordinal))
                return;

            var style = _smallStyle;
            var previousAlignment = style.alignment;
            var previousWordWrap = style.wordWrap;
            var previousPadding = style.padding;
            var previousColor = style.normal.textColor;
            try
            {
                style.alignment = TextAnchor.UpperLeft;
                style.wordWrap = true;
                style.padding = ModifiedTooltipZeroPadding;
                style.normal.textColor = new Color(0.88f, 0.90f, 0.94f, 0.98f);

                var widthLimit = Mathf.Min(fullRect.width - 16f, hint ? 384f : 310f);
                var metricsChanged = _tooltipWidthLimit != widthLimit || !ReferenceEquals(_modifiedTooltipCachedFont, style.font) ||
                                     _modifiedTooltipCachedFontSize != style.fontSize;
                if (!string.Equals(_modifiedTooltipCachedSource, tooltip, StringComparison.Ordinal) || metricsChanged)
                {
                    _tooltipWidthLimit = widthLimit;
                    _modifiedTooltipCachedSource = tooltip;
                    _modifiedTooltipCachedText = tooltip.Substring(ModifiedTooltipPrefix.Length);
                    _modifiedTooltipCachedFont = style.font;
                    _modifiedTooltipCachedFontSize = style.fontSize;
                    if (string.IsNullOrWhiteSpace(_modifiedTooltipCachedText))
                    {
                        _modifiedTooltipCachedWidth = 0f;
                        _modifiedTooltipCachedHeight = 0f;
                    }
                    else
                    {
                        ModifiedTooltipMeasureContent.text = _modifiedTooltipCachedText;
                        var measuredWidth = style.CalcSize(ModifiedTooltipMeasureContent).x;
                        _modifiedTooltipCachedWidth = Mathf.Clamp(measuredWidth + 26f, 56f, widthLimit);
                        _modifiedTooltipCachedHeight = Mathf.Ceil(style.CalcHeight(ModifiedTooltipMeasureContent, _modifiedTooltipCachedWidth - 24f)) + 18f;
                    }
                }

                var text = _modifiedTooltipCachedText;
                if (string.IsNullOrWhiteSpace(text))
                    return;

                var width = _modifiedTooltipCachedWidth;
                var height = _modifiedTooltipCachedHeight;
                var mouse = Event.current != null ? Event.current.mousePosition : Vector2.zero;
                var x = mouse.x + 16f;
                var y = mouse.y + 18f;
                if (x + width > fullRect.width - 8f)
                    x = Mathf.Max(8f, mouse.x - width - 16f);
                if (y + height > fullRect.height - 8f)
                    y = Mathf.Max(8f, mouse.y - height - 16f);

                var rect = new Rect(x, y, width, height);
                DrawRoundedPanelApprox(
                    rect,
                    new Color(0.026f, 0.030f, 0.038f, 0.995f),
                    new Color(1f, 1f, 1f, 0.09f),
                    7f);
                GUI.Label(new Rect(rect.x + 12f, rect.y + 9f, rect.width - 24f, rect.height - 18f), text, style);
            }
            finally
            {
                style.alignment = previousAlignment;
                style.wordWrap = previousWordWrap;
                style.padding = previousPadding;
                style.normal.textColor = previousColor;
            }
        }
    }
}
