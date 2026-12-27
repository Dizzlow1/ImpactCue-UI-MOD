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
            new Color(0.08f, 0.44f, 0.36f, 1f),
            new Color(0.52f, 0.15f, 0.18f, 1f),
            new Color(0.42f, 0.42f, 0.45f, 1f)
        };

        private enum PreferencePage { Display, Layout, Share, Reset }
        private static PreferencePage _preferencePage;
        private static int _resetPreferenceScope = -1;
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

        private static void ToggleInterfacePreferences()
        {
            if (_interfacePreferencesOpen)
            {
                CloseInterfacePreferences();
            }
            else
            {
                _interfacePreferencesOpen = true;
                SetPreferencePage(PreferencePage.Display);
            }

            _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
            _settingsVisualPreviewUntil = 0f;
            _killEffectPreviewOverlayUntil = 0f;
            ClearResetConfirmation();
        }

        private static void CloseInterfacePreferences()
        {
            if (!_interfacePreferencesOpen && !_fontPickerOpen)
                return;

            SetPreferencePage(PreferencePage.Display);
            _interfacePreferencesOpen = false;
            try { Plugin.SaveConfig(); } catch { }
        }

        private static void SetPreferencePage(PreferencePage page)
        {
            CommitActiveNumericEdit();
            CancelSliderConfigBatch(true);
            CloseSettingContextMenu();
            CloseSelectionPopup();
            CloseColorPicker();
            ClearResetConfirmation();
            if (_open && Event.current != null) GUI.FocusControl(null);
            _preferencePage = page;
            _interfacePreferencesScroll = Vector2.zero;
            _fontPickerOpen = false;
            _fontSearch = string.Empty;
            _sharePending = null;
            _sharePreviewSnapshot = string.Empty;
            _shareMessage = string.Empty;
        }

        private static Rect PreferenceBounds(Rect host)
        {
            float width = Mathf.Min(436f, host.width - 24f);
            float top = HeaderHeight;
            float desired = _fontPickerOpen ? 440f : _preferencePage switch
            {
                PreferencePage.Display => 414f,
                PreferencePage.Layout => 284f,
                _ => 440f
            };
            float height = Mathf.Min(desired, host.height - top - 12f);
            return new Rect(host.width - width - 12f, top, width, height);
        }

        private static string PreferenceTabName(PreferencePage page) => page switch
        {
            PreferencePage.Display => MenuLabel("Display", "表示"),
            PreferencePage.Layout => MenuLabel("Layout", "配置"),
            PreferencePage.Share => MenuLabel("Share", "共有"),
            _ => MenuLabel("Reset", "初期化")
        };

        private static void DrawInterfacePreferencesPopover(Rect hostRect)
        {
            var panel = PreferenceBounds(hostRect);
            HandleInterfacePreferencesOutsideClick(panel, hostRect);
            if (!_interfacePreferencesOpen) return;

            DrawRoundedPanelApprox(panel, SettingsUiTheme.Colors.WindowSurface, SettingsUiTheme.Colors.BorderSubtle, 12f);
            var close = new Rect(panel.xMax - 40f, panel.y + 7f, 30f, 30f);
            if (DrawCloseButton(close)) { CloseInterfacePreferences(); return; }
            var title = new Rect(panel.x + 16f, panel.y + 7f, panel.width - 64f, 30f);
            if (_fontPickerOpen)
            {
                DrawFontPicker(panel, title);
                return;
            }

            DrawFittedMenuLabel(title, MenuLabel("Settings", "設定"), _hudHeadingStyle);
            var tabs = new Rect(panel.x + 10f, panel.y + 44f, panel.width - 20f, 32f);
            var body = new Rect(tabs.x, tabs.yMax, tabs.width, panel.height - 86f);
            DrawFolderPanel(body, _preferencePage == PreferencePage.Display, _preferencePage == PreferencePage.Reset);
            GUI.BeginGroup(tabs);
            try
            {
                for (int i = 0; i < 4; i++)
                {
                    var page = (PreferencePage)i;
                    float x = Mathf.Round(tabs.width * i / 4f);
                    var tab = new Rect(x, 0f, Mathf.Round(tabs.width * (i + 1) / 4f) - x, tabs.height);
                    if (DrawSubcategoryTab(tab, PreferenceTabName(page), page == _preferencePage,
                        PreferenceTabKeys[i], true) && page != _preferencePage)
                        SetPreferencePage(page);
                }
            }
            finally { GUI.EndGroup(); }

            var content = new Rect(body.x + 10f, body.y + 10f, body.width - 20f, body.height - 20f);
            if (_preferencePage == PreferencePage.Display)
            {
                DrawDisplayPreferences(content);
                return;
            }

            GUILayout.BeginArea(content);
            try
            {
                _interfacePreferencesScroll = GUILayout.BeginScrollView(_interfacePreferencesScroll, false, false,
                    GUIStyle.none, GUI.skin.verticalScrollbar, _scrollViewStyle);
                try
                {
                    switch (_preferencePage)
                    {
                        case PreferencePage.Layout: DrawLayoutPreferences(); break;
                        case PreferencePage.Share: DrawShareCodePreferences(); break;
                        case PreferencePage.Reset: DrawResetPreferences(); break;
                    }
                }
                finally { GUILayout.EndScrollView(); }
            }
            finally { GUILayout.EndArea(); }
        }

        private static readonly string[] PreferenceTabKeys =
            { "prefs:display", "prefs:layout", "prefs:share", "prefs:reset" };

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

        private static void DrawDisplayPreferences(Rect viewport)
        {
            const float height = 306f;
            var width = viewport.width - (viewport.height < height ? 20f : 0f);
            if (viewport.height >= height) _interfacePreferencesScroll = Vector2.zero;
            var view = new Rect(0f, 0f, width, height);
            var start = NumericPaintedFields.Count;
            _interfacePreferencesScroll = GUI.BeginScrollView(viewport, _interfacePreferencesScroll, view,
                false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            try
            {
                DrawDisplayControls(width);
            }
            finally
            {
                GUI.EndScrollView();
                if (Event.current.type == EventType.Repaint)
                    ClipNumericFields(start, GUIUtility.GUIToScreenRect(viewport));
            }
        }

        private static void DrawDisplayControls(float width)
        {
            DrawRoundedFillApprox(new Rect(0f, 0f, width, 189f), SettingsUiTheme.Colors.CardSurface, 10f);
            float inner = width - 24f;
            float labelWidth = Mathf.Min(119f, inner * .38f);
            float left = 12f + labelWidth;
            float control = inner - labelWidth;
            var label = new Rect(12f, 10f, labelWidth - 6f, 30f);
            DrawFittedMenuLabel(label, LocalizationManager.GetUiText("settings.interface.language", "Language"), _dropdownValueStyle);
            if (Plugin.InterfaceLanguage != null && TryGetAcceptableList(Plugin.InterfaceLanguage, out var values) && values.Length > 0)
                DrawChoiceAt(new Rect(left, label.y, control, 30f), Plugin.InterfaceLanguage, values, StringSelectionFormatter);

            label.y += 37f;
            DrawFittedMenuLabel(label, LocalizationManager.GetUiText("settings.interface.font_family", "Font"), _dropdownValueStyle);
            var picker = new Rect(left, label.y, control, 30f);
            var hovered = GUI.enabled && picker.Contains(Event.current.mousePosition);
            DrawRoundedPanelApprox(picker, hovered ? SettingsUiTheme.Colors.ControlSurfaceHover : SettingsUiTheme.Colors.ControlSurface,
                SettingsUiTheme.Colors.BorderSubtle, 7f);
            var selected = Plugin.UiFontName?.Value;
            if (string.IsNullOrWhiteSpace(selected) || selected == DefaultUiFontName) selected = MenuLabel("Automatic", "自動");
            DrawFittedMenuLabel(new Rect(left + 12f, picker.y, control - 37f, 30f), selected, _dropdownValueStyle);
            MenuGlyph(MenuIcon.ChevronRight, new Rect(picker.xMax - 23f, picker.y + 8f, 14f, 14f), SettingsUiTheme.Colors.TextSecondary);
            if (GUI.Button(picker, GUIContent.none, GUIStyle.none)) SetFontPicker(true);

            DrawHudPercentSlider(new Rect(12f, 85f, inner, 62f), MenuLabel("Text size", "文字サイズ"), Plugin.UiFontScale);
            DrawHudSwitch(new Rect(12f, 148f, inner, 32f), MenuLabel("Reduce motion", "動きを減らす"), Plugin.UiReduceMotion);
            DrawInterfaceTintControl(new Rect(0f, 199f, width, 107f));
        }

        private static void DrawLayoutPreferences()
        {
            GUILayout.BeginVertical(_cardStyle);
            try
            {
                GUILayout.Label(MenuLabel("Category bar", "カテゴリーの位置"), _settingNameStyle);
                GUILayout.Space(7f);
                DrawNavigationPlacementPreferenceControl();
            }
            finally { GUILayout.EndVertical(); }
            GUILayout.Space(10f);
            GUILayout.Label(LocalizationManager.GetUiText("settings.interface.window_resize_hint",
                "Drag a corner to resize the window."), _descriptionStyle);
        }

        private static void DrawResetPreferences()
        {
            if (DrawResetChoice(0, MenuLabel("Window layout", "ウィンドウの配置"),
                MenuLabel("Window size, position and category bar", "ウィンドウの位置、サイズ、カテゴリーの位置")))
                ResetInterfaceLayoutOnly();
            if (DrawResetChoice(1, MenuLabel("Display and layout", "表示と配置"),
                MenuLabel("Also restores colors, fonts and motion", "配置に加え、色、フォント、動きも元に戻します")))
                ResetInterfaceAppearanceAndLayout();
            if (DrawResetChoice(2, MenuLabel("All settings", "すべての設定"),
                MenuLabel("Includes HUD positions, presets and sounds", "HUDの位置、プリセット、サウンドも初期化します")))
                ResetAllSettings();
        }

        private static bool DrawResetChoice(int scope, string name, string detail)
        {
            bool armed = _resetAllArmed && _resetPreferenceScope == scope;
            bool pressed;
            GUILayout.BeginVertical(_cardStyle);
            try
            {
                var row = GUILayoutUtility.GetRect(120f, 32f, GUILayout.ExpandWidth(true), GUILayout.Height(32f));
                var action = new Rect(row.xMax - 80f, row.y, 80f, 32f);
                DrawFittedMenuLabel(new Rect(row.x, row.y, row.width - 86f, 32f), name, _settingNameStyle);
                pressed = DrawActionButtonRect(action, armed ? MenuLabel("Confirm", "確定") : MenuLabel("Reset", "初期化"),
                    armed || scope == 2 ? ActionButtonKind.Danger : ActionButtonKind.Standard, ResetKeys[scope], true);
                GUILayout.Space(3f);
                GUILayout.Label(detail, _descriptionStyle);
            }
            finally { GUILayout.EndVertical(); }
            GUILayout.Space(8f);
            if (!pressed) return false;
            ClearResetConfirmation();
            if (armed) return true;
            _resetPreferenceScope = scope;
            _resetAllArmed = true;
            _resetArmExpiresAt = Time.realtimeSinceStartup + 4f;
            return false;
        }

        private static readonly string[] ResetKeys = { "prefs:window", "prefs:appearance", "prefs:all" };

        private static void SetFontPicker(bool open)
        {
            _fontPickerOpen = open;
            _fontSearch = string.Empty;
            _fontPickerScroll = Vector2.zero;
            GUI.FocusControl(null);
        }

        private static void DrawFontPicker(Rect panel, Rect title)
        {
            EnsureInstalledUiFonts();
            var configured = Plugin.UiFontName?.Value;
            if (string.IsNullOrWhiteSpace(configured)) configured = DefaultUiFontName;
            var back = new Rect(title.x - 6f, title.y, 30f, 30f);
            if (DrawTabArrowAt(back, MenuIcon.ChevronLeft, true, "prefs:font-back"))
            {
                SetFontPicker(false);
                return;
            }
            DrawFittedMenuLabel(new Rect(title.x + 32f, title.y, title.width - 32f, title.height),
                LocalizationManager.GetUiText("settings.interface.font_family", "Font"), _hudHeadingStyle);
            var field = new Rect(panel.x + 14f, panel.y + 46f, panel.width - 28f, 32f);
            GUI.SetNextControlName("ImpactCueFontSearch");
            var search = GUI.TextField(field, _fontSearch, _textFieldStyle);
            if (search != _fontSearch)
            {
                _fontPickerScroll = Vector2.zero;
                _fontSearch = search;
            }
            if (_fontSearch.Length == 0 && GUI.GetNameOfFocusedControl() != "ImpactCueFontSearch")
                DrawFittedMenuLabel(new Rect(field.x + 12f, field.y, field.width - 24f, 32f),
                    MenuLabel("Search fonts", "フォントを検索"), _smallStyle);

            GUILayout.BeginArea(new Rect(field.x, field.yMax + 9f, field.width, panel.height - 99f));
            try
            {
                _fontPickerScroll = GUILayout.BeginScrollView(_fontPickerScroll, false, false,
                    GUIStyle.none, GUI.skin.verticalScrollbar, _scrollViewStyle);
                try
                {
                    DrawFontChoice(DefaultUiFontName, configured);
                    int shown = 0;
                    foreach (var name in _installedUiFonts)
                    {
                        if (string.IsNullOrWhiteSpace(name) || string.Equals(name, DefaultUiFontName, StringComparison.OrdinalIgnoreCase)
                            || !MatchesFontSearch(name, _fontSearch)) continue;
                        DrawFontChoice(name, configured);
                        if (++shown == 160)
                        {
                            GUILayout.Label(LocalizationManager.GetUiText("settings.interface.font_refine",
                                "Narrow the search to see more fonts."), _descriptionStyle);
                            break;
                        }
                    }
                    if (shown == 0 && _fontSearch.Length > 0)
                        GUILayout.Label(MenuLabel("No matching fonts", "該当するフォントがありません"), _descriptionStyle);
                }
                finally { GUILayout.EndScrollView(); }
            }
            finally { GUILayout.EndArea(); }
        }

        private static void DrawFontChoice(string fontName, string configured)
        {
            var selected = string.Equals(fontName, configured, StringComparison.OrdinalIgnoreCase);
            if (DrawNavigationButton(
                    fontName == DefaultUiFontName ? MenuLabel("Automatic", "自動") : fontName,
                    selected,
                    "ui-font:" + fontName,
                    32f,
                    true,
                    0f))
            {
                if (Plugin.UiFontName != null)
                    Plugin.UiFontName.Value = fontName;
                SetFontPicker(false);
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

        private static void DrawInterfaceTintControl(Rect card)
        {
            if (Plugin.UiInterfaceTint == null) return;
            DrawRoundedFillApprox(card, SettingsUiTheme.Colors.CardSurface, 10f);
            var current = Plugin.UiInterfaceTint.Value;
            var x = card.x + 12f;
            var width = card.width - 24f;
            DrawFittedMenuLabel(new Rect(x, card.y + 4f, width, 26f),
                MenuLabel("Accent color", "アクセントカラー"), _dropdownValueStyle);
            float cell = width / InterfaceTintPresets.Length;
            float size = Mathf.Min(23f, cell - 5f);
            for (int i = 0; i < InterfaceTintPresets.Length; i++)
            {
                var preset = InterfaceTintPresets[i];
                var target = new Rect(x + i * cell, card.y + 29f, cell, 34f);
                if (Event.current.type == EventType.Repaint)
                {
                    bool selected = Mathf.Abs(current.r - preset.r) < .025f &&
                        Mathf.Abs(current.g - preset.g) < .025f && Mathf.Abs(current.b - preset.b) < .025f;
                    var fill = ResolveInterfaceAccentFromTint(preset, 1f);
                    float radius = size * .5f;
                    var dot = new Rect(Mathf.Round(target.center.x - radius), Mathf.Round(target.center.y - radius), size, size);
                    if (GUI.enabled && target.Contains(Event.current.mousePosition))
                        fill = Color.Lerp(fill, Color.white, .16f);
                    GUI.DrawTexture(dot, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 1f, fill, 0f, radius);
                    if (selected)
                    {
                        var ink = fill.grayscale > .6f ? SettingsUiTheme.Colors.WindowSurface : Color.white;
                        MenuGlyph(MenuIcon.Check, new Rect(dot.center.x - 7f, dot.center.y - 7f, 14f, 14f), ink);
                    }
                }
                if (GUI.Button(target, GUIContent.none, GUIStyle.none))
                {
                    Plugin.UiInterfaceTint.Value = preset;
                    CloseColorPicker();
                }
            }
            float label = Mathf.Min(112f, width - 147f);
            DrawFittedMenuLabel(new Rect(x, card.y + 65f, label - 6f, 32f),
                MenuLabel("Base tint", "ベースカラー"), _dropdownValueStyle);
            DrawColorFieldAt(new Rect(x + label, card.y + 65f, width - label, 32f), Plugin.UiInterfaceTint);
        }

        private static void ResetInterfaceAppearanceAndLayout()
        {
            if (Plugin.UiInterfaceTint != null)
                Plugin.UiInterfaceTint.Value = DefaultInterfaceTint;
            if (Plugin.UiFontScale != null)
                Plugin.UiFontScale.Value = 1.00f;
            if (Plugin.UiReduceMotion != null)
                Plugin.UiReduceMotion.Value = false;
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

        private static bool IsDefaultInterfaceTint(Color source) =>
            Mathf.Abs(source.r - DefaultInterfaceTint.r) < 0.025f &&
            Mathf.Abs(source.g - DefaultInterfaceTint.g) < 0.025f &&
            Mathf.Abs(source.b - DefaultInterfaceTint.b) < 0.025f;

        private static Color ResolveInterfaceAccentFromTint(Color source, float alpha)
        {
            if (IsDefaultInterfaceTint(source))
            {
                var fallback = SettingsUiTheme.Colors.DefaultAccent;
                fallback.a = Mathf.Clamp01(alpha);
                return fallback;
            }

            float h;
            float saturation;
            float value;
            Color.RGBToHSV(source, out h, out saturation, out value);
            if (saturation < 0.10f)
                return new Color(.922f, .933f, .953f, Mathf.Clamp01(alpha));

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
                if (_menuSkin != null && _scrollPressed != null)
                {
                    var oldThumb = _scrollPressed;
                    _scrollPressed = MakeRoundedTex(GetInterfaceAccentColor(), 4);
                    _menuSkin.verticalScrollbarThumb.active.background = _scrollPressed;
                    UnityEngine.Object.Destroy(oldThumb);
                }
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

            ApplyFontToStyle(_titleStyle, 19, scale, 23);
            ApplyFontToStyle(_hudHeadingStyle, 15, scale, 18);
            _measuredPartStyle = null;
            _tacticalHudPreviewTextStyle = null;
            ApplyFontToStyle(_subtitleStyle, 12, scale, 15);
            ApplyFontToStyle(_sectionCaptionStyle, 12, scale, 15);
            ApplyFontToStyle(_categoryButtonStyle, 14, scale, 17);
            ApplyFontToStyle(_categorySelectedStyle, 14, scale, 17);
            ApplyFontToStyle(_settingNameStyle, 14, scale, 18);
            ApplyFontToStyle(_descriptionStyle, 12, scale, 16);
            ApplyFontToStyle(_smallStyle, 12, scale, 16);
            ApplyFontToStyle(_valueLabelStyle, 13, scale, 17);
            ApplyFontToStyle(_dropdownValueStyle, 13, scale, 17);
            ApplyFontToStyle(_footerHintStyle, 12, scale, 16);
            ApplyFontToStyle(_buttonStyle, 13, scale, 17);
            ApplyFontToStyle(_buttonDangerStyle, 13, scale, 17);
            ApplyFontToStyle(_miniButtonStyle, 12, scale, 16);
            ApplyFontToStyle(_selectedValueButtonStyle, 13, scale, 17);
            ApplyFontToStyle(_searchFieldStyle, 13, scale, 17);
            ApplyFontToStyle(_textFieldStyle, 13, scale, 17);
            ApplyFontToStyle(_sliderNumericFieldStyle, 13, scale, 16);
            ApplyFontToStyle(_boxlessLabelStyle, 12, scale, 16);
            ApplyFontToStyle(_advancedBadgeStyle, 11, scale, 14);
            ApplyFontToStyle(_arrowButtonStyle, 15, scale, 18);
            ApplyFontToStyle(_gameButtonTextStyle, 13, scale, 16);
            ApplyFontToStyle(_contextMenuItemStyle, 13, scale, 17);
            ApplyFontToStyle(_contextMenuDangerStyle, 13, scale, 17);
            ApplyFontToStyle(_headerActionTextStyle, 12, scale, 15);
            ApplyFontToStyle(_tabTextStyle, 13, scale, 16);
            ApplyFontToStyle(_tabCenteredTextStyle, 13, scale, 16);
            ApplyFontToStyle(_searchSuggestionTitleStyle, 13, scale, 17);
            ApplyFontToStyle(_searchSuggestionDetailStyle, 12, scale, 16);

            if (_titleStyle != null) _titleStyle.fontStyle = FontStyle.Bold;
            if (_settingNameStyle != null) _settingNameStyle.fontStyle = FontStyle.Normal;
            _profileSource = null;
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
            style.fontSize = Mathf.Clamp(Mathf.RoundToInt(baseSize * scale), 11, maxSize);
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
