using System;
using System.IO;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static void DrawCrosshairPresetButton(ConfigEntryBase entry, object[] values)
        {
            if (entry == null)
                return;

            var rect = GUILayoutUtility.GetRect(160f, 58f, GUILayout.ExpandWidth(true), GUILayout.Height(58f));
            var hovered = GUI.enabled && Event.current != null && rect.Contains(Event.current.mousePosition);
            var popupOpen = ReferenceEquals(_selectionPopupEntry, entry);
            var currentPreset = entry.BoxedValue is CrosshairPreset preset ? preset : CrosshairPreset.ClassicCross;

            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                var fill = popupOpen ? SettingsUiTheme.Colors.SelectedSurface :
                    hovered ? SettingsUiTheme.Colors.ControlSurfaceHover : SettingsUiTheme.Colors.ControlSurface;
                DrawRoundedFillApprox(rect, fill, 8f);

                var previewRect = new Rect(rect.x + 8f, rect.y + 5f, 48f, 48f);
                DrawRoundedFillApprox(previewRect, new Color(0.02f, 0.025f, 0.034f, 0.98f), 5f);
                var crosshairColor = Plugin.CrosshairColor != null ? Plugin.CrosshairColor.Value : Color.white;
                var rotation = Plugin.CrosshairRotation != null ? Plugin.CrosshairRotation.Value : 0f;

                string title;
                string detail;
                if (currentPreset == CrosshairPreset.UserImage)
                {
                    var fileName = Plugin.CrosshairImageFile != null ? Plugin.CrosshairImageFile.Value : string.Empty;
                    if (ExternalCrosshairManager.TryGetTexture(fileName, out var imageTexture) && imageTexture != null)
                        DrawExternalImageThumbnail(new Rect(previewRect.x + 4f, previewRect.y + 4f, 40f, 40f), imageTexture, crosshairColor, rotation);
                    else
                        GUI.Label(new Rect(previewRect.x, previewRect.y, previewRect.width, previewRect.height), "?", _arrowButtonStyle);

                    title = string.IsNullOrWhiteSpace(fileName)
                        ? LocalizationManager.GetUiText("crosshair.gallery.type_image", "Image")
                        : ExternalCrosshairManager.GetDisplayName(fileName);
                    var extension = string.Empty;
                    try { extension = Path.GetExtension(fileName).TrimStart('.').ToUpperInvariant(); } catch { }
                    var imageLabel = LocalizationManager.GetUiText("crosshair.gallery.type_image", "Image");
                    detail = string.IsNullOrWhiteSpace(extension) ? imageLabel : imageLabel + " · " + extension;
                }
                else
                {
                    CrosshairAssets.DrawThumbnail(new Rect(previewRect.x + 4f, previewRect.y + 4f, 40f, 40f), currentPreset, crosshairColor, rotation);
                    title = CrosshairAssets.GetDisplayName(currentPreset);
                    var favorite = Plugin.IsCrosshairFavorite(currentPreset);
                    var favoriteLabel = LocalizationManager.GetUiText("crosshair.gallery.favorite", "Favorite");
                    var manualLabel = LocalizationManager.GetUiText("crosshair.gallery.type_manual", "Manual");
                    var presetLabel = LocalizationManager.GetUiText("crosshair.gallery.type_preset", "Preset");
                    detail = currentPreset == CrosshairPreset.Custom
                        ? (favorite ? "★ " + favoriteLabel + " · " + manualLabel : manualLabel)
                        : (favorite ? "★ " + favoriteLabel : presetLabel);
                }

                GUI.Label(
                    new Rect(rect.x + 68f, rect.y + 5f, rect.width - 102f, 26f),
                    title,
                    _valueLabelStyle);
                GUI.Label(
                    new Rect(rect.x + 68f, rect.y + 30f, rect.width - 102f, 20f),
                    detail,
                    _smallStyle);
                DrawMenuChevron(new Rect(rect.xMax - 26, rect.y, 18, rect.height), popupOpen, SettingsUiTheme.Colors.TextSecondary);
            }

            var e = Event.current;
            if (GUI.enabled && e != null && e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition))
            {
                if (popupOpen)
                {
                    CloseSelectionPopup();
                }
                else
                {
                    ExternalCrosshairManager.Refresh();
                    OpenSelectionPopup(entry, rect, values, CrosshairSelectionFormatter);
                }

                e.Use();
            }
        }

        private static string FormatCrosshairSelectionValue(ConfigEntryBase entry, object candidate)
        {
            return candidate is CrosshairPreset value
                ? CrosshairAssets.GetDisplayName(value)
                : candidate != null ? candidate.ToString() : string.Empty;
        }

        private static void DrawCrosshairPresetGalleryPopup(Rect full)
        {
            GUI.Label(
                new Rect(18f, 8f, full.width - 138f, 22f),
                LocalizationManager.GetUiText("crosshair.gallery.title", "CROSSHAIR PRESETS"),
                _sectionCaptionStyle);

            var sourceTemplate = LocalizationManager.GetUiText(
                "crosshair.gallery.source",
                "CUSTOM IMAGES · {count} · {formats} · {folder}");
            var sourceText = (sourceTemplate ?? string.Empty)
                .Replace("{count}", ExternalCrosshairManager.Count.ToString())
                .Replace("{formats}", ExternalCrosshairManager.SupportedFormatsLabel)
                .Replace("{folder}", "Crosshairs/");
            GUI.Label(new Rect(18f, 30f, full.width - 138f, 18f), sourceText, _smallStyle);

            var refreshRect = new Rect(full.width - 110f, 12f, 92f, 28f);
            DrawRoundedFillApprox(refreshRect, new Color(1f, 1f, 1f, 0.055f), 5f);
            GUI.Label(
                refreshRect,
                LocalizationManager.GetUiText("crosshair.gallery.refresh", "REFRESH"),
                _miniButtonStyle);
            var e = Event.current;
            if (e != null && e.type == EventType.MouseDown && e.button == 0 && refreshRect.Contains(e.mousePosition))
            {
                ExternalCrosshairManager.Refresh();
                _selectionPopupScroll = Vector2.zero;
                e.Use();
            }

            var viewRect = new Rect(12f, 54f, full.width - 24f, full.height - 66f);
            const float gap = 8f;
            const float preferredCellWidth = 112f;
            var columns = Mathf.Clamp(
                Mathf.FloorToInt((viewRect.width + gap) / (preferredCellWidth + gap)),
                1,
                4);

            const float cellHeight = 112f;

            var builtInCount = 0;
            for (var i = 0; i < _selectionPopupValues.Count; i++)
            {
                if (_selectionPopupValues[i] is CrosshairPreset preset && preset != CrosshairPreset.UserImage)
                    builtInCount++;
            }

            var totalItems = builtInCount + ExternalCrosshairManager.Count;
            var rows = Mathf.CeilToInt(totalItems / (float)columns);
            var contentHeight = rows * cellHeight + Mathf.Max(0, rows - 1) * gap;
            if (ExternalCrosshairManager.Count == 0)
                contentHeight += 54f;
            var maxScroll = Mathf.Max(0f, contentHeight - viewRect.height);
            _selectionPopupScroll.y = Mathf.Clamp(_selectionPopupScroll.y, 0f, maxScroll);

            if (e != null && e.type == EventType.ScrollWheel && viewRect.Contains(e.mousePosition))
            {
                _selectionPopupScroll.y = Mathf.Clamp(_selectionPopupScroll.y + e.delta.y * 24f, 0f, maxScroll);
                e.Use();
            }

            if (maxScroll > 0)
            {
                DrawMenuScrollbar(new Rect(viewRect.xMax - 14, viewRect.y, 14, viewRect.height), maxScroll);
                viewRect.width -= 20;
            }
            var cellWidth = Mathf.Max(1f, (viewRect.width - gap * (columns - 1)) / columns);
            GUI.BeginGroup(viewRect);
            try
            {
                var current = _selectionPopupEntry != null && _selectionPopupEntry.BoxedValue is CrosshairPreset selectedPreset
                    ? selectedPreset
                    : CrosshairPreset.ClassicCross;
                var tint = Plugin.CrosshairColor != null ? Plugin.CrosshairColor.Value : Color.white;
                var galleryIndex = 0;

                for (var i = 0; i < _selectionPopupValues.Count; i++)
                {
                    if (!(_selectionPopupValues[i] is CrosshairPreset preset) || preset == CrosshairPreset.UserImage)
                        continue;

                    var cell = GetCrosshairGalleryCell(galleryIndex++, columns, cellWidth, cellHeight, gap);
                    if (cell.yMax < 0f || cell.y > viewRect.height)
                        continue;
                    DrawBuiltInCrosshairCell(cell, preset, current, tint, e);
                }

                var selectedFile = Plugin.CrosshairImageFile != null ? Plugin.CrosshairImageFile.Value : string.Empty;
                for (var imageIndex = 0; imageIndex < ExternalCrosshairManager.Count; imageIndex++)
                {
                    var fileName = ExternalCrosshairManager.GetNameAt(imageIndex);
                    var cell = GetCrosshairGalleryCell(galleryIndex++, columns, cellWidth, cellHeight, gap);
                    if (cell.yMax < 0f || cell.y > viewRect.height)
                        continue;
                    DrawExternalCrosshairCell(cell, fileName, current, selectedFile, tint, e);
                }

                if (ExternalCrosshairManager.Count == 0 && viewRect.height > 70f)
                {
                    var emptyTemplate = LocalizationManager.GetUiText(
                        "crosshair.gallery.empty",
                        "No custom images found. Add files to {folder}, then press Refresh.");
                    var emptyText = (emptyTemplate ?? string.Empty).Replace("{folder}", "Crosshairs/");
                    var hintRect = new Rect(10f, contentHeight - 48f - _selectionPopupScroll.y, viewRect.width - 20f, 40f);
                    GUI.Label(hintRect, emptyText, _smallStyle);
                }
            }
            finally
            {
                GUI.EndGroup();
            }
        }

        private static Rect GetCrosshairGalleryCell(int index, int columns, float cellWidth, float cellHeight, float gap)
        {
            var column = index % columns;
            var row = index / columns;
            return new Rect(
                column * (cellWidth + gap),
                row * (cellHeight + gap) - _selectionPopupScroll.y,
                cellWidth,
                cellHeight);
        }

        private static void DrawBuiltInCrosshairCell(
            Rect cell,
            CrosshairPreset preset,
            CrosshairPreset current,
            Color tint,
            Event e)
        {
            var hovered = e != null && cell.Contains(e.mousePosition);
            var selected = preset == current;
            var fill = selected
                ? new Color(1f, 1f, 1f, 0.10f)
                : hovered ? new Color(1f, 1f, 1f, 0.065f) : new Color(1f, 1f, 1f, 0.025f);
            DrawRoundedFillApprox(cell, selected ? SettingsUiTheme.Colors.SelectedSurface : fill, 8f);
            if (selected)
                MenuGlyph(MenuIcon.Check, new Rect(cell.x + 5, cell.y + 5, 16, 16), GetInterfaceAccentColor());

            var thumb = new Rect(cell.center.x - 34f, cell.y + 9f, 68f, 68f);
            CrosshairAssets.DrawThumbnail(thumb, preset, tint, 0f);
            GUI.Label(
                new Rect(cell.x + 6f, cell.y + 79f, cell.width - 12f, 26f),
                CrosshairAssets.GetDisplayName(preset),
                _smallStyle);

            var favorite = Plugin.IsCrosshairFavorite(preset);
            var starRect = new Rect(cell.xMax - 27f, cell.y + 5f, 22f, 22f);
            var previousColor = GUI.color;
            try
            {
                GUI.color = favorite
                    ? new Color(0.43f, 0.72f, 1.00f, 1f)
                    : new Color(0.72f, 0.74f, 0.80f, hovered ? 0.92f : 0.64f);
                GUI.Label(starRect, favorite ? "★" : "☆", _arrowButtonStyle);
            }
            finally
            {
                GUI.color = previousColor;
            }

            if (e != null && e.type == EventType.MouseDown && e.button == 0 && starRect.Contains(e.mousePosition))
            {
                Plugin.ToggleCrosshairFavorite(preset);
                e.Use();
            }
            else if (e != null && e.type == EventType.MouseDown && e.button == 0 && cell.Contains(e.mousePosition))
            {
                _selectionPopupEntry.BoxedValue = preset;
                try { Plugin.SaveConfig(); } catch { }
                ImpactGui.PreviewCrosshair(2.25f);
                e.Use();
            }
        }

        private static void DrawExternalCrosshairCell(
            Rect cell,
            string fileName,
            CrosshairPreset current,
            string selectedFile,
            Color tint,
            Event e)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return;

            var hovered = e != null && cell.Contains(e.mousePosition);
            var selected = current == CrosshairPreset.UserImage &&
                           string.Equals(selectedFile, fileName, StringComparison.OrdinalIgnoreCase);
            var fill = selected
                ? new Color(1f, 1f, 1f, 0.10f)
                : hovered ? new Color(1f, 1f, 1f, 0.065f) : new Color(1f, 1f, 1f, 0.025f);
            DrawRoundedFillApprox(cell, selected ? SettingsUiTheme.Colors.SelectedSurface : fill, 8f);
            if (selected)
                MenuGlyph(MenuIcon.Check, new Rect(cell.x + 5, cell.y + 5, 16, 16), GetInterfaceAccentColor());

            var thumb = new Rect(cell.center.x - 34f, cell.y + 7f, 68f, 68f);
            var validImage = ExternalCrosshairManager.TryGetTexture(fileName, out var texture) && texture != null;
            if (validImage)
                DrawExternalImageThumbnail(thumb, texture, tint, 0f);
            else
                GUI.Label(thumb, "×", _arrowButtonStyle);

            GUI.Label(
                new Rect(cell.x + 6f, cell.y + 77f, cell.width - 12f, 20f),
                ExternalCrosshairManager.GetDisplayName(fileName),
                _smallStyle);

            var extension = string.Empty;
            try { extension = Path.GetExtension(fileName).TrimStart('.').ToUpperInvariant(); } catch { }
            var typeText = validImage
                ? LocalizationManager.GetUiText("crosshair.gallery.type_image", "Image") +
                  (string.IsNullOrWhiteSpace(extension) ? string.Empty : " · " + extension)
                : LocalizationManager.GetUiText("crosshair.gallery.invalid", "INVALID");
            GUI.Label(
                new Rect(cell.x + 6f, cell.y + 94f, cell.width - 12f, 16f),
                typeText,
                _smallStyle);

            if (e != null && e.type == EventType.MouseDown && e.button == 0 && cell.Contains(e.mousePosition))
            {
                if (validImage)
                {
                    Plugin.SelectExternalCrosshair(fileName);
                    ImpactGui.PreviewCrosshair(2.25f);
                }
                e.Use();
            }
        }

        private static void DrawExternalImageThumbnail(Rect rect, Texture2D texture, Color tint, float rotation)
        {
            if (texture == null || rect.width <= 0f || rect.height <= 0f)
                return;

            var width = Mathf.Max(1f, texture.width);
            var height = Mathf.Max(1f, texture.height);
            var max = Mathf.Max(width, height);
            var drawWidth = rect.width * width / max;
            var drawHeight = rect.height * height / max;
            var drawRect = new Rect(
                rect.center.x - drawWidth * 0.5f,
                rect.center.y - drawHeight * 0.5f,
                drawWidth,
                drawHeight);

            var previousColor = GUI.color;
            var previousMatrix = GUI.matrix;
            try
            {
                GUI.color = tint;
                if (Mathf.Abs(rotation) > 0.01f)
                    GUIUtility.RotateAroundPivot(rotation, rect.center);
                GUI.DrawTexture(drawRect, texture, ScaleMode.ScaleToFit, true);
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
            }
        }
    }
}
