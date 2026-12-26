using System.Collections.Generic;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static readonly GUILayoutOption[] SettingExpandWidthOptions =
            { GUILayout.ExpandWidth(true) };
        private static readonly GUILayoutOption[] SettingBetaBadgeOptions =
            { GUILayout.Width(50f), GUILayout.Height(22f) };
        private static readonly GUILayoutOption[] SettingAdvancedBadgeOptions =
            { GUILayout.Width(42f), GUILayout.Height(22f) };
        private static readonly GUILayoutOption[] F10ToggleLayoutOptions =
            { GUILayout.ExpandWidth(true), GUILayout.Height(SettingsUiTheme.Metrics.ControlHeight) };
        private static readonly GUILayoutOption[] F10SliderLayoutOptions =
            { GUILayout.ExpandWidth(true), GUILayout.Height(SettingsUiTheme.Metrics.SliderHeight) };
        private static readonly GUILayoutOption[] F10TextFieldLayoutOptions =
            { GUILayout.ExpandWidth(true), GUILayout.Height(SettingsUiTheme.Metrics.ControlHeight) };
        private static readonly GUILayoutOption[] F10NumericExpandedOptions =
            { GUILayout.ExpandWidth(true), GUILayout.Height(SettingsUiTheme.Metrics.NumericFieldHeight) };
        private static readonly GUILayoutOption[] F10NumericFixed76Options =
            { GUILayout.Width(76f), GUILayout.Height(SettingsUiTheme.Metrics.NumericFieldHeight) };

        private static GUILayoutOption[] _settingControlColumnOptions;
        private static float _settingControlColumnOptionsWidth = -1f;
        private static readonly Dictionary<Vector2, GUILayoutOption[]> CompactCardLayoutOptions =
            new Dictionary<Vector2, GUILayoutOption[]>(64);
        private static readonly Dictionary<Vector2, GUILayoutOption[]> NavigationFixedLayoutOptions =
            new Dictionary<Vector2, GUILayoutOption[]>(64);
        private static readonly Dictionary<Vector2, GUILayoutOption[]> NavigationMinimumLayoutOptions =
            new Dictionary<Vector2, GUILayoutOption[]>(64);

        private static GUILayoutOption[] GetSettingControlColumnOptions()
        {
            if (_settingControlColumnOptions == null ||
                _settingControlColumnOptionsWidth != _controlColumnWidth)
            {
                _settingControlColumnOptionsWidth = _controlColumnWidth;
                _settingControlColumnOptions = new[] { GUILayout.Width(_controlColumnWidth) };
            }
            return _settingControlColumnOptions;
        }

        private static GUILayoutOption[] GetCompactCardLayoutOptions(float width, float height)
        {
            var key = new Vector2(width, height);
            if (CompactCardLayoutOptions.TryGetValue(key, out var result))
                return result;
            if (CompactCardLayoutOptions.Count >= 128)
                CompactCardLayoutOptions.Clear();
            result = new[] { GUILayout.Width(width), GUILayout.Height(height) };
            CompactCardLayoutOptions[key] = result;
            return result;
        }

        private static GUILayoutOption[] GetNavigationLayoutOptions(float width, float height, bool fixedWidth)
        {
            var cache = fixedWidth ? NavigationFixedLayoutOptions : NavigationMinimumLayoutOptions;
            var key = new Vector2(width, height);
            if (cache.TryGetValue(key, out var options))
                return options;
            if (cache.Count >= 128)
                cache.Clear();
            options = fixedWidth
                ? new[] { GUILayout.Width(width), GUILayout.Height(height) }
                : new[] { GUILayout.MinWidth(width), GUILayout.Height(height) };
            cache[key] = options;
            return options;
        }

        private static GUILayoutOption[] GetNumericFieldLayoutOptions(float width, bool expandWidth)
        {
            if (expandWidth)
                return F10NumericExpandedOptions;
            if (width == 76f)
                return F10NumericFixed76Options;
            return new[] { GUILayout.Width(width), GUILayout.Height(SettingsUiTheme.Metrics.NumericFieldHeight) };
        }

        private static void ResetF10LayoutOptionCaches()
        {
            _compactCullingReady = false;
            _compactCullingEnabled = false;
            CompactCardLayoutOptions.Clear();
            NavigationFixedLayoutOptions.Clear();
            NavigationMinimumLayoutOptions.Clear();
            _settingControlColumnOptions = null;
            _settingControlColumnOptionsWidth = -1f;
        }
    }
}
