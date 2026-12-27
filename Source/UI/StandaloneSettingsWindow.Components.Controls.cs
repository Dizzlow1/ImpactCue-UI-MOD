using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static readonly GUIContent SliderDefaultTooltipContent = new GUIContent();
        private static void DrawValueControl(ConfigEntryBase entry)
        {
            var type = entry.SettingType;
            if (type == typeof(bool))
            {
                DrawBool(entry);
                return;
            }
            if (type == typeof(float))
            {
                DrawFloat(entry);
                return;
            }
            if (type == typeof(int))
            {
                DrawInt(entry);
                return;
            }
            if (type == typeof(Color))
            {
                DrawColor(entry);
                return;
            }
            if (type == typeof(KeyCode))
            {
                DrawKeyCode(entry);
                return;
            }
            if (type != null && type.IsEnum)
            {
                DrawEnum(entry, type);
                return;
            }
            if (type == typeof(string))
            {
                DrawString(entry);
                return;
            }

            GUILayout.Label(entry.BoxedValue != null ? entry.BoxedValue.ToString() : "<null>", _valueLabelStyle);
        }

        private static void DrawBool(ConfigEntryBase entry)
        {
            var row = GUILayoutUtility.GetRect(96f, SettingsUiTheme.Metrics.ControlHeight, F10ToggleLayoutOptions);
            DrawToggleAt(entry, row, false);
        }

        private static void DrawToggleAt(ConfigEntryBase entry, Rect row, bool wholeRow)
        {
            var value = entry.BoxedValue is bool b && b;
            var toggleRect = new Rect(
                row.xMax - SettingsUiTheme.Metrics.ToggleWidth - 2f,
                row.center.y - SettingsUiTheme.Metrics.ToggleHeight * 0.5f,
                SettingsUiTheme.Metrics.ToggleWidth,
                SettingsUiTheme.Metrics.ToggleHeight);
            var key = GetEntryAnimationKey(ToggleAnimationKeyCache, entry, "toggle:");
            var currentEvent = Event.current;
            var target = wholeRow ? row :
                new Rect(row.xMax - 42f, row.y, 42f, row.height);
            var hovered = GUI.enabled && currentEvent != null && target.Contains(currentEvent.mousePosition);
            var anim = GetAnimatedButtonValue(
                ButtonSelectionAnimations,
                key,
                value ? 1f : 0f,
                SettingsUiTheme.Motion.Toggle);
            var hover = GetAnimatedButtonValue(
                ButtonHoverAnimations,
                key,
                hovered ? 1f : 0f,
                SettingsUiTheme.Motion.HoverFast);

            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                DrawSwitchTrack(toggleRect, anim, hover, GetInterfaceAccentColor());
            }

            if (GUI.Button(target, GUIContent.none, GUIStyle.none))
                entry.BoxedValue = !value;
        }

        private static void DrawSwitchTrack(Rect track, float progress, float hover, Color on)
        {
            var t = Mathf.SmoothStep(0f, 1f, progress);
            var fill = Color.Lerp(SettingsUiTheme.Colors.ToggleOff, on, t);
            var knob = Color.Lerp(SettingsUiTheme.Colors.ToggleKnobOff, SettingsUiTheme.Colors.ToggleKnobOn, t);
            fill = Color.Lerp(fill, Color.white, hover * .065f);
            if (!GUI.enabled)
            {
                fill = Color.Lerp(fill, SettingsUiTheme.Colors.SurfacePressed, .38f);
                knob.a = .65f;
            }

            const float size = SettingsUiTheme.Metrics.ToggleKnobSize;
            var pad = (track.height - size) * .5f;
            var x = Mathf.Lerp(track.x + pad, track.xMax - size - pad, t);
            var thumb = new Rect(x, track.y + pad, size, size);
            GUI.DrawTexture(track, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, fill, 0f, track.height * .5f);
            GUI.DrawTexture(thumb, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 1f, knob, 0f, size * .5f);
        }

        private static void EnsureControlImageTextures()
        {
            if (_controlImageLoadAttempted)
                return;

            _controlImageLoadAttempted = true;
            _actionMoreIconTexture = ImpactGui.LoadEmbeddedRgba("ImpactCue.Settings.Controls.ActionMore.rgba", "ImpactCue More Icon");
            _actionPlayIconTexture = ImpactGui.LoadEmbeddedRgba("ImpactCue.Settings.Controls.ActionPlay.rgba", "ImpactCue Play Icon");
            _actionSearchIconTexture = ImpactGui.LoadEmbeddedRgba("ImpactCue.Settings.Controls.ActionSearch.rgba", "ImpactCue Search Icon");
        }

        private static void DrawTintedImage(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null)
                return;

            var previous = GUI.color;
            try
            {
                GUI.color = color;
                GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        private static void DrawTintedImageFlippedY(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null)
                return;

            var previous = GUI.color;
            try
            {
                GUI.color = color;
                GUI.DrawTextureWithTexCoords(rect, texture, new Rect(0f, 1f, 1f, -1f), true);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        private static void ReleaseControlImageResources()
        {
            var textures = new[]
            {
                _actionMoreIconTexture,
                _actionPlayIconTexture,
                _actionSearchIconTexture
            };

            foreach (var texture in textures)
            {
                if (texture == null)
                    continue;
                try { UnityEngine.Object.Destroy(texture); } catch { }
            }

            _actionMoreIconTexture = null;
            _actionPlayIconTexture = null;
            _actionSearchIconTexture = null;
            _controlImageLoadAttempted = false;
        }

        private static float DrawCleanRangeSlider(ConfigEntryBase entry, float value, float min, float max)
        {
            var rect = GUILayoutUtility.GetRect(
                84f,
                SettingsUiTheme.Metrics.SliderHeight,
                F10SliderLayoutOptions);
            return DrawRangeAt(rect, entry, value, min, max);
        }

        private static float DrawRangeAt(Rect rect, ConfigEntryBase entry, float value, float min, float max, bool showDefault = true)
        {
            var inputRect = new Rect(rect.x, rect.y + 2f, rect.width, rect.height - 4f);
            var currentEvent = Event.current;
            if (GUI.enabled &&
                entry != null &&
                _activeSliderConfigEntry == null &&
                currentEvent != null &&
                currentEvent.type == EventType.MouseDown &&
                currentEvent.button == 0 &&
                inputRect.Contains(currentEvent.mousePosition))
            {
                if (_activeNumericEditEntry != null)
                {
                    var sameEntry = ReferenceEquals(_activeNumericEditEntry, entry);
                    CommitActiveNumericEdit();
                    GUI.FocusControl(null);
                    if (sameEntry)
                    {
                        if (entry.SettingType == typeof(float) && entry.BoxedValue is float committedFloat)
                            value = committedFloat;
                        else if (entry.SettingType == typeof(int) && entry.BoxedValue is int committedInt)
                            value = committedInt;
                    }
                }

                Plugin.BeginConfigWriteBatch();
                _activeSliderConfigEntry = entry;
            }

            var newValue = GUI.HorizontalSlider(inputRect, value, min, max, _cleanSliderStyle, _cleanSliderThumbStyle);
            var track = new Rect(rect.x + 2f, rect.center.y - 3f, Mathf.Max(10f, rect.width - 4f), 6f);
            var t = Mathf.Abs(max - min) > 0.00001f ? Mathf.Clamp01((newValue - min) / (max - min)) : 0f;
            var defaultValue = min;
            var hasDefault = showDefault && TryGetSliderDefaultValue(entry, min, max, out defaultValue);
            var defaultT = hasDefault && Mathf.Abs(max - min) > 0.00001f
                ? Mathf.Clamp01((defaultValue - min) / (max - min))
                : 0f;

            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                var baseColor = SettingsUiTheme.Colors.SliderTrack;
                var accent = GetInterfaceAccentColor(0.98f);

                DrawRoundedFillApprox(track, baseColor, 3f);

                if (t > 0.001f)
                {
                    var fill = new Rect(track.x, track.y, Mathf.Max(2f, track.width * t), track.height);
                    DrawRoundedFillApprox(fill, accent, 3f);
                }

                if (hasDefault)
                {
                    var defaultX = Mathf.Lerp(track.x, track.xMax, defaultT);
                    var defaultMarker = new Rect(Mathf.Round(defaultX - 2f), track.center.y - 2f, 4f, 4f);
                    DrawRoundedFillApprox(defaultMarker, new Color(0.92f, 0.94f, 0.98f, 0.52f), 1f);
                }

                var active = ReferenceEquals(_activeSliderConfigEntry, entry);
                var thumbSize = active ? 18f : GUI.enabled && rect.Contains(Event.current.mousePosition) ? 16f : 14f;
                var thumbX = Mathf.Lerp(track.x, track.xMax, t) - thumbSize * 0.5f;
                thumbX = Mathf.Clamp(thumbX, track.x - 1f, track.xMax - thumbSize + 1f);
                var thumbRect = new Rect(thumbX, rect.center.y - thumbSize * 0.5f, thumbSize, thumbSize);
                DrawRoundedPanelApprox(
                    thumbRect,
                    SettingsUiTheme.Colors.SliderThumb,
                    new Color(0f, 0f, 0f, 0.42f),
                    thumbSize * 0.5f);
            }

            if (hasDefault)
            {
                var defaultX = Mathf.Lerp(track.x, track.xMax, defaultT);
                var hoverRect = new Rect(defaultX - 7f, rect.y, 14f, rect.height);
                if (!GUI.enabled || !hoverRect.Contains(currentEvent.mousePosition) || currentEvent.type != EventType.Repaint) return newValue;
                var defaultLabel = LocalizationManager.GetUiText("settings.context.default_value", "Default");
                var defaultText = TruncateSettingContextValue(GetEntryDefaultDisplayValue(entry), 22);
                SliderDefaultTooltipContent.text = string.Empty;
                SliderDefaultTooltipContent.tooltip = ModifiedTooltipPrefix + defaultLabel + ": " + defaultText;
                GUI.Label(hoverRect, SliderDefaultTooltipContent, GUIStyle.none);
            }

            return newValue;
        }

        private static bool TryGetSliderDefaultValue(ConfigEntryBase entry, float min, float max, out float value)
        {
            value = 0f;
            if (entry == null || entry.DefaultValue == null)
                return false;

            if (entry.DefaultValue is float floatValue)
                value = floatValue;
            else if (entry.DefaultValue is int intValue)
                value = intValue;
            else
                return false;

            return value >= Mathf.Min(min, max) - 0.00001f &&
                   value <= Mathf.Max(min, max) + 0.00001f;
        }

        private static void DrawFloat(ConfigEntryBase entry)
        {
            var value = entry.BoxedValue is float f ? f : 0f;
            if (TryGetRange(entry, out var min, out var max))
            {
                var newValue = value;
                GUILayout.BeginHorizontal();
                try
                {
                    newValue = DrawCleanRangeSlider(entry, value, min, max);
                    GUILayout.Space(8f);
                    newValue = DrawFloatNumericField(entry, newValue, 76f);
                }
                finally
                {
                    GUILayout.EndHorizontal();
                }

                if (Mathf.Abs(newValue - value) > 0.00001f)
                    entry.BoxedValue = newValue;
                FinishSliderConfigBatchIfNeeded(entry);
                return;
            }

            DrawFloatNumericField(entry, value, 0f, true);
        }

        private static void DrawInt(ConfigEntryBase entry)
        {
            var value = entry.BoxedValue is int i ? i : 0;
            if (TryGetRange(entry, out var minFloat, out var maxFloat))
            {
                var min = Mathf.RoundToInt(minFloat);
                var max = Mathf.RoundToInt(maxFloat);

                var newValue = value;
                GUILayout.BeginHorizontal();
                try
                {
                    newValue = Mathf.RoundToInt(DrawCleanRangeSlider(entry, value, min, max));
                    GUILayout.Space(8f);
                    newValue = DrawIntNumericField(entry, newValue, 76f);
                }
                finally
                {
                    GUILayout.EndHorizontal();
                }

                if (newValue != value)
                    entry.BoxedValue = newValue;
                FinishSliderConfigBatchIfNeeded(entry);
                return;
            }

            DrawIntNumericField(entry, value, 0f, true);
        }

        private static bool TryParseFloat(string value, out float result)
        {
            if (float.TryParse(
                value,
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out result))
                return true;

            return float.TryParse(
                value,
                NumberStyles.Float,
                CultureInfo.CurrentCulture,
                out result);
        }

        private static string GetNumericEditKey(ConfigEntryBase entry)
        {
            if (entry == null)
                return "unknown";

            if (NumericEditKeyCache.TryGetValue(entry, out var cached))
                return cached;

            cached = (entry.Definition.Section ?? string.Empty) + "|" +
                     (entry.Definition.Key ?? string.Empty);
            NumericEditKeyCache[entry] = cached;
            return cached;
        }

        private static object[] GetSelectableEnumValues(Type enumType)
        {
            if (enumType == typeof(KillFeedAnimationPreset))
            {
                return new object[]
                {
                    KillFeedAnimationPreset.None,
                    KillFeedAnimationPreset.Slide,
                    KillFeedAnimationPreset.Typewriter,
                    KillFeedAnimationPreset.PulseKeys,
                    KillFeedAnimationPreset.WordRelay,
                    KillFeedAnimationPreset.CaretTrack,
                    KillFeedAnimationPreset.QuickRewrite,
                    KillFeedAnimationPreset.SlideType,
                    KillFeedAnimationPreset.KeyboardBurst,
                    KillFeedAnimationPreset.ProjectileType,
                    KillFeedAnimationPreset.ScrambleResolve,
                    KillFeedAnimationPreset.ImpactStamp
                };
            }

            var valuesArray = Enum.GetValues(enumType);
            if (valuesArray == null || valuesArray.Length == 0)
                return Array.Empty<object>();

            var values = new object[valuesArray.Length];
            for (var i = 0; i < valuesArray.Length; i++)
                values[i] = valuesArray.GetValue(i);
            return values;
        }

        private static void DrawEnum(ConfigEntryBase entry, Type enumType)
        {
            if (!EnumValuesCache.TryGetValue(enumType, out var values))
            {
                values = GetSelectableEnumValues(enumType);
                if (values == null || values.Length == 0)
                    return;
                EnumValuesCache[enumType] = values;
            }

            if (ReferenceEquals(entry, Plugin.CrosshairPresetEntry))
            {
                DrawCrosshairPresetButton(entry, values);
                return;
            }

            DrawSelectionPopupButton(entry, values, EnumSelectionFormatter);
        }

        private static string FormatEnumSelectionValue(ConfigEntryBase entry, object candidate)
        {
            return FormatEnumDisplayValue(candidate);
        }

        private static string FormatEnumDisplayValue(object value)
        {
            if (value == null)
                return string.Empty;

            if (value is CrosshairPreset)
                return CrosshairAssets.GetDisplayName((CrosshairPreset)value);

            if (value is KillEffectPreset)
            {
                switch ((KillEffectPreset)value)
                {
                    case KillEffectPreset.CleanPulse: return "Clean Pulse";
                    case KillEffectPreset.CrossSnap: return "Cross Snap";
                    case KillEffectPreset.RadialBurst: return "Radial Burst";
                    case KillEffectPreset.DiamondBurst: return "Diamond Burst";
                    case KillEffectPreset.StarBurst: return "Star Burst";
                }
            }

            if (value is KillFeedAnimationPreset)
            {
                switch ((KillFeedAnimationPreset)value)
                {
                    case KillFeedAnimationPreset.None: return LocalizationManager.GetUiText("settings.context.default_value", "Default");
                    case KillFeedAnimationPreset.Slide: return "Slide Left";
                    case KillFeedAnimationPreset.SlidePulse: return "Slide Pulse";
                    case KillFeedAnimationPreset.ReverseSlide: return "Reverse Slide";
                    case KillFeedAnimationPreset.Typewriter: return "Typewriter";
                    case KillFeedAnimationPreset.PulseKeys: return "Pulse Keys";
                    case KillFeedAnimationPreset.WordRelay: return "Word Relay";
                    case KillFeedAnimationPreset.CaretTrack: return "Caret Track";
                    case KillFeedAnimationPreset.QuickRewrite: return "Quick Rewrite";
                    case KillFeedAnimationPreset.SlideType: return "Slide + Type";
                    case KillFeedAnimationPreset.DigitalScan: return "Digital Scan";
                    case KillFeedAnimationPreset.SegmentPop: return "Segment Pop";
                    case KillFeedAnimationPreset.MechanicalTick: return "Mechanical Tick";
                    case KillFeedAnimationPreset.KeyboardBurst: return "Keyboard Burst";
                    case KillFeedAnimationPreset.ProjectileType: return "Projectile Type";
                    case KillFeedAnimationPreset.ScrambleResolve: return "Scramble Resolve";
                    case KillFeedAnimationPreset.DirectionalSplit: return "Directional Split";
                    case KillFeedAnimationPreset.CharacterCascade: return "Character Cascade";
                    case KillFeedAnimationPreset.ImpactStamp: return "Impact Stamp";
                }
            }

            if (value is KillFeedRowStackAnimation)
            {
                switch ((KillFeedRowStackAnimation)value)
                {
                    case KillFeedRowStackAnimation.Off: return LocalizationManager.GetUiText("settings.value.off", "Off");
                    case KillFeedRowStackAnimation.StackPush: return "Stack Push";
                    case KillFeedRowStackAnimation.SmoothPush: return "Smooth Push";
                    case KillFeedRowStackAnimation.SnapPush: return "Snap Push";
                }
            }

            if (value is WeaponIconPlacement)
            {
                switch ((WeaponIconPlacement)value)
                {
                    case WeaponIconPlacement.BeforeWeaponName: return "Before Weapon Name";
                    case WeaponIconPlacement.AfterWeaponName: return "After Weapon Name";
                }
            }

            if (value is CompactHudPreset)
            {
                switch ((CompactHudPreset)value)
                {
                    case CompactHudPreset.Default: return LocalizationManager.GetUiText("enum.compact_hud.default", "Default");
                    case CompactHudPreset.TacticalGlass: return LocalizationManager.GetUiText("enum.compact_hud.tactical_glass", "Tactical Glass");
                    case CompactHudPreset.CombatStrip: return LocalizationManager.GetUiText("enum.compact_hud.combat_strip", "Combat Strip");
                }
            }

            return value.ToString();
        }

        private static void DrawString(ConfigEntryBase entry)
        {
            if (TryGetAcceptableList(entry, out var values) && values.Length > 0)
            {
                DrawSelectionPopupButton(entry, values, StringSelectionFormatter);
                return;
            }

            DrawSerializedText(entry);
        }

        private static string FormatStringSelectionDisplay(ConfigEntryBase entry, object candidate)
        {
            var value = candidate != null ? candidate.ToString() : string.Empty;
            if (IsCustomFactionIconFileEntry(entry) && string.IsNullOrEmpty(value))
                return LocalizationManager.GetUiText("settings.context.default_value", "Default");

            if (ReferenceEquals(entry, Plugin.AmmoCounterMode))
            {
                if (string.Equals(value, "Carried Ammo", StringComparison.Ordinal))
                    return LocalizationManager.GetUiText("ammo_counter.mode.carried", "Carried Ammo");
                if (string.Equals(value, "Magazine Capacity", StringComparison.Ordinal))
                    return LocalizationManager.GetUiText("ammo_counter.mode.magazine", "Magazine Capacity");
            }

            if (ReferenceEquals(entry, Plugin.InterfaceLanguage))
            {
                switch (value)
                {
                    case "Auto": return "Auto";
                    case "cs": return "Čeština";
                    case "de": return "Deutsch";
                    case "en": return "English";
                    case "es": return "Español";
                    case "fr": return "Français";
                    case "it": return "Italiano";
                    case "ja": return "日本語";
                    case "ko": return "한국어";
                    case "pl": return "Polski";
                    case "pt-BR": return "Português (Brasil)";
                    case "ru": return "Русский";
                    case "tr": return "Türkçe";
                    case "uk": return "Українська";
                    case "zh-CN": return "简体中文";
                    case "zh-TW": return "繁體中文";
                }
            }

            return value;
        }

        private static void DrawSerializedText(ConfigEntryBase entry)
        {
            var current = entry.GetSerializedValue() ?? string.Empty;
            var next = GUILayout.TextField(current, _textFieldStyle, F10TextFieldLayoutOptions);
            if (string.Equals(current, next, StringComparison.Ordinal))
                return;

            try { entry.SetSerializedValue(next); }
            catch { }
        }

        private static void DrawKeyCode(ConfigEntryBase entry)
        {
            var capturing = ReferenceEquals(_keyCaptureEntry, entry);
            var current = entry.BoxedValue != null ? entry.BoxedValue.ToString() : LocalizationManager.GetUiText("settings.value.none", "None");
            var label = capturing ? LocalizationManager.GetUiText("settings.key_capture.prompt", "Press key…") : current;
            var style = capturing ? _selectedValueButtonStyle : _buttonStyle;

            if (GUILayout.Button(label, style, F10TextFieldLayoutOptions))
            {
                if (capturing)
                {
                    _keyCaptureEntry = null;
                    _keyCaptureScreenRectValid = false;
                    _keyCapturePaintFrame = -1;
                }
                else
                {
                    GUI.FocusControl(null);
                    GUIUtility.keyboardControl = 0;
                    _keyCaptureEntry = entry;
                    _keyCaptureScreenRectValid = false;
                    _keyCapturePaintFrame = -1;
                }
            }

            if (capturing)
            {
                if (Event.current == null || Event.current.type == EventType.Repaint)
                {
                    _keyCaptureScreenRect = GUIUtility.GUIToScreenRect(GUILayoutUtility.GetLastRect());
                    _keyCaptureScreenRectValid = true;
                    _keyCapturePaintFrame = Time.frameCount;
                }
                GUILayout.Label(LocalizationManager.GetUiText("settings.key_capture.waiting", "Press any key. ESC cancels."), _descriptionStyle);
            }
        }

        private static void DrawColor(ConfigEntryBase entry)
        {
            DrawCompactColorControl(entry);
        }
    }
}
