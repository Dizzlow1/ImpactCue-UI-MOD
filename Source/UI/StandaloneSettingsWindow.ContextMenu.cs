using System;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private const float SettingContextMenuWidth = 224f;

        private static bool HasOpenSettingContextMenu => _settingContextEntry != null;

        private static void DrawSettingMenuButton(ConfigEntryBase entry, bool compact)
        {
            if (entry == null)
                return;

            var width = compact ? 28f : 30f;
            var height = 26f;
            var rect = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
            var clicked = GUI.Button(rect, GUIContent.none, _settingMenuButtonStyle);
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                EnsureControlImageTextures();
                var iconSize = 15f;
                var iconRect = new Rect(
                    rect.center.x - iconSize * 0.5f,
                    rect.center.y - iconSize * 0.5f,
                    iconSize,
                    iconSize);
                var hovered = Event.current != null && rect.Contains(Event.current.mousePosition);
                DrawTintedImage(iconRect, _actionMoreIconTexture, hovered ? Color.white : new Color(0.68f, 0.72f, 0.78f, 0.92f));
            }

            if (clicked)
            {
                if (ReferenceEquals(_settingContextEntry, entry))
                    CloseSettingContextMenu();
                else
                    OpenSettingContextMenu(entry);
            }
        }

        private static void OpenSettingContextMenu(ConfigEntryBase entry)
        {
            if (entry == null)
                return;

            CloseColorPicker();
            CloseSelectionPopup();
            CloseWhatsNew();
            CloseInterfacePreferences();

            _settingContextEntry = entry;
            GUI.FocusControl(null);
            GUIUtility.keyboardControl = 0;
            var height = GetSettingContextMenuHeight(entry);
            var mouse = Event.current != null
                ? GUIUtility.GUIToScreenPoint(Event.current.mousePosition)
                : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            var x = mouse.x - SettingContextMenuWidth + 26f;
            var y = mouse.y + 10f;
            x = Mathf.Clamp(x, 8f, Mathf.Max(8f, Screen.width - SettingContextMenuWidth - 8f));
            y = Mathf.Clamp(y, 8f, Mathf.Max(8f, Screen.height - height - 8f));

            _settingContextRect = new Rect(x, y, SettingContextMenuWidth, height);
            _settingContextRectInitialized = true;
            ClearResetConfirmation();
        }

        private static void CloseSettingContextMenu()
        {
            _settingContextEntry = null;
            _settingContextRectInitialized = false;
        }

        private static float GetSettingContextMenuHeight(ConfigEntryBase entry)
        {
            var actionRows = 4;
            if (entry != null && entry.SettingType == typeof(KeyCode))
                actionRows += 2;

            const float headerHeight = 64f;
            const float actionHeight = 32f;
            const float footerHeight = 34f;
            return headerHeight + actionRows * actionHeight + footerHeight + 12f;
        }

        private static void HandleSettingContextOutsideClick()
        {
            if (!HasOpenSettingContextMenu || !_settingContextRectInitialized)
                return;

            var e = Event.current;
            if (e == null || e.type != EventType.MouseDown || e.button != 0)
                return;

            if (_settingContextRect.Contains(e.mousePosition))
                return;

            CloseSettingContextMenu();
            e.Use();

        }

        private static void DrawSettingContextOverlayWindow()
        {
            if (_settingContextEntry == null)
                return;

            if (!_settingContextRectInitialized)
            {
                var height = GetSettingContextMenuHeight(_settingContextEntry);
                _settingContextRect = new Rect(
                    Mathf.Max(8f, (Screen.width - SettingContextMenuWidth) * 0.5f),
                    Mathf.Max(8f, (Screen.height - height) * 0.5f),
                    SettingContextMenuWidth,
                    height);
                _settingContextRectInitialized = true;
            }

            ClampSettingContextToScreen();
            _settingContextRect = GUI.Window(
                SettingContextWindowId,
                _settingContextRect,
                DrawSettingContextWindow,
                GUIContent.none,
                GUIStyle.none);
            ClampSettingContextToScreen();
        }


        private static void ClampSettingContextToScreen()
        {
            _settingContextRect.x = Mathf.Clamp(
                _settingContextRect.x,
                8f,
                Mathf.Max(8f, Screen.width - _settingContextRect.width - 8f));
            _settingContextRect.y = Mathf.Clamp(
                _settingContextRect.y,
                8f,
                Mathf.Max(8f, Screen.height - _settingContextRect.height - 8f));
        }

        private static void DrawSettingContextWindow(int id)
        {
            var entry = _settingContextEntry;
            if (entry == null)
                return;

            var full = new Rect(0f, 0f, _settingContextRect.width, _settingContextRect.height);
            DrawRoundedPanelApprox(
                full,
                new Color(0.027f, 0.031f, 0.040f, 0.995f),
                new Color(1f, 1f, 1f, 0.055f),
                8f);

            var displayName = GetSettingContextDisplayName(entry);
            GUI.Label(new Rect(14f, 10f, full.width - 28f, 20f), displayName, _sectionCaptionStyle);
            GUI.Label(
                new Rect(14f, 31f, full.width - 28f, 20f),
                TruncateSettingContextValue(GetEntryDisplayValue(entry), 32),
                _smallStyle);

            DrawSolidRect(new Rect(12f, 56f, full.width - 24f, 1f), new Color(1f, 1f, 1f, 0.07f));

            var y = 63f;
            if (entry.SettingType == typeof(KeyCode))
            {
                if (DrawSettingContextItem(
                        new Rect(8f, y, full.width - 16f, 30f),
                        LocalizationManager.GetUiText("settings.context.set_bind", "Set bind"),
                        false))
                {
                    GUI.FocusControl(null);
                    GUIUtility.keyboardControl = 0;
                    _keyCaptureEntry = entry;
                    _keyCaptureScreenRectValid = false;
                    _keyCapturePaintFrame = -1;
                    CloseSettingContextMenu();
                    return;
                }
                y += 32f;

                if (DrawSettingContextItem(
                        new Rect(8f, y, full.width - 16f, 30f),
                        LocalizationManager.GetUiText("settings.context.clear_bind", "Clear bind"),
                        false))
                {
                    entry.BoxedValue = KeyCode.None;
                    _keyCaptureEntry = null;
                    _keyCaptureScreenRectValid = false;
                    _keyCapturePaintFrame = -1;
                    try { Plugin.SaveConfig(); } catch { }
                    CloseSettingContextMenu();
                    return;
                }
                y += 36f;
                DrawSolidRect(new Rect(12f, y - 3f, full.width - 24f, 1f), new Color(1f, 1f, 1f, 0.06f));
            }

            var favorite = IsFavoriteSetting(entry);
            var favoriteLabel = favorite
                ? LocalizationManager.GetUiText("settings.context.remove_favorite", "Remove from Favorites")
                : LocalizationManager.GetUiText("settings.context.add_favorite", "Add to Favorites");
            if (DrawSettingContextItem(new Rect(8f, y, full.width - 16f, 30f), favoriteLabel, false, true))
            {
                ToggleFavoriteSetting(entry);
                CloseSettingContextMenu();
                return;
            }
            y += 32f;

            if (DrawSettingContextItem(
                    new Rect(8f, y, full.width - 16f, 30f),
                    LocalizationManager.GetUiText("settings.context.reset_setting", "Reset setting"),
                    true))
            {
                ResetEntry(entry);
                try { Plugin.SaveConfig(); } catch { }
                CloseSettingContextMenu();
                return;
            }
            y += 36f;

            DrawSolidRect(new Rect(12f, y - 3f, full.width - 24f, 1f), new Color(1f, 1f, 1f, 0.06f));

            if (DrawSettingContextItem(
                    new Rect(8f, y, full.width - 16f, 30f),
                    LocalizationManager.GetUiText("settings.context.copy_value", "Copy value"),
                    false))
            {
                try { GUIUtility.systemCopyBuffer = entry.GetSerializedValue() ?? string.Empty; } catch { }
                CloseSettingContextMenu();
                return;
            }
            y += 32f;

            if (DrawSettingContextItem(
                    new Rect(8f, y, full.width - 16f, 30f),
                    LocalizationManager.GetUiText("settings.context.copy_config_key", "Copy config key"),
                    false))
            {
                try
                {
                    GUIUtility.systemCopyBuffer =
                        (entry.Definition.Section ?? string.Empty) + " / " +
                        (entry.Definition.Key ?? string.Empty);
                }
                catch { }
                CloseSettingContextMenu();
                return;
            }
            y += 36f;

            DrawSolidRect(new Rect(12f, y - 3f, full.width - 24f, 1f), new Color(1f, 1f, 1f, 0.06f));
            DrawSettingContextDefaultFooter(entry, new Rect(14f, y + 2f, full.width - 28f, 26f));
        }

        private static void DrawSettingContextDefaultFooter(ConfigEntryBase entry, Rect rect)
        {
            var label = LocalizationManager.GetUiText("settings.context.default_value", "Default");
            var value = TruncateSettingContextValue(GetEntryDefaultDisplayValue(entry), 22);

            var style = _smallStyle;
            var previousAlignment = style.alignment;
            var previousColor = style.normal.textColor;
            try
            {
                style.alignment = TextAnchor.MiddleLeft;
                style.normal.textColor = new Color(0.52f, 0.56f, 0.62f, 0.90f);
                GUI.Label(new Rect(rect.x, rect.y, rect.width * 0.42f, rect.height), label, style);

                style.alignment = TextAnchor.MiddleRight;
                style.normal.textColor = new Color(0.72f, 0.76f, 0.82f, 0.96f);
                GUI.Label(new Rect(rect.x + rect.width * 0.38f, rect.y, rect.width * 0.62f, rect.height), value, style);
            }
            finally
            {
                style.alignment = previousAlignment;
                style.normal.textColor = previousColor;
            }
        }

        private static bool DrawSettingContextItem(Rect rect, string label, bool danger, bool favoriteIcon = false)
        {
            var e = Event.current;
            var hovered = e != null && rect.Contains(e.mousePosition);
            if (e == null || e.type == EventType.Repaint)
            {
                if (hovered)
                {
                    DrawRoundedFillApprox(
                        rect,
                        danger
                            ? new Color(0.34f, 0.11f, 0.12f, 0.72f)
                            : new Color(1f, 1f, 1f, 0.065f),
                        4f);
                }

                var style = danger ? _contextMenuDangerStyle : _contextMenuItemStyle;
                var originalColor = style.normal.textColor;
                try
                {
                    if (hovered)
                        style.normal.textColor = danger ? new Color(1f, 0.58f, 0.58f, 1f) : Color.white;

                    var textLeft = rect.x + 11f;
                    if (favoriteIcon)
                    {
                        var iconColor = hovered ? Color.white : style.normal.textColor;
                        DrawFavoriteStarGlyph(
                            new Rect(rect.x + 10f, rect.center.y - 8f, 16f, 16f),
                            iconColor);
                        textLeft = rect.x + 34f;
                    }

                    GUI.Label(new Rect(textLeft, rect.y, rect.xMax - textLeft - 11f, rect.height), label, style);
                }
                finally
                {
                    style.normal.textColor = originalColor;
                }
            }

            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private static string GetSettingContextDisplayName(ConfigEntryBase entry)
        {
            if (entry == null)
                return LocalizationManager.GetUiText("settings.fallback.setting", "SETTING");

            for (var i = 0; i < Settings.Count; i++)
            {
                var view = Settings[i];
                if (view != null && ReferenceEquals(view.Entry, entry) && !string.IsNullOrWhiteSpace(view.Name))
                    return view.Name;
            }

            return entry.Definition.Key ?? LocalizationManager.GetUiText("settings.fallback.setting", "SETTING");
        }

        private static string GetEntryDisplayValue(ConfigEntryBase entry)
        {
            if (entry == null)
                return string.Empty;

            if (entry.SettingType != null && entry.SettingType.IsEnum)
                return FormatEnumDisplayValue(entry.BoxedValue);

            if (entry.SettingType == typeof(Color) && entry.BoxedValue is Color color)
                return FormatColorHex(color);

            return entry.BoxedValue != null ? entry.BoxedValue.ToString() : LocalizationManager.GetUiText("settings.value.none", "None");
        }

        private static string GetEntryDefaultDisplayValue(ConfigEntryBase entry)
        {
            if (entry == null)
                return string.Empty;

            var value = entry.DefaultValue;
            if (entry.SettingType != null && entry.SettingType.IsEnum)
                return FormatEnumDisplayValue(value);

            if (entry.SettingType == typeof(Color) && value is Color color)
                return FormatColorHex(color);

            return value != null ? value.ToString() : "None";
        }

        private static string TruncateSettingContextValue(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
                return value ?? string.Empty;
            return value.Substring(0, Mathf.Max(1, maxLength - 1)) + "…";
        }
    }
}
