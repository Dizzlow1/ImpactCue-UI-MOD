using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private sealed class NumericPaintedField
        {
            internal ConfigEntryBase Entry;
            internal string Key;
            internal Rect ScreenRect;
            internal Rect HitRect;
            internal Rect LocalRect;
            internal Rect WindowRect;
            internal Vector2 Scroll;
            internal GUIStyle Style;
            internal Vector2 ContentOffset;
            internal string Search;
            internal string Category;
            internal SettingsMajorCategoryId Major;
            internal bool HudEditor;
        }

        private static readonly List<NumericPaintedField> NumericPaintedFields = new List<NumericPaintedField>(64);
        private static readonly List<NumericPaintedField> NumericFieldPool = new List<NumericPaintedField>(64);
        private static readonly NumericTextBuffer NumericInput = new NumericTextBuffer();
        private static readonly GUIContent NumericInputContent = new GUIContent();
        private static bool _numericInputDragging;
        private static bool _numericInputClearNativeFocus;
        private static float _numericInputScrollX;
        private static float _numericInputCaretAt;
        private static int _numericInputPaintFrame = -1;

        internal static void HandleNumericInputEvent()
        {
            var e = Event.current;
            if (e == null) return;
            if (!_open && !_hudEditorOpen)
            {
                if (_activeNumericEditEntry != null) CommitActiveNumericEdit();
                NumericPaintedFields.Clear();
                return;
            }
            if (e.type == EventType.Repaint)
            {
                NumericPaintedFields.Clear();
                _numericInputPaintFrame = Time.frameCount;
                return;
            }
            if (e.type == EventType.Layout || e.type == EventType.Used) return;

            if (!GUI.enabled || Previewing || _profilesOpen || HasOpenColorPicker ||
                (_interfacePreferencesOpen && (_fontPickerOpen || _preferencePage != PreferencePage.Display)) ||
                HasOpenSettingContextMenu || HasOpenSelectionPopup || SearchSuggestionsVisible())
            {
                if (_activeNumericEditEntry != null) CommitActiveNumericEdit();
                return;
            }

            if (e.type == EventType.MouseDown)
            {
                var mouse = GUIUtility.GUIToScreenPoint(e.mousePosition);
                var field = FindNumericPaintedField(mouse);
                if (e.button != 0 || field == null)
                {
                    if (_activeNumericEditEntry != null) CommitActiveNumericEdit();
                    return;
                }
                bool starting = !ReferenceEquals(_activeNumericEditEntry, field.Entry);
                if (starting)
                {
                    if (_activeNumericEditEntry != null) CommitActiveNumericEdit();
                    var value = Convert.ToDouble(field.Entry.BoxedValue, System.Globalization.CultureInfo.InvariantCulture);
                    BeginNumericEdit(field.Entry, field.Key, value);
                    NumericEditBuffers.TryGetValue(field.Key, out var text);
                    if (UsesPercentField(field.Entry))
                    {
                        text = text?.TrimEnd('%') ?? string.Empty;
                        NumericEditBuffers[field.Key] = text;
                    }
                    NumericInput.Reset(text);
                    _numericInputScrollX = 0f;
                    _numericInputClearNativeFocus = true;
                }
                if (e.clickCount > 1 || (starting && UsesPercentField(field.Entry))) NumericInput.SelectAll();
                else NumericInput.Move(NumericCursorAt(field, mouse), e.shift);
                _numericInputDragging = true;
                _numericInputCaretAt = Time.realtimeSinceStartup;
                e.Use();
                return;
            }

            if (_activeNumericEditEntry == null) return;
            if (e.type == EventType.MouseDrag && _numericInputDragging)
            {
                var field = NumericPaintedFields.Find(f => ReferenceEquals(f.Entry, _activeNumericEditEntry));
                if (field != null)
                    NumericInput.Move(NumericCursorAt(field, GUIUtility.GUIToScreenPoint(e.mousePosition)), true);
                _numericInputCaretAt = Time.realtimeSinceStartup;
                e.Use();
                return;
            }
            if (e.type == EventType.MouseUp && _numericInputDragging)
            {
                _numericInputDragging = false;
                e.Use();
                return;
            }
            if (e.type != EventType.KeyDown) return;

            var modifier = e.control || e.command;
            if (e.keyCode == KeyCode.Escape) CancelActiveNumericEdit(true);
            else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Tab)
                CommitActiveNumericEdit();
            else if (modifier && e.keyCode == KeyCode.A) NumericInput.SelectAll();
            else if (modifier && (e.keyCode == KeyCode.C || e.keyCode == KeyCode.X))
            {
                GUIUtility.systemCopyBuffer = NumericInput.Selected;
                if (e.keyCode == KeyCode.X && NumericInput.Cursor != NumericInput.Anchor) NumericInput.Delete(false);
            }
            else if (modifier && e.keyCode == KeyCode.V)
                NumericInput.Insert(GUIUtility.systemCopyBuffer, _activeNumericEditEntry.SettingType == typeof(int));
            else if (e.keyCode == KeyCode.Backspace) NumericInput.Delete(true);
            else if (e.keyCode == KeyCode.Delete) NumericInput.Delete(false);
            else if (e.keyCode == KeyCode.Home) NumericInput.Move(0, e.shift);
            else if (e.keyCode == KeyCode.End) NumericInput.Move(NumericInput.Text.Length, e.shift);
            else if (e.keyCode == KeyCode.LeftArrow)
                NumericInput.Move(modifier ? 0 : (!e.shift && NumericInput.Cursor != NumericInput.Anchor ? NumericInput.Start : NumericInput.Cursor - 1), e.shift);
            else if (e.keyCode == KeyCode.RightArrow)
                NumericInput.Move(modifier ? NumericInput.Text.Length : (!e.shift && NumericInput.Cursor != NumericInput.Anchor ? NumericInput.End : NumericInput.Cursor + 1), e.shift);
            else if (!modifier && !e.alt && e.character != '\0' && !char.IsControl(e.character))
                NumericInput.Insert(e.character.ToString(), _activeNumericEditEntry.SettingType == typeof(int));

            if (_activeNumericEditEntry != null)
                NumericEditBuffers[_activeNumericEditKey] = NumericInput.Text;
            _numericInputCaretAt = Time.realtimeSinceStartup;
            e.Use();
        }

        private static NumericPaintedField FindNumericPaintedField(Vector2 mouse)
        {
            if (_layoutDirty || _windowMoving || _windowResizing || Time.frameCount - _numericInputPaintFrame > 2)
                return null;
            for (var i = NumericPaintedFields.Count - 1; i >= 0; i--)
            {
                var f = NumericPaintedFields[i];
                var preferenceField = ReferenceEquals(f.Entry, Plugin.UiFontScale);
                if (preferenceField != _interfacePreferencesOpen) continue;
                if (f.HudEditor ? !_hudEditorOpen : !_open) continue;
                if (f.WindowRect != (f.HudEditor ? _hudEditorRect : _windowRect)) continue;
                if (f.Scroll != (preferenceField ? _interfacePreferencesScroll : f.HudEditor ? _hudEditorScroll : _settingsScroll)) continue;
                if (f.Search != (f.HudEditor ? _hudEditorSearch : _search) ||
                    f.Category != _selectedCategory || f.Major != _selectedMajorCategory) continue;
                if (f.HitRect.width > 0f && f.HitRect.height > 0f && f.HitRect.Contains(mouse)) return f;
            }
            return null;
        }

        private static int NumericCursorAt(NumericPaintedField field, Vector2 screenMouse)
        {
            var local = new Vector2(
                field.LocalRect.x + (screenMouse.x - field.ScreenRect.x) * field.LocalRect.width / Mathf.Max(1f, field.ScreenRect.width),
                field.LocalRect.y + (screenMouse.y - field.ScreenRect.y) * field.LocalRect.height / Mathf.Max(1f, field.ScreenRect.height));
            var previous = field.Style.contentOffset;
            try
            {
                field.Style.contentOffset = field.ContentOffset;
                NumericInputContent.text = NumericInput.Text;
                return field.Style.GetCursorStringIndex(field.LocalRect, NumericInputContent, local);
            }
            finally { field.Style.contentOffset = previous; }
        }

        private static void PaintNumericInput(ConfigEntryBase entry, string key,
            Rect rect, GUIStyle style, string buffer, bool active)
        {
            if (active && _numericInputClearNativeFocus)
            {
                GUIUtility.keyboardControl = 0;
                _numericInputClearNativeFocus = false;
            }
            NumericInputContent.text = active ? NumericInput.Text : buffer;
            var previousOffset = style.contentOffset;
            try
            {
                if (active)
                {
                    style.contentOffset = previousOffset + new Vector2(_numericInputScrollX, 0f);
                    var caret = style.GetCursorPixelPosition(rect, NumericInputContent, NumericInput.Cursor);
                    var left = rect.x + style.padding.left;
                    var right = rect.xMax - style.padding.right - 1f;
                    if (caret.x < left) _numericInputScrollX += left - caret.x;
                    else if (caret.x > right) _numericInputScrollX -= caret.x - right;
                    style.contentOffset = previousOffset + new Vector2(_numericInputScrollX, 0f);
                }
                var hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
                style.Draw(rect, NumericInputContent, hover, false, false, active);
                if (active)
                {
                    var a = style.GetCursorPixelPosition(rect, NumericInputContent, NumericInput.Start);
                    var b = style.GetCursorPixelPosition(rect, NumericInputContent, NumericInput.End);
                    var minX = rect.x + style.padding.left;
                    var maxX = rect.xMax - style.padding.right;
                    var textHeight = Mathf.Min(style.lineHeight, rect.height - 4f);
                    if (NumericInput.Start != NumericInput.End)
                        DrawSolidRect(new Rect(Mathf.Clamp(a.x, minX, maxX), a.y,
                            Mathf.Max(0f, Mathf.Clamp(b.x, minX, maxX) - Mathf.Clamp(a.x, minX, maxX)), textHeight),
                            new Color(0.3f, 0.6f, 1f, 0.32f));
                    if ((Time.realtimeSinceStartup - _numericInputCaretAt) % 1f < 0.55f)
                    {
                        var caret = style.GetCursorPixelPosition(rect, NumericInputContent, NumericInput.Cursor);
                        DrawSolidRect(new Rect(Mathf.Clamp(caret.x, minX, maxX), caret.y, 1f, textHeight), Color.white);
                    }
                }
                if (GUI.enabled)
                {
                    var screen = GUIUtility.GUIToScreenRect(rect);
                    var hud = !_open && _hudEditorOpen;
                    var index = NumericPaintedFields.Count;
                    if (index == NumericFieldPool.Count) NumericFieldPool.Add(new NumericPaintedField());
                    var field = NumericFieldPool[index];
                    field.Entry = entry; field.Key = key;
                    field.LocalRect = rect; field.ScreenRect = screen; field.HitRect = screen;
                    field.Style = style; field.ContentOffset = style.contentOffset; field.HudEditor = hud;
                    field.WindowRect = hud ? _hudEditorRect : _windowRect;
                    field.Scroll = ReferenceEquals(entry, Plugin.UiFontScale) ? _interfacePreferencesScroll : hud ? _hudEditorScroll : _settingsScroll;
                    field.Search = hud ? _hudEditorSearch : _search;
                    field.Category = _selectedCategory; field.Major = _selectedMajorCategory;
                    NumericPaintedFields.Add(field);
                }
            }
            finally { style.contentOffset = previousOffset; }
        }

        private static void ClipNumericInputViewport(int first)
        {
            if (Event.current == null || Event.current.type != EventType.Repaint) return;
            ClipNumericFields(first, GUIUtility.GUIToScreenRect(GUILayoutUtility.GetLastRect()));
        }

        private static void ClipNumericFields(int first, Rect viewport)
        {
            for (var i = first; i < NumericPaintedFields.Count; i++)
            {
                var f = NumericPaintedFields[i];
                var left = Mathf.Max(f.HitRect.xMin, viewport.xMin);
                var top = Mathf.Max(f.HitRect.yMin, viewport.yMin);
                f.HitRect = new Rect(left, top, Mathf.Max(0f, Mathf.Min(f.HitRect.xMax, viewport.xMax) - left),
                    Mathf.Max(0f, Mathf.Min(f.HitRect.yMax, viewport.yMax) - top));
            }
        }
    }
}
