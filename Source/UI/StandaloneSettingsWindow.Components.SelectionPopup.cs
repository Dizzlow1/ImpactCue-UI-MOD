using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static void DrawSelectionPopupButton(ConfigEntryBase entry, object[] values, SelectionValueFormatter formatter)
        {
            if (entry == null)
                return;

            var rect = GUILayoutUtility.GetRect(120f, SettingsUiTheme.Metrics.ControlHeight, GUILayout.ExpandWidth(true), GUILayout.Height(SettingsUiTheme.Metrics.ControlHeight));
            var hovered = GUI.enabled && Event.current != null && rect.Contains(Event.current.mousePosition);
            var popupOpen = ReferenceEquals(_selectionPopupEntry, entry);

            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                var accent = GetInterfaceAccentColor();
                var fill = popupOpen
                    ? Color.Lerp(SettingsUiTheme.Colors.ControlSurface, accent, 0.105f)
                    : (hovered ? SettingsUiTheme.Colors.ControlSurfaceHover : SettingsUiTheme.Colors.ControlSurface);
                var border = popupOpen
                    ? GetInterfaceAccentColor(0.74f)
                    : (hovered ? SettingsUiTheme.Colors.BorderHover : SettingsUiTheme.Colors.BorderSubtle);
                DrawRoundedPanelApprox(rect, fill, border, SettingsUiTheme.Metrics.RadiusControl);
                if (popupOpen)
                    DrawSolidRect(new Rect(rect.x + 2f, rect.y + 8f, 2f, rect.height - 16f), accent);

                var textRect = new Rect(rect.x + 12f, rect.y, rect.width - 40f, rect.height);
                var currentValue = entry.BoxedValue;
                if (IsCustomFactionIconFileEntry(entry) &&
                    FindListIndex(values, currentValue != null ? currentValue.ToString() : string.Empty) < 0)
                    currentValue = string.Empty;
                var currentLabel = formatter != null ? formatter(entry, currentValue) : (currentValue != null ? currentValue.ToString() : string.Empty);
                GUI.Label(textRect, currentLabel ?? string.Empty, _dropdownValueStyle ?? _valueLabelStyle);
                var arrowRect = new Rect(rect.xMax - 26f, rect.y, 18f, rect.height);
                var oldArrowColor = _arrowButtonStyle.normal.textColor;
                try
                {
                    _arrowButtonStyle.normal.textColor = popupOpen
                        ? accent
                        : (hovered ? Color.white : new Color(0.62f, 0.66f, 0.72f, 0.90f));
                    GUI.Label(arrowRect, popupOpen ? "⌃" : "⌄", _arrowButtonStyle);
                }
                finally
                {
                    _arrowButtonStyle.normal.textColor = oldArrowColor;
                }
            }

            var popupEvent = Event.current;
            if (GUI.enabled && popupEvent != null &&
                popupEvent.type == EventType.MouseDown &&
                popupEvent.button == 0 &&
                rect.Contains(popupEvent.mousePosition))
            {
                if (popupOpen)
                    CloseSelectionPopup();
                else
                    OpenSelectionPopup(entry, rect, values, formatter);

                popupEvent.Use();
            }
        }

        private static void OpenSelectionPopup(ConfigEntryBase entry, Rect anchorRect, object[] values, SelectionValueFormatter formatter)
        {
            if (entry == null || values == null || values.Length == 0)
                return;

            CloseColorPicker();
            CloseSettingContextMenu();

            _selectionPopupEntry = entry;
            _selectionPopupFormatter = formatter;
            _selectionPopupValues.Clear();
            for (var i = 0; i < values.Length; i++)
                _selectionPopupValues.Add(values[i]);

            var screenPoint = GUIUtility.GUIToScreenPoint(new Vector2(anchorRect.x, anchorRect.yMax + 6f));
            var crosshairGallery = ReferenceEquals(entry, Plugin.CrosshairPresetEntry);
            var height = crosshairGallery
                ? Mathf.Min(450f, Mathf.Max(280f, Screen.height - 24f))
                : Mathf.Min(340f, 10f + _selectionPopupValues.Count * 38f);
            var width = crosshairGallery
                ? Mathf.Min(580f, Mathf.Max(360f, Screen.width - 24f))
                : Mathf.Max(260f, anchorRect.width);
            _selectionPopupRect = new Rect(screenPoint.x, screenPoint.y, width, height);
            ClampSelectionPopupToScreen();
            _selectionPopupRectInitialized = true;
            _selectionPopupScroll = Vector2.zero;
            GUI.FocusControl(null);
            GUIUtility.keyboardControl = 0;
        }

        private static void CloseSelectionPopup()
        {
            _selectionPopupEntry = null;
            _selectionPopupFormatter = null;
            _selectionPopupValues.Clear();
            _selectionPopupRectInitialized = false;
            _selectionPopupScroll = Vector2.zero;
        }

        private static void HandleSelectionPopupOutsideClick()
        {
            if (!HasOpenSelectionPopup || !_selectionPopupRectInitialized)
                return;

            var e = Event.current;
            if (e == null || e.type != EventType.MouseDown || e.button != 0)
                return;

            if (_selectionPopupRect.Contains(e.mousePosition))
                return;

            CloseSelectionPopup();
            e.Use();
        }

        private static void DrawSelectionPopupOverlayWindow()
        {
            if (!HasOpenSelectionPopup || _selectionPopupEntry == null)
                return;

            if (!_selectionPopupRectInitialized)
                return;

            ClampSelectionPopupToScreen();
            _selectionPopupRect = GUI.Window(
                SelectionPopupWindowId,
                _selectionPopupRect,
                DrawSelectionPopupWindow,
                GUIContent.none,
                GUIStyle.none);
            ClampSelectionPopupToScreen();
        }


        private static void ClampSelectionPopupToScreen()
        {
            _selectionPopupRect.x = Mathf.Clamp(
                _selectionPopupRect.x,
                8f,
                Mathf.Max(8f, Screen.width - _selectionPopupRect.width - 8f));
            _selectionPopupRect.y = Mathf.Clamp(
                _selectionPopupRect.y,
                8f,
                Mathf.Max(8f, Screen.height - _selectionPopupRect.height - 8f));
        }

        private static void DrawSelectionPopupWindow(int id)
        {
            if (!HasOpenSelectionPopup || _selectionPopupEntry == null)
                return;

            var full = new Rect(0f, 0f, _selectionPopupRect.width, _selectionPopupRect.height);
            DrawRoundedPanelApprox(
                full,
                new Color(0.027f, 0.031f, 0.040f, 0.995f),
                new Color(1f, 1f, 1f, 0.055f),
                8f);
            DrawSolidRect(
                new Rect(10f, 1f, full.width - 20f, 2f),
                GetInterfaceAccentColor(0.78f));

            if (ReferenceEquals(_selectionPopupEntry, Plugin.CrosshairPresetEntry))
            {
                DrawCrosshairPresetGalleryPopup(full);
                return;
            }

            var viewRect = new Rect(6f, 8f, full.width - 12f, full.height - 16f);
            var contentHeight = _selectionPopupValues.Count * 38f;
            var maxScroll = Mathf.Max(0f, contentHeight - viewRect.height);
            _selectionPopupScroll.y = Mathf.Clamp(_selectionPopupScroll.y, 0f, maxScroll);

            var e = Event.current;
            if (e != null && e.type == EventType.ScrollWheel && viewRect.Contains(e.mousePosition))
            {
                _selectionPopupScroll.y = Mathf.Clamp(
                    _selectionPopupScroll.y + e.delta.y * 20f,
                    0f,
                    maxScroll);
                e.Use();
            }

            GUI.BeginGroup(viewRect);
            try
            {
                var currentValue = _selectionPopupEntry.BoxedValue;
                for (var i = 0; i < _selectionPopupValues.Count; i++)
                {
                    var candidate = _selectionPopupValues[i];
                    var y = i * 38f - _selectionPopupScroll.y;
                    var rowRect = new Rect(0f, y, viewRect.width, 36f);
                    if (rowRect.yMax < -2f || rowRect.y > viewRect.height + 2f)
                        continue;

                    var hovered = e != null && rowRect.Contains(e.mousePosition);
                    var selected = Equals(candidate, currentValue) ||
                                   string.Equals(
                                       candidate != null ? candidate.ToString() : string.Empty,
                                       currentValue != null ? currentValue.ToString() : string.Empty,
                                       StringComparison.Ordinal);

                    if (hovered || selected)
                        DrawRoundedFillApprox(
                            rowRect,
                            selected
                                ? SettingsUiTheme.Colors.PopupSelectedSurface
                                : SettingsUiTheme.Colors.PopupHoverSurface,
                            4f);
                    if (selected)
                        DrawSolidRect(new Rect(rowRect.x + 1f, rowRect.y + 7f, 2f, rowRect.height - 14f), GetInterfaceAccentColor(0.92f));

                    if (selected)
                        GUI.Label(
                            new Rect(rowRect.x + 10f, rowRect.y, 20f, rowRect.height),
                            "✓",
                            _valueLabelStyle);

                    var candidateLabel = _selectionPopupFormatter != null
                        ? _selectionPopupFormatter(_selectionPopupEntry, candidate)
                        : (candidate != null ? FormatEnumDisplayValue(candidate) : string.Empty);
                    GUI.Label(
                        new Rect(rowRect.x + 34f, rowRect.y, rowRect.width - 44f, rowRect.height),
                        candidateLabel ?? string.Empty,
                        _valueLabelStyle);

                    if (GUI.Button(rowRect, GUIContent.none, GUIStyle.none))
                    {
                        if (_selectionPopupEntry.SettingType == typeof(string))
                            _selectionPopupEntry.BoxedValue = candidate != null ? candidate.ToString() : string.Empty;
                        else
                            _selectionPopupEntry.BoxedValue = candidate;

                        try { Plugin.SaveConfig(); } catch { }
                        CloseSelectionPopup();
                        break;
                    }
                }
            }
            finally
            {
                GUI.EndGroup();
            }
        }
    }
}
