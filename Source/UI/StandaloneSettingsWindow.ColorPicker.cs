using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private const float ColorPickerWidth = 296f;
        private const float ColorPickerHeight = 444f;
        private const int ColorWheelTextureSize = 512;
        private const int PickerGradientTextureWidth = 256;

        private static readonly Dictionary<string, string> ColorHexEditBuffers =
            new Dictionary<string, string>(StringComparer.Ordinal);

        private static ConfigEntryBase _activeColorEntry;
        private static Rect _colorPickerRect;
        private static bool _colorPickerRectInitialized;
        private static float _pickerHue;
        private static float _pickerSaturation;
        private static float _pickerValue;
        private static float _pickerAlpha = 1f;
        private static string _colorPickerHexBuffer = "#FFFFFFFF";
        private static Texture2D _colorWheelTexture;
        private static Texture2D _colorPickerRingTexture;
        private static Texture2D _colorPickerCopyTexture;
        private static Texture2D _sliderThumbTexture;
        private static Texture2D _valueGradientTexture;
        private static Texture2D _alphaGradientTexture;
        private static GUIStyle _colorPickerNumericFieldStyle;
        private static GUIStyle _colorPickerHexFieldStyle;
        private static GUIStyle _colorPickerMiniLabelStyle;
        private static readonly GUIContent ColorPickerTooltipContent = new GUIContent();
        private static bool _copyTextureLoadAttempted;
        private static bool _sliderThumbTextureLoadAttempted;
        private static bool _pickerGradientsDirty = true;
        private static readonly Color32[] ValueGradientPixels = new Color32[PickerGradientTextureWidth];
        private static readonly Color32[] AlphaGradientPixels = new Color32[PickerGradientTextureWidth];
        private static readonly Color[] PresetPaletteColors =
        {
            new Color32(255, 255, 255, 255),
            new Color32(255, 142, 50, 255),
            new Color32(255, 77, 90, 255),
            new Color32(70, 217, 255, 255),
            new Color32(87, 227, 137, 255)
        };

        private static readonly string[] PresetPaletteKeys =
        {
            "white",
            "orange",
            "red",
            "cyan",
            "green"
        };

        private static readonly string[] PresetPaletteFallbackLabels =
        {
            "White",
            "Orange",
            "Red",
            "Cyan",
            "Green"
        };

        private static ColorPickerPanelMode _colorPickerPanelMode = ColorPickerPanelMode.Hex;
        private static string[] _colorPickerChannelBuffers = new string[4];
        private static readonly string[] ColorPickerChannelControlNames =
        {
            "ImpactCueColorChannel:0",
            "ImpactCueColorChannel:1",
            "ImpactCueColorChannel:2",
            "ImpactCueColorChannel:3"
        };
        private static readonly ColorPickerPanelMode[] ColorPickerTabModes =
        {
            ColorPickerPanelMode.Hex,
            ColorPickerPanelMode.Rgb,
            ColorPickerPanelMode.Hsv,
            ColorPickerPanelMode.Hsl
        };
        private static readonly string[] ColorPickerTabLabels = { "HEX", "RGB", "HSV", "HSL" };

        private enum ColorPickerPanelMode
        {
            Hex,
            Rgb,
            Hsv,
            Hsl
        }

        private static bool HasOpenColorPicker => _activeColorEntry != null;

        private static void DrawCompactColorControl(ConfigEntryBase entry)
        {
            if (entry == null)
                return;

            var rect = GUILayoutUtility.GetRect(150f, 32f, GUILayout.ExpandWidth(true), GUILayout.Height(32f));
            DrawColorFieldAt(rect, entry);
        }

        private static void DrawColorFieldAt(Rect rect, ConfigEntryBase entry)
        {
            var color = entry.BoxedValue is Color c ? c : Color.white;
            var e = Event.current;
            var hovered = e != null && rect.Contains(e.mousePosition);

            DrawRoundedPanelApprox(
                rect,
                new Color(0.030f, 0.035f, 0.044f, hovered ? 0.98f : 0.94f),
                new Color(1f, 1f, 1f, hovered ? 0.10f : 0.055f),
                7f);

            var swatchRect = new Rect(rect.x + 5f, rect.y + 5f, 42f, rect.height - 10f);
            DrawCheckerboard(swatchRect, 6f, 0.15f, 0.23f);
            DrawSolidRect(new Rect(swatchRect.x + 1f, swatchRect.y + 1f, swatchRect.width - 2f, swatchRect.height - 2f), color);
            DrawRectOutline(swatchRect, new Color(1f, 1f, 1f, 0.12f), 1f);

            var style = _smallStyle;
            var oldAlign = style.alignment;
            var oldColor = style.normal.textColor;
            try
            {
                style.alignment = TextAnchor.MiddleLeft;
                style.normal.textColor = hovered
                    ? Color.white
                    : new Color(0.76f, 0.80f, 0.86f, 0.96f);
                GUI.Label(new Rect(rect.x + 57f, rect.y, rect.width - 68f, rect.height), FormatColorHex(color), style);
            }
            finally
            {
                style.alignment = oldAlign;
                style.normal.textColor = oldColor;
            }

            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                OpenColorPicker(entry, rect);
        }

        private static void OpenColorPicker(ConfigEntryBase entry, Rect anchorRect)
        {
            if (entry == null)
                return;

            CloseSettingContextMenu();
            CloseSelectionPopup();
            GUI.FocusControl(null);
            GUIUtility.keyboardControl = 0;
            _activeColorEntry = entry;
            var color = entry.BoxedValue is Color c ? c : Color.white;
            Color.RGBToHSV(color, out _pickerHue, out _pickerSaturation, out _pickerValue);
            _pickerAlpha = Mathf.Clamp01(color.a);
            _colorPickerHexBuffer = FormatColorHex(color);
            _colorPickerPanelMode = ColorPickerPanelMode.Hex;
            _pickerGradientsDirty = true;
            SyncColorPickerChannelBuffers();

            var anchorScreen = GUIUtility.GUIToScreenPoint(new Vector2(anchorRect.xMax, anchorRect.yMax));
            var x = anchorScreen.x + 12f;
            if (x + ColorPickerWidth > Screen.width - 10f)
                x = anchorScreen.x - ColorPickerWidth - anchorRect.width - 12f;

            var y = anchorScreen.y - 34f;
            _colorPickerRect = new Rect(x, y, ColorPickerWidth, ColorPickerHeight);
            _colorPickerRectInitialized = true;
            ClampColorPickerToScreen();
            EnsureColorPickerTextures();
        }

        private static void CloseColorPicker()
        {
            _activeColorEntry = null;
            _colorPickerRectInitialized = false;
            _colorPickerHexBuffer = string.Empty;
            _colorPickerChannelBuffers = new string[4];
            GUIUtility.keyboardControl = 0;
            if (GUIUtility.hotControl != 0)
                ReleaseUiPointerControl();
        }

        private static void HandleColorPickerOutsideClick()
        {
            if (!HasOpenColorPicker || !_colorPickerRectInitialized)
                return;

            var e = Event.current;
            if (e == null || e.type != EventType.MouseDown || e.button != 0)
                return;

            if (_colorPickerRect.Contains(e.mousePosition))
                return;

            CloseColorPicker();
            e.Use();
        }

        private static void DrawColorPickerOverlayWindow()
        {
            if (_activeColorEntry == null)
                return;

            if (!_colorPickerRectInitialized)
            {
                _colorPickerRect = new Rect(
                    Mathf.Max(10f, (Screen.width - ColorPickerWidth) * 0.5f),
                    Mathf.Max(10f, (Screen.height - ColorPickerHeight) * 0.5f),
                    ColorPickerWidth,
                    ColorPickerHeight);
                _colorPickerRectInitialized = true;
            }

            ClampColorPickerToScreen();
            _colorPickerRect = GUI.Window(
                ColorPickerWindowId,
                _colorPickerRect,
                (DrawColorPickerWindowCallback ??= (System.Action<int>)DrawColorPickerWindow),
                GUIContent.none,
                GUIStyle.none);
            ClampColorPickerToScreen();
        }

        private static void DrawColorPickerWindow(int id)
        {
            EnsureColorPickerTextures();
            EnsurePickerGradientTextures();

            var full = new Rect(0f, 0f, ColorPickerWidth, ColorPickerHeight);
            DrawRoundedPanelApprox(
                full,
                new Color(0.025f, 0.029f, 0.038f, 0.995f),
                new Color(0f, 0f, 0f, 0.62f),
                8f);
            DrawRectOutline(new Rect(1f, 1f, full.width - 2f, full.height - 2f), new Color(1f, 1f, 1f, 0.055f), 1f);

            GUI.Label(new Rect(18f, 12f, 74f, 22f), LocalizationManager.GetUiText("color_picker.title", "COLOR"), _sectionCaptionStyle);
            var activeColor = ResolvePickerColor();
            GUI.Label(new Rect(96f, 12f, 132f, 22f), FormatColorHex(activeColor), _smallStyle);

            var swatchRect = new Rect(full.width - 66f, 10f, 24f, 24f);
            DrawCheckerboard(swatchRect, 6f, 0.14f, 0.20f);
            DrawSolidRect(new Rect(swatchRect.x + 1f, swatchRect.y + 1f, swatchRect.width - 2f, swatchRect.height - 2f), activeColor);
            DrawRectOutline(swatchRect, new Color(1f, 1f, 1f, 0.12f), 1f);

            var closeRect = new Rect(full.width - 35f, 8f, 24f, 24f);
            if (DrawCloseButton(closeRect))
            {
                CloseColorPicker();
                return;
            }

            var tabRect = new Rect(14f, 40f, full.width - 28f, 28f);
            DrawColorPickerModeTabs(tabRect);

            DrawColorPresetPalette(new Rect(20f, 73f, full.width - 40f, 24f));

            var wheelRect = new Rect((full.width - 172f) * 0.5f, 105f, 172f, 172f);
            DrawRoundedFillApprox(
                new Rect(wheelRect.x - 5f, wheelRect.y - 5f, wheelRect.width + 10f, wheelRect.height + 10f),
                new Color(1f, 1f, 1f, 0.014f),
                13f);
            GUI.DrawTexture(wheelRect, _colorWheelTexture, ScaleMode.ScaleToFit, true);
            DrawColorWheelSelection(wheelRect);
            HandleColorWheelInput(wheelRect);

            DrawColorSliderLabel(new Rect(20f, 283f, 150f, 20f), LocalizationManager.GetUiText("color_picker.brightness", "Brightness"));
            var valueRect = new Rect(20f, 305f, full.width - 40f, 14f);
            DrawValueGradient(valueRect);
            HandleHorizontalPickerInput(valueRect, PickerBar.Value);
            DrawPickerBarMarker(valueRect, _pickerValue);

            DrawColorSliderLabel(new Rect(20f, 325f, 150f, 20f), LocalizationManager.GetUiText("color_picker.opacity", "Opacity"));
            var alphaRect = new Rect(20f, 347f, full.width - 40f, 14f);
            DrawAlphaGradient(alphaRect);
            HandleHorizontalPickerInput(alphaRect, PickerBar.Alpha);
            DrawPickerBarMarker(alphaRect, _pickerAlpha);

            var inputRect = new Rect(14f, 370f, full.width - 28f, 60f);
            DrawColorPickerInputPanel(inputRect);

            GUI.DragWindow(new Rect(0f, 0f, full.width - 42f, 36f));
        }

        private static void DrawColorPresetPalette(Rect rect)
        {
            var label = LocalizationManager.GetUiText("color_picker.presets", "PRESETS");
            var oldAlignment = _smallStyle.alignment;
            var oldColor = _smallStyle.normal.textColor;
            try
            {
                _smallStyle.alignment = TextAnchor.MiddleLeft;
                _smallStyle.normal.textColor = new Color(0.62f, 0.66f, 0.72f, 0.92f);
                GUI.Label(new Rect(rect.x, rect.y, 58f, rect.height), label, _smallStyle);
            }
            finally
            {
                _smallStyle.alignment = oldAlignment;
                _smallStyle.normal.textColor = oldColor;
            }

            const float swatchSize = 20f;
            const float gap = 8f;
            var startX = rect.x + 66f;
            var y = rect.center.y - swatchSize * 0.5f;
            var current = ResolvePickerColor();

            for (var i = 0; i < PresetPaletteColors.Length; i++)
            {
                var swatch = new Rect(startX + i * (swatchSize + gap), y, swatchSize, swatchSize);
                var preset = PresetPaletteColors[i];
                var selected = ColorsMatchRgb(current, preset, 0.012f);
                var hovered = Event.current != null && swatch.Contains(Event.current.mousePosition);

                DrawRoundedPanelApprox(
                    swatch,
                    preset,
                    selected
                        ? new Color(1f, 1f, 1f, 0.95f)
                        : new Color(1f, 1f, 1f, hovered ? 0.36f : 0.14f),
                    swatchSize * 0.5f);

                var tooltip = LocalizationManager.GetUiText(
                    "color_picker.preset." + PresetPaletteKeys[i],
                    PresetPaletteFallbackLabels[i]);
                ColorPickerTooltipContent.text = string.Empty;
                ColorPickerTooltipContent.tooltip = tooltip;
                if (GUI.Button(swatch, ColorPickerTooltipContent, GUIStyle.none))
                {
                    GUIUtility.keyboardControl = 0;
                    var next = preset;
                    next.a = _pickerAlpha;
                    SetPickerFromColor(next, true, true);
                }
            }
        }

        private static bool ColorsMatchRgb(Color a, Color b, float tolerance)
        {
            return Mathf.Abs(a.r - b.r) <= tolerance &&
                   Mathf.Abs(a.g - b.g) <= tolerance &&
                   Mathf.Abs(a.b - b.b) <= tolerance;
        }

        private static void DrawColorSliderLabel(Rect rect, string text)
        {
            var style = _smallStyle;
            var previousAlignment = style.alignment;
            var previousClipping = style.clipping;
            var previousColor = style.normal.textColor;
            try
            {
                style.alignment = TextAnchor.MiddleLeft;
                style.clipping = TextClipping.Clip;
                style.normal.textColor = new Color(0.72f, 0.76f, 0.82f, 0.96f);
                GUI.Label(rect, text, style);
            }
            finally
            {
                style.alignment = previousAlignment;
                style.clipping = previousClipping;
                style.normal.textColor = previousColor;
            }
        }

        private enum PickerBar
        {
            Value,
            Alpha
        }

        private static void DrawColorPickerModeTabs(Rect rect)
        {
            DrawRoundedFillApprox(rect, new Color(1f, 1f, 1f, 0.035f), 8f);

            const float gap = 6f;
            var width = (rect.width - gap * (ColorPickerTabModes.Length - 1)) / ColorPickerTabModes.Length;
            for (var i = 0; i < ColorPickerTabModes.Length; i++)
            {
                var tabRect = new Rect(rect.x + i * (width + gap), rect.y, width, rect.height);
                DrawColorPickerModeTab(tabRect, ColorPickerTabModes[i], ColorPickerTabLabels[i]);
            }
        }

        private static void DrawColorPickerModeTab(Rect rect, ColorPickerPanelMode mode, string label)
        {
            var currentEvent = Event.current;
            var hovered = currentEvent != null && rect.Contains(currentEvent.mousePosition);
            var selected = _colorPickerPanelMode == mode;
            var accent = GetInterfaceAccentColor(0.95f);
            var fill = selected
                ? new Color(accent.r, accent.g, accent.b, 0.20f)
                : new Color(1f, 1f, 1f, hovered ? 0.055f : 0.020f);
            var outline = selected
                ? new Color(accent.r, accent.g, accent.b, 0.40f)
                : new Color(1f, 1f, 1f, 0.06f);
            DrawRoundedPanelApprox(rect, fill, outline, 7f);

            var oldColor = _smallStyle.normal.textColor;
            var oldAlign = _smallStyle.alignment;
            try
            {
                _smallStyle.alignment = TextAnchor.MiddleCenter;
                _smallStyle.normal.textColor = selected
                    ? Color.white
                    : Color.Lerp(new Color(0.64f, 0.68f, 0.74f, 0.94f), Color.white, hovered ? 0.35f : 0f);
                GUI.Label(rect, label, _smallStyle);
            }
            finally
            {
                _smallStyle.alignment = oldAlign;
                _smallStyle.normal.textColor = oldColor;
            }

            if (GUI.Button(rect, GUIContent.none, GUIStyle.none) && _colorPickerPanelMode != mode)
            {
                GUIUtility.keyboardControl = 0;
                _colorPickerPanelMode = mode;
                SyncColorPickerChannelBuffers();
            }
        }

        private static void DrawColorPickerInputPanel(Rect rect)
        {
            DrawRoundedPanelApprox(rect, new Color(1f, 1f, 1f, 0.03f), new Color(1f, 1f, 1f, 0.06f), 7f);
            switch (_colorPickerPanelMode)
            {
                case ColorPickerPanelMode.Rgb:
                    DrawFourFieldInputPanel(rect, "R", "G", "B", "A");
                    break;
                case ColorPickerPanelMode.Hsv:
                    DrawFourFieldInputPanel(rect, "H", "S", "V", "A");
                    break;
                case ColorPickerPanelMode.Hsl:
                    DrawFourFieldInputPanel(rect, "H", "S", "L", "A");
                    break;
                case ColorPickerPanelMode.Hex:
                default:
                    DrawHexInputPanel(rect);
                    break;
            }
        }

        private static void DrawHexInputPanel(Rect rect)
        {
            EnsureColorPickerInputStyles();

            var labelRect = new Rect(rect.x + 10f, rect.y + 9f, 32f, 20f);
            GUI.Label(labelRect, "HEX", _colorPickerMiniLabelStyle);

            var copyRect = new Rect(rect.xMax - 38f, rect.y + 13f, 28f, 28f);
            var fieldRect = new Rect(rect.x + 44f, rect.y + 11f, copyRect.x - (rect.x + 44f) - 7f, 30f);

            GUI.SetNextControlName("ImpactCueColorPickerHex");
            var nextHex = GUI.TextField(fieldRect, _colorPickerHexBuffer ?? string.Empty, _colorPickerHexFieldStyle);
            if (!string.Equals(nextHex, _colorPickerHexBuffer, StringComparison.Ordinal))
            {
                _colorPickerHexBuffer = nextHex;
                if (TryParseColorHex(nextHex, out var parsed))
                    SetPickerFromColor(parsed, true, true);
            }

            if (DrawColorPickerCopyButton(copyRect))
            {
                try { GUIUtility.systemCopyBuffer = FormatColorHex(ResolvePickerColor()); }
                catch { }
            }
        }

        private static bool DrawColorPickerCopyButton(Rect rect)
        {
            var e = Event.current;
            var hovered = e != null && rect.Contains(e.mousePosition);
            DrawRoundedPanelApprox(
                rect,
                new Color(1f, 1f, 1f, hovered ? 0.075f : 0.028f),
                new Color(1f, 1f, 1f, hovered ? 0.12f : 0.055f),
                6f);

            if (_colorPickerCopyTexture != null)
            {
                var iconRect = new Rect(rect.center.x - 9f, rect.center.y - 9f, 18f, 18f);
                DrawTintedImage(iconRect, _colorPickerCopyTexture, hovered ? Color.white : new Color(0.78f, 0.82f, 0.88f, 0.96f));
            }

            ColorPickerTooltipContent.text = string.Empty;
            ColorPickerTooltipContent.tooltip = LocalizationManager.GetUiText("color_picker.copy", "Copy color");
            return GUI.Button(rect, ColorPickerTooltipContent, GUIStyle.none);
        }

        private static void DrawFourFieldInputPanel(Rect rect, string a, string b, string c, string d)
        {
            if (_colorPickerChannelBuffers == null || _colorPickerChannelBuffers.Length != 4)
                SyncColorPickerChannelBuffers();

            const float gap = 5f;
            const float side = 6f;
            var fieldWidth = (rect.width - side * 2f - gap * 3f) / 4f;
            var fieldHeight = rect.height - 8f;
            DrawMiniColorField(new Rect(rect.x + side, rect.y + 4f, fieldWidth, fieldHeight), 0, a);
            DrawMiniColorField(new Rect(rect.x + side + (fieldWidth + gap), rect.y + 4f, fieldWidth, fieldHeight), 1, b);
            DrawMiniColorField(new Rect(rect.x + side + (fieldWidth + gap) * 2f, rect.y + 4f, fieldWidth, fieldHeight), 2, c);
            DrawMiniColorField(new Rect(rect.x + side + (fieldWidth + gap) * 3f, rect.y + 4f, fieldWidth, fieldHeight), 3, d);
        }

        private static void DrawMiniColorField(Rect rect, int index, string label)
        {
            EnsureColorPickerInputStyles();
            DrawRoundedPanelApprox(rect, new Color(0f, 0f, 0f, 0.18f), new Color(1f, 1f, 1f, 0.045f), 6f);

            GUI.Label(
                new Rect(rect.x + 4f, rect.y + 5f, rect.width - 8f, 16f),
                label,
                _colorPickerMiniLabelStyle);

            if (_colorPickerChannelBuffers == null || _colorPickerChannelBuffers.Length != 4)
                SyncColorPickerChannelBuffers();

            GUI.SetNextControlName(ColorPickerChannelControlNames[index]);
            var fieldRect = new Rect(rect.x + 4f, rect.y + 23f, rect.width - 8f, 24f);
            var current = _colorPickerChannelBuffers[index] ?? string.Empty;
            var next = GUI.TextField(fieldRect, current ?? string.Empty, _colorPickerNumericFieldStyle);
            if (!string.Equals(next, current, StringComparison.Ordinal))
            {
                _colorPickerChannelBuffers[index] = next;
                HandleChannelBufferChanged();
            }
        }

        private static void EnsureColorPickerInputStyles()
        {
            var baseFont = _textFieldStyle != null ? _textFieldStyle.font : null;
            var baseSize = _textFieldStyle != null ? _textFieldStyle.fontSize : 13;
            var numericSize = Mathf.Clamp(baseSize, 11, 13);
            var labelSize = Mathf.Clamp(baseSize - 2, 10, 11);

            if (_colorPickerNumericFieldStyle == null ||
                _colorPickerNumericFieldStyle.font != baseFont ||
                _colorPickerNumericFieldStyle.fontSize != numericSize)
            {
                _colorPickerNumericFieldStyle = new GUIStyle(_textFieldStyle)
                {
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Clip,
                    fontSize = numericSize,
                    padding = new RectOffset(4, 4, 1, 1),
                    margin = new RectOffset(0, 0, 0, 0)
                };
            }

            if (_colorPickerHexFieldStyle == null ||
                _colorPickerHexFieldStyle.font != baseFont ||
                _colorPickerHexFieldStyle.fontSize != numericSize)
            {
                _colorPickerHexFieldStyle = new GUIStyle(_textFieldStyle)
                {
                    alignment = TextAnchor.MiddleLeft,
                    clipping = TextClipping.Clip,
                    fontSize = numericSize,
                    padding = new RectOffset(8, 8, 1, 1),
                    margin = new RectOffset(0, 0, 0, 0)
                };
            }

            if (_colorPickerMiniLabelStyle == null ||
                _colorPickerMiniLabelStyle.font != baseFont ||
                _colorPickerMiniLabelStyle.fontSize != labelSize)
            {
                _colorPickerMiniLabelStyle = new GUIStyle(_smallStyle)
                {
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Overflow,
                    fontSize = labelSize,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
                _colorPickerMiniLabelStyle.normal.textColor = new Color(0.66f, 0.70f, 0.76f, 0.95f);
            }
        }

        private static string[] GetActiveChannelValues()
        {
            var color = ResolvePickerColor();
            switch (_colorPickerPanelMode)
            {
                case ColorPickerPanelMode.Rgb:
                    var c = (Color32)color;
                    return new[]
                    {
                        c.r.ToString(CultureInfo.InvariantCulture),
                        c.g.ToString(CultureInfo.InvariantCulture),
                        c.b.ToString(CultureInfo.InvariantCulture),
                        c.a.ToString(CultureInfo.InvariantCulture)
                    };
                case ColorPickerPanelMode.Hsv:
                    return new[]
                    {
                        Mathf.RoundToInt(Mathf.Repeat(_pickerHue, 1f) * 360f).ToString(CultureInfo.InvariantCulture),
                        Mathf.RoundToInt(Mathf.Clamp01(_pickerSaturation) * 100f).ToString(CultureInfo.InvariantCulture),
                        Mathf.RoundToInt(Mathf.Clamp01(_pickerValue) * 100f).ToString(CultureInfo.InvariantCulture),
                        Mathf.RoundToInt(Mathf.Clamp01(_pickerAlpha) * 255f).ToString(CultureInfo.InvariantCulture)
                    };
                case ColorPickerPanelMode.Hsl:
                    float h;
                    float s;
                    float l;
                    RgbToHsl(color, out h, out s, out l);
                    return new[]
                    {
                        Mathf.RoundToInt(Mathf.Repeat(h, 1f) * 360f).ToString(CultureInfo.InvariantCulture),
                        Mathf.RoundToInt(Mathf.Clamp01(s) * 100f).ToString(CultureInfo.InvariantCulture),
                        Mathf.RoundToInt(Mathf.Clamp01(l) * 100f).ToString(CultureInfo.InvariantCulture),
                        Mathf.RoundToInt(Mathf.Clamp01(color.a) * 255f).ToString(CultureInfo.InvariantCulture)
                    };
                default:
                    return new[] { string.Empty, string.Empty, string.Empty, string.Empty };
            }
        }

        private static void SyncColorPickerChannelBuffers()
        {
            if (_colorPickerChannelBuffers == null || _colorPickerChannelBuffers.Length != 4)
                _colorPickerChannelBuffers = new string[4];

            var values = GetActiveChannelValues();
            for (var i = 0; i < 4; i++)
                _colorPickerChannelBuffers[i] = i < values.Length ? values[i] : string.Empty;

            _colorPickerHexBuffer = FormatColorHex(ResolvePickerColor());
        }

        private static void HandleChannelBufferChanged()
        {
            if (_colorPickerChannelBuffers == null || _colorPickerChannelBuffers.Length < 4)
                return;

            try
            {
                switch (_colorPickerPanelMode)
                {
                    case ColorPickerPanelMode.Rgb:
                        SetColorFromRgbChannels();
                        break;
                    case ColorPickerPanelMode.Hsv:
                        SetColorFromHsvChannels();
                        break;
                    case ColorPickerPanelMode.Hsl:
                        SetColorFromHslChannels();
                        break;
                }
            }
            catch
            {
            }
        }

        private static bool TryParseIntBuffer(string text, out int value)
        {
            return int.TryParse((text ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
        }

        private static void SetColorFromRgbChannels()
        {
            if (!TryParseIntBuffer(_colorPickerChannelBuffers[0], out var r) ||
                !TryParseIntBuffer(_colorPickerChannelBuffers[1], out var g) ||
                !TryParseIntBuffer(_colorPickerChannelBuffers[2], out var b) ||
                !TryParseIntBuffer(_colorPickerChannelBuffers[3], out var a))
                return;

            var color = new Color32(
                (byte)Mathf.Clamp(r, 0, 255),
                (byte)Mathf.Clamp(g, 0, 255),
                (byte)Mathf.Clamp(b, 0, 255),
                (byte)Mathf.Clamp(a, 0, 255));
            SetPickerFromColor(color, true, false);
        }

        private static void SetColorFromHsvChannels()
        {
            if (!TryParseIntBuffer(_colorPickerChannelBuffers[0], out var h) ||
                !TryParseIntBuffer(_colorPickerChannelBuffers[1], out var s) ||
                !TryParseIntBuffer(_colorPickerChannelBuffers[2], out var v) ||
                !TryParseIntBuffer(_colorPickerChannelBuffers[3], out var a))
                return;

            _pickerHue = Mathf.Repeat(h / 360f, 1f);
            _pickerSaturation = Mathf.Clamp01(s / 100f);
            _pickerValue = Mathf.Clamp01(v / 100f);
            _pickerAlpha = Mathf.Clamp01(a / 255f);
            ApplyPickerColor(false);
        }

        private static void SetColorFromHslChannels()
        {
            if (!TryParseIntBuffer(_colorPickerChannelBuffers[0], out var h) ||
                !TryParseIntBuffer(_colorPickerChannelBuffers[1], out var s) ||
                !TryParseIntBuffer(_colorPickerChannelBuffers[2], out var l) ||
                !TryParseIntBuffer(_colorPickerChannelBuffers[3], out var a))
                return;

            var color = HslToRgb(
                Mathf.Repeat(h / 360f, 1f),
                Mathf.Clamp01(s / 100f),
                Mathf.Clamp01(l / 100f));
            color.a = Mathf.Clamp01(a / 255f);
            SetPickerFromColor(color, true, false);
        }

        private static void RgbToHsl(Color color, out float h, out float s, out float l)
        {
            var r = color.r;
            var g = color.g;
            var b = color.b;
            var max = Mathf.Max(r, Mathf.Max(g, b));
            var min = Mathf.Min(r, Mathf.Min(g, b));
            h = 0f;
            s = 0f;
            l = (max + min) * 0.5f;
            if (Mathf.Abs(max - min) < 0.0001f)
                return;

            var d = max - min;
            s = l > 0.5f ? d / (2f - max - min) : d / (max + min);
            if (Mathf.Approximately(max, r))
                h = (g - b) / d + (g < b ? 6f : 0f);
            else if (Mathf.Approximately(max, g))
                h = (b - r) / d + 2f;
            else
                h = (r - g) / d + 4f;
            h /= 6f;
        }

        private static Color HslToRgb(float h, float s, float l)
        {
            float r;
            float g;
            float b;
            if (s <= 0.0001f)
            {
                r = g = b = l;
                return new Color(r, g, b, 1f);
            }

            var q = l < 0.5f ? l * (1f + s) : l + s - l * s;
            var p = 2f * l - q;
            r = HueToRgb(p, q, h + 1f / 3f);
            g = HueToRgb(p, q, h);
            b = HueToRgb(p, q, h - 1f / 3f);
            return new Color(r, g, b, 1f);
        }

        private static float HueToRgb(float p, float q, float t)
        {
            if (t < 0f) t += 1f;
            if (t > 1f) t -= 1f;
            if (t < 1f / 6f) return p + (q - p) * 6f * t;
            if (t < 1f / 2f) return q;
            if (t < 2f / 3f) return p + (q - p) * (2f / 3f - t) * 6f;
            return p;
        }
        private static void HandleColorWheelInput(Rect rect)
        {
            var e = Event.current;
            if (e == null)
                return;

            var controlId = GUIUtility.GetControlID(0xC011, FocusType.Passive);
            var center = rect.center;
            var radius = rect.width * 0.5f;

            switch (e.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (e.button == 0 && rect.Contains(e.mousePosition))
                    {
                        var d = e.mousePosition - center;
                        if (d.sqrMagnitude <= radius * radius)
                        {
                            GUIUtility.keyboardControl = 0;
                            ClaimUiPointerControl(controlId);
                            UpdateHueSaturationFromPoint(e.mousePosition, center, radius);
                            e.Use();
                        }
                    }
                    break;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == controlId)
                    {
                        UpdateHueSaturationFromPoint(e.mousePosition, center, radius);
                        e.Use();
                    }
                    break;

                case EventType.MouseUp:
                    if (GUIUtility.hotControl == controlId)
                    {
                        ReleaseUiPointerControl();
                        e.Use();
                    }
                    break;
            }
        }

        private static void UpdateHueSaturationFromPoint(Vector2 point, Vector2 center, float radius)
        {
            var dx = point.x - center.x;
            var dy = center.y - point.y;
            var distance = Mathf.Sqrt(dx * dx + dy * dy);
            if (distance > radius && distance > 0.001f)
            {
                var scale = radius / distance;
                dx *= scale;
                dy *= scale;
                distance = radius;
            }

            var hue = Mathf.Atan2(dy, dx) / (Mathf.PI * 2f);
            if (hue < 0f)
                hue += 1f;

            _pickerHue = hue;
            _pickerSaturation = Mathf.Clamp01(distance / radius);
            ApplyPickerColor();
        }

        private static void HandleHorizontalPickerInput(Rect rect, PickerBar bar)
        {
            var e = Event.current;
            if (e == null)
                return;

            var salt = bar == PickerBar.Value ? 0xC012 : 0xC013;
            var controlId = GUIUtility.GetControlID(salt, FocusType.Passive);
            switch (e.GetTypeForControl(controlId))
            {
                case EventType.MouseDown:
                    if (e.button == 0 && rect.Contains(e.mousePosition))
                    {
                        GUIUtility.keyboardControl = 0;
                        ClaimUiPointerControl(controlId);
                        SetPickerBarFromX(rect, e.mousePosition.x, bar);
                        e.Use();
                    }
                    break;
                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == controlId)
                    {
                        SetPickerBarFromX(rect, e.mousePosition.x, bar);
                        e.Use();
                    }
                    break;
                case EventType.MouseUp:
                    if (GUIUtility.hotControl == controlId)
                    {
                        ReleaseUiPointerControl();
                        e.Use();
                    }
                    break;
            }
        }

        private static void SetPickerBarFromX(Rect rect, float x, PickerBar bar)
        {
            var t = Mathf.Clamp01((x - rect.x) / Mathf.Max(1f, rect.width));
            if (bar == PickerBar.Value)
                _pickerValue = t;
            else
                _pickerAlpha = t;
            ApplyPickerColor();
        }

        private static void ApplyPickerColor(bool syncChannels = true)
        {
            if (_activeColorEntry == null)
                return;

            var color = ResolvePickerColor();
            _activeColorEntry.BoxedValue = color;
            _colorPickerHexBuffer = FormatColorHex(color);
            ColorHexEditBuffers[GetNumericEditKey(_activeColorEntry)] = _colorPickerHexBuffer;
            _pickerGradientsDirty = true;

            if (syncChannels && !IsColorChannelFieldFocused())
                SyncColorPickerChannelBuffers();
        }

        private static void SetPickerFromColor(Color color, bool apply, bool syncChannels = true)
        {
            Color.RGBToHSV(color, out _pickerHue, out _pickerSaturation, out _pickerValue);
            _pickerAlpha = Mathf.Clamp01(color.a);
            _colorPickerHexBuffer = FormatColorHex(color);
            _pickerGradientsDirty = true;

            if (apply && _activeColorEntry != null)
            {
                _activeColorEntry.BoxedValue = color;
                ColorHexEditBuffers[GetNumericEditKey(_activeColorEntry)] = _colorPickerHexBuffer;
            }

            if (syncChannels && !IsColorChannelFieldFocused())
                SyncColorPickerChannelBuffers();
        }

        private static bool IsColorChannelFieldFocused()
        {
            var focused = GUI.GetNameOfFocusedControl();
            return !string.IsNullOrEmpty(focused) && focused.StartsWith("ImpactCueColorChannel:", StringComparison.Ordinal);
        }

        private static Color ResolvePickerColor()
        {
            var rgb = Color.HSVToRGB(
                Mathf.Repeat(_pickerHue, 1f),
                Mathf.Clamp01(_pickerSaturation),
                Mathf.Clamp01(_pickerValue));
            rgb.a = Mathf.Clamp01(_pickerAlpha);
            return rgb;
        }

        private static void DrawColorWheelSelection(Rect rect)
        {
            if (_colorPickerRingTexture == null)
                return;

            var angle = _pickerHue * Mathf.PI * 2f;
            var radius = rect.width * 0.5f * Mathf.Clamp01(_pickerSaturation);
            var center = rect.center;
            var point = new Vector2(
                center.x + Mathf.Cos(angle) * radius,
                center.y - Mathf.Sin(angle) * radius);
            var markerSize = 18f;
            GUI.DrawTexture(
                new Rect(point.x - markerSize * 0.5f, point.y - markerSize * 0.5f, markerSize, markerSize),
                _colorPickerRingTexture,
                ScaleMode.ScaleToFit,
                true);
        }

        private static void DrawValueGradient(Rect rect)
        {
            EnsurePickerGradientTextures();
            if (_valueGradientTexture != null)
                GUI.DrawTexture(rect, _valueGradientTexture, ScaleMode.StretchToFill, true);
            DrawRectOutline(rect, new Color(1f, 1f, 1f, 0.12f), 1f);
        }

        private static void DrawAlphaGradient(Rect rect)
        {
            DrawCheckerboard(rect, 7f, 0.15f, 0.23f);
            EnsurePickerGradientTextures();
            if (_alphaGradientTexture != null)
                GUI.DrawTexture(rect, _alphaGradientTexture, ScaleMode.StretchToFill, true);
            DrawRectOutline(rect, new Color(1f, 1f, 1f, 0.12f), 1f);
        }

        private static void DrawPickerBarMarker(Rect rect, float value)
        {
            const float thumbSize = 14f;
            var x = Mathf.Lerp(rect.x + 1f, rect.xMax - 1f, Mathf.Clamp01(value));
            var thumbRect = new Rect(
                Mathf.Round(x - thumbSize * 0.5f),
                Mathf.Round(rect.center.y - thumbSize * 0.5f),
                thumbSize,
                thumbSize);

            if (_sliderThumbTexture != null)
            {
                GUI.DrawTexture(thumbRect, _sliderThumbTexture, ScaleMode.ScaleToFit, true);
                return;
            }

            DrawRoundedFillApprox(new Rect(x - 5f, rect.center.y - 5f, 10f, 10f), Color.white, 5f);
        }

        private static void EnsureColorPickerTextures()
        {
            if (_colorWheelTexture == null)
                _colorWheelTexture = CreateColorWheelTexture(ColorWheelTextureSize);
            if (_colorPickerRingTexture == null)
                _colorPickerRingTexture = CreatePickerRingTexture(24);
            if (!_copyTextureLoadAttempted)
            {
                _copyTextureLoadAttempted = true;
                _colorPickerCopyTexture = ImpactGui.LoadEmbeddedRgba(
                    "ImpactCue.Settings.Controls.Copy.rgba",
                    "ImpactCue Copy Icon");
            }
            if (!_sliderThumbTextureLoadAttempted)
            {
                _sliderThumbTextureLoadAttempted = true;
                _sliderThumbTexture = ImpactGui.LoadEmbeddedRgba(
                    "ImpactCue.Settings.Controls.SliderThumb.rgba",
                    "ImpactCue Slider Thumb");
            }
        }

        private static void EnsurePickerGradientTextures()
        {
            if (_valueGradientTexture == null)
            {
                _valueGradientTexture = new Texture2D(PickerGradientTextureWidth, 1, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    name = "ImpactCue Value Gradient"
                };
                _pickerGradientsDirty = true;
            }

            if (_alphaGradientTexture == null)
            {
                _alphaGradientTexture = new Texture2D(PickerGradientTextureWidth, 1, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                    name = "ImpactCue Alpha Gradient"
                };
                _pickerGradientsDirty = true;
            }

            if (!_pickerGradientsDirty)
                return;

            var maxColor = Color.HSVToRGB(_pickerHue, _pickerSaturation, 1f);
            var currentRgb = Color.HSVToRGB(_pickerHue, _pickerSaturation, _pickerValue);
            for (var i = 0; i < PickerGradientTextureWidth; i++)
            {
                var t = i / (float)(PickerGradientTextureWidth - 1);
                ValueGradientPixels[i] = (Color32)Color.Lerp(Color.black, maxColor, t);
                AlphaGradientPixels[i] = (Color32)new Color(currentRgb.r, currentRgb.g, currentRgb.b, t);
            }

            _valueGradientTexture.SetPixels32(ValueGradientPixels);
            _valueGradientTexture.Apply(false, false);
            _alphaGradientTexture.SetPixels32(AlphaGradientPixels);
            _alphaGradientTexture.Apply(false, false);
            _pickerGradientsDirty = false;
        }

        private static Texture2D CreateColorWheelTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "ImpactCue Color Wheel"
            };

            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            var radius = Mathf.Max(1f, center - 2f);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = (x - center) / radius;
                    var dy = (y - center) / radius;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var edgePixels = (1f - distance) * radius;
                    var coverage = Mathf.Clamp01((edgePixels + 1.25f) / 2.5f);
                    if (coverage <= 0f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    var hue = Mathf.Atan2(dy, dx) / (Mathf.PI * 2f);
                    if (hue < 0f)
                        hue += 1f;
                    var color = Color.HSVToRGB(hue, Mathf.Clamp01(distance), 1f);
                    color.a = coverage;
                    pixels[y * size + x] = (Color32)color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D CreatePickerRingTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                name = "ImpactCue Color Picker Marker"
            };

            var pixels = new Color32[size * size];
            var center = (size - 1) * 0.5f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = x - center;
                    var dy = y - center;
                    var d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d >= size * 0.31f && d <= size * 0.46f)
                        pixels[y * size + x] = new Color32(255, 255, 255, 245);
                    else if (d >= size * 0.46f && d <= size * 0.49f)
                        pixels[y * size + x] = new Color32(0, 0, 0, 180);
                    else
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static void DrawCheckerboard(Rect rect, float cellSize, float dark, float light)
        {
            if (rect.width <= 0f || rect.height <= 0f)
                return;

            var cell = Mathf.Max(2f, cellSize);
            var columns = Mathf.CeilToInt(rect.width / cell);
            var rows = Mathf.CeilToInt(rect.height / cell);
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    var shade = ((x + y) & 1) == 0 ? dark : light;
                    var cellRect = new Rect(
                        rect.x + x * cell,
                        rect.y + y * cell,
                        Mathf.Min(cell, rect.xMax - (rect.x + x * cell)),
                        Mathf.Min(cell, rect.yMax - (rect.y + y * cell)));
                    DrawSolidRect(cellRect, new Color(shade, shade, shade, 1f));
                }
            }
        }

        private static void DrawRectOutline(Rect rect, Color color, float thickness)
        {
            var t = Mathf.Max(1f, thickness);
            DrawSolidRect(new Rect(rect.x, rect.y, rect.width, t), color);
            DrawSolidRect(new Rect(rect.x, rect.yMax - t, rect.width, t), color);
            DrawSolidRect(new Rect(rect.x, rect.y, t, rect.height), color);
            DrawSolidRect(new Rect(rect.xMax - t, rect.y, t, rect.height), color);
        }

        private static string FormatColorHex(Color color)
        {
            var c = (Color32)color;
            return string.Format(
                CultureInfo.InvariantCulture,
                "#{0:X2}{1:X2}{2:X2}{3:X2}",
                c.r,
                c.g,
                c.b,
                c.a);
        }

        private static bool TryParseColorHex(string text, out Color color)
        {
            color = Color.white;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            var value = text.Trim();
            if (value.StartsWith("#", StringComparison.Ordinal))
                value = value.Substring(1);

            if (value.Length != 6 && value.Length != 8)
                return false;

            if (!byte.TryParse(value.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var r) ||
                !byte.TryParse(value.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var g) ||
                !byte.TryParse(value.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var b))
                return false;

            var a = (byte)255;
            if (value.Length == 8 &&
                !byte.TryParse(value.Substring(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out a))
                return false;

            color = new Color32(r, g, b, a);
            return true;
        }

        private static void ClampColorPickerToScreen()
        {
            var maxX = Mathf.Max(8f, Screen.width - _colorPickerRect.width - 8f);
            var maxY = Mathf.Max(8f, Screen.height - _colorPickerRect.height - 8f);
            _colorPickerRect.x = Mathf.Clamp(_colorPickerRect.x, 8f, maxX);
            _colorPickerRect.y = Mathf.Clamp(_colorPickerRect.y, 8f, maxY);
        }

        private static void ReleaseColorPickerResources()
        {
            CloseColorPicker();
            ColorHexEditBuffers.Clear();

            if (_colorWheelTexture != null)
            {
                try { UnityEngine.Object.Destroy(_colorWheelTexture); } catch { }
                _colorWheelTexture = null;
            }

            if (_colorPickerRingTexture != null)
            {
                try { UnityEngine.Object.Destroy(_colorPickerRingTexture); } catch { }
                _colorPickerRingTexture = null;
            }

            if (_colorPickerCopyTexture != null)
            {
                try { UnityEngine.Object.Destroy(_colorPickerCopyTexture); } catch { }
                _colorPickerCopyTexture = null;
            }
            _copyTextureLoadAttempted = false;

            if (_valueGradientTexture != null)
            {
                try { UnityEngine.Object.Destroy(_valueGradientTexture); } catch { }
                _valueGradientTexture = null;
            }

            if (_alphaGradientTexture != null)
            {
                try { UnityEngine.Object.Destroy(_alphaGradientTexture); } catch { }
                _alphaGradientTexture = null;
            }
            _pickerGradientsDirty = true;
            _colorPickerNumericFieldStyle = null;
            _colorPickerHexFieldStyle = null;
            _colorPickerMiniLabelStyle = null;
        }
    }
}
