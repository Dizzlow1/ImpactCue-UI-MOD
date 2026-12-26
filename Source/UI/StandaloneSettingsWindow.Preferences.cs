using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private const string DefaultUiFontName = "Default";
        private static readonly Color DefaultInterfaceTint = new Color(0.10f, 0.14f, 0.18f, 1f);
        private static readonly string[] PreferredUiFontNames =
        {
            "Segoe UI",
            "Segoe UI Variable",
            "Inter",
            "Arial"
        };
        private static readonly Color[] InterfaceTintPresets =
        {
            new Color(0.10f, 0.14f, 0.18f, 1f),
            new Color(0.30f, 0.16f, 0.48f, 1f),
            new Color(0.16f, 0.28f, 0.56f, 1f),
            new Color(0.08f, 0.34f, 0.52f, 1f),
            new Color(0.46f, 0.18f, 0.52f, 1f),
            new Color(0.56f, 0.30f, 0.10f, 1f),
            new Color(0.52f, 0.15f, 0.18f, 1f),
            new Color(0.42f, 0.42f, 0.45f, 1f)
        };

        private static bool _interfacePreferencesOpen;
        private static Vector2 _interfacePreferencesScroll;
        private static bool _fontPickerOpen;
        private static Vector2 _fontPickerScroll;
        private static string _fontSearch = string.Empty;
        private static string[] _installedUiFonts;
        private static Font _customUiFont;
        private static string _appliedUiFontName = string.Empty;
        private static string _appliedUiLanguageCode = string.Empty;
        private static float _appliedUiFontScale = -1f;
        private static Color _appliedUiInterfaceTint = new Color(-1f, -1f, -1f, -1f);
        private static Rect _interfacePreferencesButtonRect;
        private static bool _interfacePreferencesButtonRectValid;

        private static void DrawInterfacePreferencesButton(Rect rect)
        {
            _interfacePreferencesButtonRect = rect;
            _interfacePreferencesButtonRectValid = true;
            var currentEvent = Event.current;
            var hovered = currentEvent != null && rect.Contains(currentEvent.mousePosition);
            var hover = GetAnimatedButtonValue(
                ButtonHoverAnimations,
                "interface:gear-hover",
                hovered ? 1f : 0f,
                9f);

            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                var baseColor = _interfacePreferencesOpen
                    ? new Color(0.16f, 0.12f, 0.07f, 0.98f)
                    : new Color(0.045f, 0.052f, 0.064f, 0.96f);
                var hoverColor = _interfacePreferencesOpen
                    ? new Color(0.24f, 0.15f, 0.07f, 1f)
                    : new Color(0.085f, 0.095f, 0.115f, 0.99f);
                DrawRoundedPanelApprox(
                    rect,
                    Color.Lerp(baseColor, hoverColor, hover),
                    new Color(0f, 0f, 0f, 0.42f),
                    4f);

                if (_interfacePreferencesOpen)
                    DrawSolidRect(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), GetInterfaceAccentColor(0.92f));

                var iconRect = new Rect(rect.x + 8f, rect.y + 6f, 16f, 16f);
                var iconColor = _interfacePreferencesOpen
                    ? GetInterfaceAccentColor()
                    : Color.Lerp(new Color(0.68f, 0.72f, 0.78f, 0.88f), GetInterfaceAccentColor(), hover * 0.70f);
                DrawMajorCategoryGlyph(iconRect, SettingsMajorCategoryId.General, iconColor);
            }

            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                if (_interfacePreferencesOpen)
                {
                    CloseInterfacePreferences();
                }
                else
                {
                    CloseWhatsNew();
                    _interfacePreferencesOpen = true;
                    CloseSettingContextMenu();
                    CloseSelectionPopup();
                    GUI.FocusControl(null);
                    _fontPickerOpen = false;
                    _fontSearch = string.Empty;
                    _interfacePreferencesScroll = Vector2.zero;
                    CloseColorPicker();
                }

                _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
                _settingsVisualPreviewUntil = 0f;
                _killEffectPreviewOverlayUntil = 0f;
                ClearResetConfirmation();
            }
        }

        private static void CloseInterfacePreferences()
        {
            if (!_interfacePreferencesOpen && !_fontPickerOpen)
                return;

            _interfacePreferencesOpen = false;
            _fontPickerOpen = false;
            _fontSearch = string.Empty;
            _sharePending = null;
            try { Plugin.SaveConfig(); } catch { }
        }

        private static void DrawInterfacePreferencesPopover(Rect hostRect)
        {
            const float preferredWidth = 400f;
            var width = Mathf.Min(preferredWidth, Mathf.Max(340f, hostRect.width - 48f));
            width = Mathf.Min(width, Mathf.Max(1f, hostRect.width - 32f));
            var y = HeaderHeight - 8f;
            var height = Mathf.Min(540f, Mathf.Max(340f, hostRect.height - HeaderHeight - 30f));
            height = Mathf.Min(height, Mathf.Max(1f, hostRect.height - y - 16f));
            var x = Mathf.Max(16f, hostRect.width - width - 26f);
            var panelRect = new Rect(x, y, width, height);
            HandleInterfacePreferencesOutsideClick(panelRect, hostRect);
            if (!_interfacePreferencesOpen)
                return;
            DrawRoundedPanelApprox(
                panelRect,
                GetInterfaceTintColor(0.16f, 0.995f),
                new Color(1f, 1f, 1f, 0.055f),
                9f);

            DrawSolidRect(
                new Rect(panelRect.x + 10f, panelRect.y + 1f, panelRect.width - 20f, 2f),
                GetInterfaceAccentColor(0.78f));

            var titleRect = new Rect(panelRect.x + 18f, panelRect.y + 14f, panelRect.width - 70f, 26f);
            GUI.Label(
                titleRect,
                LocalizationManager.GetUiText("settings.interface.title", "Interface Settings"),
                _settingNameStyle);
            GUI.Label(
                new Rect(panelRect.x + 18f, panelRect.y + 40f, panelRect.width - 70f, 22f),
                LocalizationManager.GetUiText(
                    "settings.interface.subtitle",
                    "Customize the built-in settings window without changing HUD rendering."),
                _descriptionStyle);

            var closeRect = new Rect(panelRect.xMax - 42f, panelRect.y + 13f, 26f, 26f);
            if (DrawCloseButton(closeRect))
            {
                CloseInterfacePreferences();
                return;
            }

            DrawSolidRect(
                new Rect(panelRect.x + 16f, panelRect.y + 70f, panelRect.width - 32f, 1f),
                new Color(1f, 1f, 1f, 0.07f));

            var contentRect = new Rect(
                panelRect.x + 16f,
                panelRect.y + 80f,
                panelRect.width - 32f,
                panelRect.height - 96f);
            GUILayout.BeginArea(contentRect);
            try
            {
                DrawInterfacePreferences(contentRect.width);
            }
            finally
            {
                GUILayout.EndArea();
            }
        }

        private static void HandleInterfacePreferencesOutsideClick(Rect panelRect, Rect hostRect)
        {
            var e = Event.current;
            if (!_interfacePreferencesOpen || e == null || e.type != EventType.MouseDown || e.button != 0)
                return;

            if (panelRect.Contains(e.mousePosition) ||
                (_interfacePreferencesButtonRectValid && _interfacePreferencesButtonRect.Contains(e.mousePosition)))
                return;

            var screenMouse = GUIUtility.GUIToScreenPoint(e.mousePosition);
            if (HasOpenSelectionPopup && _selectionPopupRectInitialized && _selectionPopupRect.Contains(screenMouse))
                return;
            if (HasOpenColorPicker && _colorPickerRectInitialized && _colorPickerRect.Contains(screenMouse))
                return;
            if (HasOpenSettingContextMenu && _settingContextRectInitialized && _settingContextRect.Contains(screenMouse))
                return;

            CloseInterfacePreferences();
            e.Use();

        }

        private static void DrawInterfacePreferences(float width)
        {
            _interfacePreferencesScroll = GUILayout.BeginScrollView(
                _interfacePreferencesScroll,
                false,
                true,
                GUIStyle.none,
                GUI.skin.verticalScrollbar,
                _scrollViewStyle);

            try
            {
                DrawInterfacePreferenceSection(
                    LocalizationManager.GetUiText("settings.interface.appearance", "APPEARANCE"));

                DrawInterfacePreferenceRow(
                    LocalizationManager.GetUiText("settings.interface.tint", "Color scheme"),
                    LocalizationManager.GetUiText(
                        "settings.interface.tint_desc",
                        "Choose the interface color. Controls and highlights follow the same accent."),
                    width,
                    DrawInterfaceTintControl);

                DrawInterfacePreferenceRow(
                    LocalizationManager.GetUiText("settings.interface.font_size", "UI Scale"),
                    LocalizationManager.GetUiText(
                        "settings.interface.font_size_desc",
                        "Scale interface text without changing HUD rendering."),
                    width,
                    delegate
                    {
                        if (Plugin.UiFontScale != null)
                            DrawValueControl(Plugin.UiFontScale);
                    });

                DrawInterfacePreferenceRow(
                    LocalizationManager.GetUiText("settings.interface.language", "Language"),
                    LocalizationManager.GetUiText(
                        "settings.interface.language_desc",
                        "Language used by the ImpactCue settings interface."),
                    width,
                    delegate
                    {
                        if (Plugin.InterfaceLanguage != null)
                            DrawValueControl(Plugin.InterfaceLanguage);
                    });

                DrawInterfacePreferenceSection(
                    LocalizationManager.GetUiText("settings.interface.typography", "TYPOGRAPHY"));

                DrawInterfacePreferenceRow(
                    LocalizationManager.GetUiText("settings.interface.font_family", "Font Family"),
                    LocalizationManager.GetUiText(
                        "settings.interface.font_family_desc",
                        "Default automatically prefers Segoe UI on Windows with CJK fallbacks."),
                    width,
                    DrawFontPreferenceControl);

                DrawInterfacePreferenceSection(
                    LocalizationManager.GetUiText("settings.interface.window", "WINDOW"));

                DrawInterfacePreferenceRow(
                    LocalizationManager.GetUiText("settings.interface.navigation_position", "Navigation Position"),
                    LocalizationManager.GetUiText(
                        "settings.interface.navigation_position_desc",
                        "Dock the category bar on the left, top, right, or bottom. You can also drag the navigation header directly."),
                    width,
                    DrawNavigationPlacementPreferenceControl);

                GUILayout.Label(
                    LocalizationManager.GetUiText(
                        "settings.interface.window_resize_hint",
                        "Resize the settings window by dragging any corner."),
                    _descriptionStyle);
                GUILayout.Space(8f);
                if (DrawActionButton(
                        LocalizationManager.GetUiText("settings.interface.reset_layout", "RESET LAYOUT"),
                        ActionButtonKind.Standard,
                        32f,
                        "interface:reset-layout"))
                    ResetInterfaceLayoutOnly();

                GUILayout.Space(6f);
                if (DrawActionButton(
                        LocalizationManager.GetUiText("settings.interface.reset", "RESET APPEARANCE & LAYOUT"),
                        ActionButtonKind.Danger,
                        32f,
                        "interface:reset"))
                    ResetInterfaceAppearanceAndLayout();

                GUILayout.Space(12f);
                DrawShareCodePreferences(width);
            }
            finally
            {
                GUILayout.EndScrollView();
            }
        }

        private static void DrawInterfacePreferenceSection(string label)
        {
            GUILayout.Space(6f);
            GUILayout.Label(label ?? string.Empty, _sectionCaptionStyle);
            var line = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.Height(1f));
            DrawSolidRect(line, new Color(1f, 1f, 1f, 0.065f));
            GUILayout.Space(3f);
        }

        private static void DrawInterfacePreferenceRow(
            string title,
            string description,
            float width,
            Action drawControl)
        {
            GUILayout.BeginVertical(_settingRowStyle);
            try
            {
                GUILayout.Space(2f);

                var stacked = width < 680f || GetInterfaceFontScale() > 1.12f;
                if (!stacked)
                    GUILayout.BeginHorizontal();

                try
                {
                    GUILayout.BeginVertical(stacked ? GUILayout.ExpandWidth(true) : GUILayout.Width(Mathf.Max(320f, width * 0.48f)));
                    try
                    {
                        GUILayout.Label(title ?? string.Empty, _settingNameStyle, GUILayout.ExpandWidth(true));
                        if (!string.IsNullOrWhiteSpace(description))
                            GUILayout.Label(description, _descriptionStyle, GUILayout.ExpandWidth(true));
                    }
                    finally
                    {
                        GUILayout.EndVertical();
                    }

                    if (stacked)
                        GUILayout.Space(6f);
                    else
                        GUILayout.Space(18f);

                    GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                    try
                    {
                        drawControl?.Invoke();
                    }
                    finally
                    {
                        GUILayout.EndVertical();
                    }
                }
                finally
                {
                    if (!stacked)
                        GUILayout.EndHorizontal();
                }

                GUILayout.Space(2f);
            }
            finally
            {
                GUILayout.EndVertical();
            }

            DrawRowSeparator();
        }

        private static void DrawFontPreferenceControl()
        {
            EnsureInstalledUiFonts();

            var configured = Plugin.UiFontName != null
                ? Plugin.UiFontName.Value ?? DefaultUiFontName
                : DefaultUiFontName;
            if (string.IsNullOrWhiteSpace(configured))
                configured = DefaultUiFontName;

            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.Label(configured, _valueLabelStyle, GUILayout.ExpandWidth(true), GUILayout.Height(30f));
                GUILayout.Space(8f);
                if (DrawCompactActionButton(
                        _fontPickerOpen
                            ? LocalizationManager.GetUiText("settings.interface.font_done", "DONE")
                            : LocalizationManager.GetUiText("settings.interface.font_choose", "CHOOSE"),
                        _fontPickerOpen ? ActionButtonKind.HudEditActive : ActionButtonKind.Standard,
                        100f,
                        30f,
                        "interface:font-picker"))
                {
                    _fontPickerOpen = !_fontPickerOpen;
                    _fontPickerScroll = Vector2.zero;
                    if (!_fontPickerOpen)
                        _fontSearch = string.Empty;
                }
            }
            finally
            {
                GUILayout.EndHorizontal();
            }

            if (!_fontPickerOpen)
                return;

            GUILayout.Space(8f);
            GUI.SetNextControlName("ImpactCueFontSearch");
            _fontSearch = GUILayout.TextField(
                _fontSearch ?? string.Empty,
                _searchFieldStyle,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(30f));

            GUILayout.Space(6f);
            _fontPickerScroll = GUILayout.BeginScrollView(
                _fontPickerScroll,
                false,
                true,
                GUIStyle.none,
                GUI.skin.verticalScrollbar,
                _scrollViewStyle,
                GUILayout.Height(220f));
            try
            {
                DrawFontChoice(DefaultUiFontName, configured);

                var shown = 0;
                if (_installedUiFonts != null)
                {
                    for (var i = 0; i < _installedUiFonts.Length; i++)
                    {
                        var fontName = _installedUiFonts[i];
                        if (string.IsNullOrWhiteSpace(fontName) ||
                            string.Equals(fontName, DefaultUiFontName, StringComparison.OrdinalIgnoreCase))
                            continue;
                        if (!MatchesFontSearch(fontName, _fontSearch))
                            continue;

                        DrawFontChoice(fontName, configured);
                        shown++;
                        if (shown >= 160)
                        {
                            GUILayout.Label(
                                LocalizationManager.GetUiText(
                                    "settings.interface.font_refine",
                                    "More fonts are available. Refine the search to narrow the list."),
                                _descriptionStyle);
                            break;
                        }
                    }
                }
            }
            finally
            {
                GUILayout.EndScrollView();
            }
        }

        private static void DrawFontChoice(string fontName, string configured)
        {
            var selected = string.Equals(fontName, configured, StringComparison.OrdinalIgnoreCase);
            if (DrawNavigationButton(
                    fontName,
                    selected,
                    "ui-font:" + fontName,
                    32f,
                    true,
                    0f))
            {
                if (Plugin.UiFontName != null)
                    Plugin.UiFontName.Value = fontName;
                _fontPickerOpen = false;
                _fontSearch = string.Empty;
                _fontPickerScroll = Vector2.zero;
            }
            GUILayout.Space(3f);
        }

        private static bool MatchesFontSearch(string fontName, string query)
        {
            if (string.IsNullOrWhiteSpace(query))
                return true;
            return fontName != null &&
                   fontName.IndexOf(query.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void DrawInterfaceTintControl()
        {
            if (Plugin.UiInterfaceTint == null)
                return;

            var current = Plugin.UiInterfaceTint.Value;
            GUILayout.BeginHorizontal();
            try
            {
                for (var i = 0; i < InterfaceTintPresets.Length; i++)
                {
                    var preset = InterfaceTintPresets[i];
                    var rect = GUILayoutUtility.GetRect(24f, 24f, GUILayout.Width(24f), GUILayout.Height(24f));
                    var selected = Mathf.Abs(current.r - preset.r) < 0.025f &&
                                   Mathf.Abs(current.g - preset.g) < 0.025f &&
                                   Mathf.Abs(current.b - preset.b) < 0.025f;

                    if (Event.current == null || Event.current.type == EventType.Repaint)
                    {
                        var swatchColor = ResolveInterfaceAccentFromTint(preset, 1f);
                        DrawRoundedPanelApprox(
                            rect,
                            swatchColor,
                            selected
                                ? new Color(0f, 0f, 0f, 0.78f)
                                : new Color(0f, 0f, 0f, 0.38f),
                            8f);
                        if (selected)
                            DrawSolidRect(new Rect(rect.x + 8f, rect.y + 8f, 8f, 8f), new Color(0.02f, 0.025f, 0.035f, 0.96f));
                    }

                    if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                    {
                        Plugin.UiInterfaceTint.Value = preset;
                        CloseColorPicker();
                    }

                    if (i < InterfaceTintPresets.Length - 1)
                        GUILayout.Space(5f);
                }
                GUILayout.FlexibleSpace();
            }
            finally
            {
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(7f);
            DrawCompactColorControl(Plugin.UiInterfaceTint);
        }

        private static void ResetInterfaceAppearanceAndLayout()
        {
            if (Plugin.UiInterfaceTint != null)
                Plugin.UiInterfaceTint.Value = DefaultInterfaceTint;
            if (Plugin.UiFontScale != null)
                Plugin.UiFontScale.Value = 1.00f;
            if (Plugin.UiFontName != null)
                Plugin.UiFontName.Value = DefaultUiFontName;

            ResetInterfaceLayoutOnly();
        }

        private static bool IsLegacyGreenInterfaceTint(Color source)
        {
            return Mathf.Abs(source.r - 0.16f) < 0.035f &&
                   Mathf.Abs(source.g - 0.44f) < 0.035f &&
                   Mathf.Abs(source.b - 0.25f) < 0.035f;
        }

        private static Color GetInterfaceTintColor(float tintAmount, float alpha)
        {
            var source = Plugin.UiInterfaceTint != null
                ? Plugin.UiInterfaceTint.Value
                : DefaultInterfaceTint;
            if (IsLegacyGreenInterfaceTint(source))
                source = DefaultInterfaceTint;

            var r = Mathf.Clamp(0.008f + Mathf.Clamp01(source.r) * tintAmount, 0f, 0.28f);
            var g = Mathf.Clamp(0.010f + Mathf.Clamp01(source.g) * tintAmount, 0f, 0.28f);
            var b = Mathf.Clamp(0.014f + Mathf.Clamp01(source.b) * tintAmount, 0f, 0.28f);
            var resolvedAlpha = Mathf.Clamp01(alpha * Mathf.Lerp(0.62f, 1f, Mathf.Clamp01(source.a)));
            return new Color(r, g, b, resolvedAlpha);
        }

        private static Color ResolveInterfaceAccentFromTint(Color source, float alpha)
        {

            if (Mathf.Abs(source.r - DefaultInterfaceTint.r) < 0.025f &&
                Mathf.Abs(source.g - DefaultInterfaceTint.g) < 0.025f &&
                Mathf.Abs(source.b - DefaultInterfaceTint.b) < 0.025f)
                return new Color(1f, 0.57f, 0.16f, Mathf.Clamp01(alpha));

            float h;
            float saturation;
            float value;
            Color.RGBToHSV(source, out h, out saturation, out value);
            if (saturation < 0.10f)
                return new Color(1f, 0.57f, 0.16f, Mathf.Clamp01(alpha));

            var accent = Color.HSVToRGB(h, Mathf.Clamp(saturation, 0.58f, 0.90f), 0.96f);
            accent.a = Mathf.Clamp01(alpha);
            return accent;
        }

        private static Color GetInterfaceAccentColor(float alpha = 1f)
        {
            var source = Plugin.UiInterfaceTint != null
                ? Plugin.UiInterfaceTint.Value
                : DefaultInterfaceTint;
            if (IsLegacyGreenInterfaceTint(source))
                source = DefaultInterfaceTint;
            return ResolveInterfaceAccentFromTint(source, alpha);
        }

        private static void RefreshInterfaceThemeTextures()
        {
            if (_texAccent == null)
                return;
            try
            {
                _texAccent.SetPixel(0, 0, GetInterfaceAccentColor());
                _texAccent.Apply(false, false);
            }
            catch { }
        }

        private static float GetInterfaceFontScale()
        {
            return Plugin.UiFontScale != null
                ? Mathf.Clamp(Plugin.UiFontScale.Value, 0.75f, 1.30f)
                : 1f;
        }

        private static void EnsureInstalledUiFonts()
        {
            if (_installedUiFonts != null)
                return;

            try
            {
                var fonts = Font.GetOSInstalledFontNames();
                if (fonts == null || fonts.Length == 0)
                {
                    _installedUiFonts = Array.Empty<string>();
                    return;
                }

                Array.Sort(fonts, StringComparer.OrdinalIgnoreCase);
                var unique = new List<string>(fonts.Length);
                string previous = null;
                for (var i = 0; i < fonts.Length; i++)
                {
                    var name = fonts[i];
                    if (string.IsNullOrWhiteSpace(name))
                        continue;
                    if (previous != null && string.Equals(previous, name, StringComparison.OrdinalIgnoreCase))
                        continue;
                    unique.Add(name);
                    previous = name;
                }
                _installedUiFonts = unique.ToArray();
            }
            catch (Exception ex)
            {
                _installedUiFonts = Array.Empty<string>();
                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Debug("OS font discovery failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static string FindInstalledUiFont(string requested)
        {
            if (string.IsNullOrWhiteSpace(requested) ||
                string.Equals(requested, DefaultUiFontName, StringComparison.OrdinalIgnoreCase))
                return null;

            EnsureInstalledUiFonts();
            for (var i = 0; i < _installedUiFonts.Length; i++)
            {
                if (string.Equals(_installedUiFonts[i], requested, StringComparison.OrdinalIgnoreCase))
                    return _installedUiFonts[i];
            }
            return null;
        }

        private static string FindPreferredUiFont()
        {
            var languageFonts = GetLanguagePreferredUiFonts();
            for (var i = 0; i < languageFonts.Length; i++)
            {
                var resolved = FindInstalledUiFont(languageFonts[i]);
                if (!string.IsNullOrWhiteSpace(resolved))
                    return resolved;
            }

            for (var i = 0; i < PreferredUiFontNames.Length; i++)
            {
                var resolved = FindInstalledUiFont(PreferredUiFontNames[i]);
                if (!string.IsNullOrWhiteSpace(resolved))
                    return resolved;
            }
            return null;
        }

        private static string[] GetLanguagePreferredUiFonts()
        {
            var code = LocalizationManager.ActiveLanguageCode ?? string.Empty;
            code = code.Trim().ToLowerInvariant();
            if (code.StartsWith("ja"))
                return new[] { "Yu Gothic UI", "Meiryo UI", "Noto Sans CJK JP", "Noto Sans JP", "Segoe UI" };
            if (code.StartsWith("ko"))
                return new[] { "Malgun Gothic", "Noto Sans CJK KR", "Noto Sans KR", "Segoe UI" };
            if (code.StartsWith("zh-cn") || code.StartsWith("zh-sg") || code == "zh")
                return new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Noto Sans CJK SC", "Noto Sans SC", "Segoe UI" };
            if (code.StartsWith("zh-tw") || code.StartsWith("zh-hk") || code.StartsWith("zh-mo"))
                return new[] { "Microsoft JhengHei UI", "Microsoft JhengHei", "Noto Sans CJK TC", "Noto Sans TC", "Segoe UI" };
            if (code.StartsWith("th") || code.StartsWith("lo") || code.StartsWith("km"))
                return new[] { "Leelawadee UI", "Noto Sans Thai", "Noto Sans Lao", "Noto Sans Khmer", "Segoe UI" };
            if (code.StartsWith("hi") || code.StartsWith("bn") || code.StartsWith("ta") || code.StartsWith("te") ||
                code.StartsWith("ml") || code.StartsWith("kn") || code.StartsWith("gu") || code.StartsWith("pa") ||
                code.StartsWith("si") || code.StartsWith("or"))
                return new[] { "Nirmala UI", "Noto Sans Devanagari", "Noto Sans", "Segoe UI" };
            if (code.StartsWith("my"))
                return new[] { "Myanmar Text", "Noto Sans Myanmar", "Segoe UI" };
            if (code.StartsWith("ar") || code.StartsWith("he") || code.StartsWith("fa") || code.StartsWith("ur"))
                return new[] { "Segoe UI", "Noto Sans Arabic", "Noto Sans Hebrew", "Arial" };

            return new[] { "Segoe UI", "Segoe UI Variable", "Inter", "Arial" };
        }

        private static string[] BuildUiFontFallbackChain(string primary)
        {
            var names = new List<string>(24);
            AddFontIfInstalled(names, primary);

            var languageFonts = GetLanguagePreferredUiFonts();
            for (var i = 0; i < languageFonts.Length; i++)
                AddFontIfInstalled(names, languageFonts[i]);

            AddFontIfInstalled(names, "Segoe UI Variable");
            AddFontIfInstalled(names, "Segoe UI");
            AddFontIfInstalled(names, "Yu Gothic UI");
            AddFontIfInstalled(names, "Meiryo UI");
            AddFontIfInstalled(names, "Malgun Gothic");
            AddFontIfInstalled(names, "Microsoft YaHei UI");
            AddFontIfInstalled(names, "Microsoft JhengHei UI");
            AddFontIfInstalled(names, "Nirmala UI");
            AddFontIfInstalled(names, "Leelawadee UI");
            AddFontIfInstalled(names, "Myanmar Text");
            AddFontIfInstalled(names, "Ebrima");
            AddFontIfInstalled(names, "Noto Sans");
            AddFontIfInstalled(names, "Arial");
            return names.ToArray();
        }

        private static void AddFontIfInstalled(List<string> names, string requested)
        {
            var resolved = FindInstalledUiFont(requested);
            if (string.IsNullOrWhiteSpace(resolved))
                return;

            for (var i = 0; i < names.Count; i++)
            {
                if (string.Equals(names[i], resolved, StringComparison.OrdinalIgnoreCase))
                    return;
            }
            names.Add(resolved);
        }

        private static void ApplyInterfaceTextPreferences(bool force)
        {
            var requestedName = Plugin.UiFontName != null
                ? Plugin.UiFontName.Value ?? DefaultUiFontName
                : DefaultUiFontName;
            if (string.IsNullOrWhiteSpace(requestedName))
                requestedName = DefaultUiFontName;

            var scale = GetInterfaceFontScale();
            if (Plugin.UiInterfaceTint != null && IsLegacyGreenInterfaceTint(Plugin.UiInterfaceTint.Value))
                Plugin.UiInterfaceTint.Value = DefaultInterfaceTint;

            var interfaceTint = Plugin.UiInterfaceTint != null
                ? Plugin.UiInterfaceTint.Value
                : DefaultInterfaceTint;
            var tintChanged =
                Mathf.Abs(interfaceTint.r - _appliedUiInterfaceTint.r) > 0.001f ||
                Mathf.Abs(interfaceTint.g - _appliedUiInterfaceTint.g) > 0.001f ||
                Mathf.Abs(interfaceTint.b - _appliedUiInterfaceTint.b) > 0.001f ||
                Mathf.Abs(interfaceTint.a - _appliedUiInterfaceTint.a) > 0.001f;
            if (force || tintChanged)
            {
                RefreshInterfaceThemeTextures();
                if (_titleStyle != null)
                    _titleStyle.normal.textColor = GetInterfaceAccentColor();
                if (_gameButtonHintStyle != null)
                    _gameButtonHintStyle.normal.textColor = GetInterfaceAccentColor(0.82f);
                if (_settingMenuButtonStyle != null)
                    _settingMenuButtonStyle.active.textColor = GetInterfaceAccentColor();
                _appliedUiInterfaceTint = interfaceTint;
            }

            var activeLanguage = LocalizationManager.ActiveLanguageCode ?? string.Empty;
            var fontChanged = !string.Equals(
                requestedName,
                _appliedUiFontName,
                StringComparison.OrdinalIgnoreCase);
            var languageChanged = !string.Equals(
                activeLanguage,
                _appliedUiLanguageCode,
                StringComparison.OrdinalIgnoreCase);
            var scaleChanged = Mathf.Abs(scale - _appliedUiFontScale) > 0.001f;
            if (!force && !fontChanged && !languageChanged && !scaleChanged && !tintChanged)
                return;

            if (fontChanged || languageChanged || force)
            {
                ReleaseCustomUiFont();
                var installed = string.Equals(requestedName, DefaultUiFontName, StringComparison.OrdinalIgnoreCase)
                    ? FindPreferredUiFont()
                    : FindInstalledUiFont(requestedName);
                if (!string.IsNullOrWhiteSpace(installed))
                {
                    try
                    {
                        var fallbackChain = BuildUiFontFallbackChain(installed);
                        _customUiFont = fallbackChain.Length > 1
                            ? Font.CreateDynamicFontFromOSFont(fallbackChain, 24)
                            : Font.CreateDynamicFontFromOSFont(installed, 24);
                        if (_customUiFont != null)
                            _customUiFont.hideFlags = HideFlags.HideAndDontSave;
                    }
                    catch (Exception ex)
                    {
                        _customUiFont = null;
                        if (Plugin.IsDebugLoggingEnabled)
                            Plugin.Debug("UI font creation failed: " + ex.GetType().Name + ": " + ex.Message);
                    }
                }
            }

            ApplyFontToStyle(_titleStyle, 20, scale, 27);
            ApplyFontToStyle(_subtitleStyle, 12, scale, 17);
            ApplyFontToStyle(_sectionCaptionStyle, 12, scale, 17);
            ApplyFontToStyle(_categoryButtonStyle, 14, scale, 20);
            ApplyFontToStyle(_categorySelectedStyle, 14, scale, 20);
            ApplyFontToStyle(_settingNameStyle, 14, scale, 20);
            ApplyFontToStyle(_descriptionStyle, 12, scale, 17);
            ApplyFontToStyle(_smallStyle, 12, scale, 17);
            ApplyFontToStyle(_valueLabelStyle, 14, scale, 20);
            ApplyFontToStyle(_footerHintStyle, 12, scale, 17);
            ApplyFontToStyle(_buttonStyle, 13, scale, 18);
            ApplyFontToStyle(_buttonDangerStyle, 13, scale, 18);
            ApplyFontToStyle(_miniButtonStyle, 12, scale, 17);
            ApplyFontToStyle(_selectedValueButtonStyle, 13, scale, 18);
            ApplyFontToStyle(_searchFieldStyle, 13, scale, 18);
            ApplyFontToStyle(_textFieldStyle, 13, scale, 18);
            ApplyFontToStyle(_sliderNumericFieldStyle, 12, scale, 17);
            ApplyFontToStyle(_closeButtonStyle, 16, scale, 22);
            ApplyFontToStyle(_boxlessLabelStyle, 12, scale, 17);
            ApplyFontToStyle(_advancedBadgeStyle, 11, scale, 15);
            ApplyFontToStyle(_arrowButtonStyle, 18, scale, 24);
            ApplyFontToStyle(_gameButtonTextStyle, 13, scale, 18);
            ApplyFontToStyle(_gameButtonHintStyle, 11, scale, 15);
            ApplyFontToStyle(_tabTextStyle, 13, scale, 18);
            ApplyFontToStyle(_tabCenteredTextStyle, 13, scale, 18);
            ApplyFontToStyle(_searchSuggestionTitleStyle, 13, scale, 18);
            ApplyFontToStyle(_searchSuggestionDetailStyle, 11, scale, 16);

            if (_titleStyle != null) _titleStyle.fontStyle = FontStyle.Bold;
            if (_settingNameStyle != null) _settingNameStyle.fontStyle = FontStyle.Bold;
            if (_categorySelectedStyle != null) _categorySelectedStyle.fontStyle = FontStyle.Bold;
            if (_sectionCaptionStyle != null) _sectionCaptionStyle.fontStyle = FontStyle.Bold;

            SubcategoryTabWidthCache.Clear();
            _searchSuggestionsDirty = true;
            _searchResultsDirty = true;
            _subCategoryCenterPending = true;

            _appliedUiFontName = requestedName;
            _appliedUiLanguageCode = activeLanguage;
            _appliedUiFontScale = scale;
        }

        private static void ApplyFontToStyle(GUIStyle style, int baseSize, float scale, int maxSize)
        {
            if (style == null)
                return;

            style.font = _customUiFont;
            style.fontSize = Mathf.Clamp(Mathf.RoundToInt(baseSize * scale), 9, maxSize);
        }

        private static void ReleaseCustomUiFont()
        {
            if (_customUiFont == null)
                return;

            try { UnityEngine.Object.Destroy(_customUiFont); } catch { }
            _customUiFont = null;
        }

        private static void ReleaseInterfacePreferenceResources()
        {
            ReleaseCustomUiFont();
            _installedUiFonts = null;
            _appliedUiFontName = string.Empty;
            _appliedUiLanguageCode = string.Empty;
            _appliedUiFontScale = -1f;
            _appliedUiInterfaceTint = new Color(-1f, -1f, -1f, -1f);
            _interfacePreferencesOpen = false;
            _fontPickerOpen = false;
            _fontSearch = string.Empty;
        }
    }
}
