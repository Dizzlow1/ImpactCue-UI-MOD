using System;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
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

        private static void DrawModifiedSettingMarker(ConfigEntryBase entry, bool compact)
        {
            if (!IsSettingModified(entry))
                return;

            var width = compact ? 18f : 20f;
            var height = compact ? 22f : 24f;
            var rect = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            var dotSize = 7f;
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
            var tooltip = GUI.tooltip;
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
                style.wordWrap = false;
                style.padding = ModifiedTooltipZeroPadding;
                style.normal.textColor = new Color(0.88f, 0.90f, 0.94f, 0.98f);

                var metricsChanged = !ReferenceEquals(_modifiedTooltipCachedFont, style.font) ||
                                     _modifiedTooltipCachedFontSize != style.fontSize;
                if (!string.Equals(_modifiedTooltipCachedSource, tooltip, StringComparison.Ordinal) || metricsChanged)
                {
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
                        var lines = _modifiedTooltipCachedText.Split('\n');
                        var measuredWidth = 0f;
                        for (var i = 0; i < lines.Length; i++)
                        {
                            ModifiedTooltipMeasureContent.text = lines[i];
                            measuredWidth = Mathf.Max(measuredWidth, style.CalcSize(ModifiedTooltipMeasureContent).x);
                        }
                        _modifiedTooltipCachedWidth = Mathf.Clamp(measuredWidth + 24f, 150f, 310f);
                        _modifiedTooltipCachedHeight = lines.Length * 18f + 18f;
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
