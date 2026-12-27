using System.Collections.Generic;
using System.IO;
using UnityEngine;
using BepInEx.Configuration;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private const string MagazineHudTextureResourceName = "ImpactCue.MagazineHud.MagazineWhite.png";
        private static GUIStyle _magazineHudTitleStyle;
        private static GUIStyle _magazineHudRowStyle;
        private static Texture2D _magazineHudTexture;
        private static bool _magazineHudTextureLoadAttempted;
        private static readonly List<string> MagazineHudRowText = new List<string>(12);
        private static readonly List<MagazineHudRecord> MagazineHudVisibleRecords = new List<MagazineHudRecord>(12);
        private static readonly MagazineHudRecord[] MagazineHudPreviewRecords =
        {
            new MagazineHudRecord { Ammo = 30, Capacity = 30, ItemId = "preview-1", TemplateId = "preview" },
            new MagazineHudRecord { Ammo = 22, Capacity = 30, ItemId = "preview-2", TemplateId = "preview" },
            new MagazineHudRecord { Ammo = 14, Capacity = 30, ItemId = "preview-3", TemplateId = "preview" },
            new MagazineHudRecord { Ammo = 5, Capacity = 30, ItemId = "preview-4", TemplateId = "preview" }
        };
        private static int _magazineHudTextSignature = int.MinValue;
        private static int _magazineHudTitleCount = -1;
        private static string _magazineHudTitleText = "MAGS 0";
        private static readonly GUIContent MagazineHudMeasureContent = new GUIContent();

        private static void DrawMagazineHud(bool editing, bool previewing)
        {
            if (Plugin.MagazineHudEnabled != null && !Plugin.MagazineHudEnabled.Value)
                return;

            if (!previewing && !HudTelemetryRuntime.CanRenderTacticalHudNow)
                return;

            var livePreview = previewing && HudTelemetryRuntime.CanRenderTacticalHudNow &&
                HudTelemetryRuntime.Snapshot.WeaponValid;
            IReadOnlyList<MagazineHudRecord> records = previewing && !livePreview
                ? MagazineHudPreviewRecords
                : ReadMagazineHudRecordsForRender();
            var hideEmpty = Plugin.MagazineHudHideEmpty != null && Plugin.MagazineHudHideEmpty.Value;
            var limit = Plugin.MagazineHudMaxVisible != null ? Plugin.MagazineHudMaxVisible.Value : 12;
            HudSupplementPolicy.SelectMagazines(records, MagazineHudVisibleRecords, hideEmpty, limit);
            if (livePreview && MagazineHudVisibleRecords.Count == 0)
                HudSupplementPolicy.SelectMagazines(MagazineHudPreviewRecords, MagazineHudVisibleRecords, hideEmpty, limit);
            records = MagazineHudVisibleRecords;
            var showEquipped = Plugin.MagazineHudShowEquipped != null && Plugin.MagazineHudShowEquipped.Value &&
                (previewing || HudTelemetryRuntime.MagazineHudHasEquippedMagazine);
            var showLoose = Plugin.MagazineHudShowLooseAmmo != null && Plugin.MagazineHudShowLooseAmmo.Value &&
                (previewing || HudTelemetryRuntime.Snapshot.WeaponValid);
            if (records.Count == 0 && !showEquipped && !showLoose)
                return;

            EnsureMagazineHudStyles();
            EnsureMagazineHudTexture();

            var hasSpare = records.Count > 0;
            var showTitle = hasSpare && (Plugin.MagazineHudShowTitle == null || Plugin.MagazineHudShowTitle.Value);
            var showNumbers = Plugin.MagazineHudShowNumbers == null || Plugin.MagazineHudShowNumbers.Value;
            RefreshMagazineHudTextCache(records, showTitle, showNumbers);

            var localScale = Plugin.MagazineHudScale != null
                ? HudScaleLimits.Clamp(Plugin.MagazineHudScale.Value, HudScaleLimits.TacticalOverallMin, HudScaleLimits.TacticalOverallMax)
                : 1.00f;
            var scale = GetScreenScale() * Mathf.Max(0.1f, Plugin.GlobalHudScale.Value) * localScale;
            var opacity = (Plugin.MagazineHudOpacity != null
                ? Mathf.Clamp01(Plugin.MagazineHudOpacity.Value)
                : 0.90f) * _frameGlobalOpacity;

            const int maxVisibleMagazines = 12;
            var maxColumns = Plugin.MagazineHudColumns != null ? Mathf.Clamp(Plugin.MagazineHudColumns.Value, 1, 6) : 6;
            var visibleCount = Mathf.Min(records.Count, maxVisibleMagazines);
            var columns = visibleCount > 0 ? Mathf.Min(visibleCount, maxColumns) : 0;
            var rows = Mathf.Max(1, Mathf.CeilToInt(visibleCount / (float)maxColumns));

            _magazineHudTitleStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(9f * scale));
            _magazineHudRowStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10f * scale));
            MagazineHudMeasureContent.text = showTitle ? _magazineHudTitleText : string.Empty;
            var titleTextSize = showTitle
                ? _magazineHudTitleStyle.CalcSize(MagazineHudMeasureContent)
                : new Vector2(0f, 0f);
            MagazineHudMeasureContent.text = "888";
            var numberTextHeight = showNumbers
                ? _magazineHudRowStyle.CalcSize(MagazineHudMeasureContent).y
                : 0f;

            var paddingX = 8f * scale;
            var paddingTop = 6f * scale;
            var paddingBottom = 7f * scale;
            var titleHeight = showTitle
                ? Mathf.Max(13f * scale, titleTextSize.y + Mathf.Max(1f, scale))
                : 0f;
            var titleGap = showTitle ? 4f * scale : 0f;
            var cellWidth = 30f * scale;
            var cellGap = 6f * scale;
            var rowGap = 4f * scale;
            var magazineWidth = 20f * scale;
            var magazineHeight = 30f * scale;
            var valueHeight = showNumbers
                ? Mathf.Max(13f * scale, numberTextHeight + Mathf.Max(1f, scale))
                : 0f;
            var iconValueGap = showNumbers ? 2f * scale : 0f;
            var cellHeight = magazineHeight + iconValueGap + valueHeight;

            var spareWidth = columns * cellWidth + Mathf.Max(0, columns - 1) * cellGap;
            var contentWidth = showTitle
                ? Mathf.Max(spareWidth, titleTextSize.x + 4f * scale)
                : spareWidth;
            var spareStartX = 0f;
            var width = paddingX * 2f + contentWidth;
            var height = paddingTop + titleHeight + titleGap + rows * cellHeight + Mathf.Max(0, rows - 1) * rowGap + paddingBottom;

            var x = Mathf.Clamp01(Plugin.MagazineHudX != null ? Plugin.MagazineHudX.Value : 0.887f) * Screen.width;
            var y = Mathf.Clamp01(Plugin.MagazineHudY != null ? Plugin.MagazineHudY.Value : 0.735f) * Screen.height;
            x = Mathf.Clamp(x, 0f, Mathf.Max(0f, Screen.width - width));
            y = Mathf.Clamp(y, 0f, Mathf.Max(0f, Screen.height - height));
            var bounds = new Rect(x, y, width, height);

            if (hasSpare && (Plugin.MagazineHudShowBackground == null || Plugin.MagazineHudShowBackground.Value))
            {
                var backgroundOpacity = Plugin.MagazineHudBackgroundOpacity != null
                    ? Mathf.Clamp01(Plugin.MagazineHudBackgroundOpacity.Value)
                    : 0.22f;
                if (backgroundOpacity > 0f)
                    DrawSolid(bounds, new Color(0.018f, 0.022f, 0.028f, backgroundOpacity * opacity));
            }
            if (hasSpare && Plugin.MagazineHudShowFrame != null && Plugin.MagazineHudShowFrame.Value)
                DrawOutlineRect(bounds, Mathf.Max(1f, 0.8f * scale), new Color(1f, 1f, 1f, 0.085f * opacity));
            if (showTitle)
            {
                DrawSolid(
                    new Rect(x + paddingX, y + paddingTop + titleHeight + 1f * scale, contentWidth, Mathf.Max(1f, 0.8f * scale)),
                    new Color(1f, 1f, 1f, 0.10f * opacity));
            }

            var titleOffset = new Vector2(
                GetMagazineHudOffset(Plugin.MagazineHudTitleOffsetX) * scale,
                GetMagazineHudOffset(Plugin.MagazineHudTitleOffsetY) * scale);
            var numberOffset = new Vector2(
                GetMagazineHudOffset(Plugin.MagazineHudNumbersOffsetX) * scale,
                GetMagazineHudOffset(Plugin.MagazineHudNumbersOffsetY) * scale);

            Rect? titleBounds = null;
            if (showTitle)
            {
                var titleRect = new Rect(x + paddingX + titleOffset.x, y + paddingTop - 1f * scale + titleOffset.y, contentWidth, titleHeight);
                titleBounds = titleRect;
                DrawLabelWithShadow(
                    titleRect,
                    _magazineHudTitleText,
                    _magazineHudTitleStyle,
                    new Color(1f, 1f, 1f, 0.68f * opacity),
                    opacity,
                    Mathf.Max(1f, scale));
            }

            var contentY = y + paddingTop + titleHeight + titleGap;
            var normalMagazineColor = Plugin.MagazineHudColor != null ? Plugin.MagazineHudColor.Value : Color.white;
            var magazineWarningEnabled = Plugin.MagazineHudWarningEnabled != null && Plugin.MagazineHudWarningEnabled.Value;
            var magazineWarningThreshold = Plugin.MagazineHudWarningThresholdPercent != null
                ? Plugin.MagazineHudWarningThresholdPercent.Value : 25f;
            var warningMagazineColor = Plugin.MagazineHudWarningColor != null
                ? Plugin.MagazineHudWarningColor.Value : new Color(1f, 0.22f, 0.18f, 1f);
            Rect? numbersGroupBounds = null;
            for (var i = 0; i < visibleCount; i++)
            {
                var column = i % maxColumns;
                var row = i / maxColumns;
                var cellX = x + paddingX + spareStartX + column * (cellWidth + cellGap);
                var cellY = contentY + row * (cellHeight + rowGap);
                var magazineX = cellX + (cellWidth - magazineWidth) * 0.5f;
                var magazineRect = new Rect(magazineX, cellY, magazineWidth, magazineHeight);

                var magazineColor = normalMagazineColor;
                if (magazineWarningEnabled && LowAmmoWarningPolicy.IsBelowThreshold(
                        records[i].Ammo, records[i].Capacity, magazineWarningThreshold))
                    magazineColor = warningMagazineColor;
                DrawMagazineHudTexture(magazineRect, records[i].Fill01, opacity, scale, magazineColor);

                if (showNumbers)
                {
                    var valueRect = new Rect(
                        cellX - 2f * scale + numberOffset.x,
                        cellY + magazineHeight + iconValueGap + numberOffset.y,
                        cellWidth + 4f * scale,
                        valueHeight);
                    DrawLabelWithShadow(
                        valueRect,
                        MagazineHudRowText[i],
                        _magazineHudRowStyle,
                        GetMagazineHudTint(magazineColor, 0.94f * opacity),
                        opacity,
                        Mathf.Max(1f, scale));

                    if (numbersGroupBounds.HasValue)
                    {
                        var union = numbersGroupBounds.Value;
                        numbersGroupBounds = Rect.MinMaxRect(
                            Mathf.Min(union.xMin, valueRect.xMin),
                            Mathf.Min(union.yMin, valueRect.yMin),
                            Mathf.Max(union.xMax, valueRect.xMax),
                            Mathf.Max(union.yMax, valueRect.yMax));
                    }
                    else
                    {
                        numbersGroupBounds = valueRect;
                    }
                }
            }

            Rect? equippedBounds = null;
            Rect? looseBounds = null;
            if (showEquipped)
            {
                var widgetScale = GetScreenScale() * Mathf.Max(0.1f, Plugin.GlobalHudScale.Value) *
                    (Plugin.MagazineHudEquippedScale != null ? Plugin.MagazineHudEquippedScale.Value : 1f);
                widgetScale = Mathf.Max(0.1f, widgetScale);
                _magazineHudRowStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10f * widgetScale));
                var equippedTextHeight = Mathf.Max(14f * widgetScale,
                    _magazineHudRowStyle.fontSize + Mathf.Max(3f, widgetScale * 3f));
                var widgetBounds = GetMagazineWidgetBounds(Plugin.MagazineHudEquippedX, Plugin.MagazineHudEquippedY,
                    42f * widgetScale, 32f * widgetScale + equippedTextHeight, 0.840f, 0.735f);
                equippedBounds = widgetBounds;
                var amount = previewing ? 25 : HudTelemetryRuntime.Snapshot.MagazineAmmo;
                var capacity = previewing ? 30 : HudTelemetryRuntime.Snapshot.MagazineCapacity;
                var equippedColor = normalMagazineColor;
                if (magazineWarningEnabled && LowAmmoWarningPolicy.IsBelowThreshold(
                        amount, capacity, magazineWarningThreshold))
                    equippedColor = warningMagazineColor;
                var imageRect = new Rect(widgetBounds.x + 11f * widgetScale,
                    widgetBounds.y, 20f * widgetScale, 30f * widgetScale);
                DrawMagazineHudTexture(imageRect, capacity > 0 ? (float)amount / capacity : 0f,
                    opacity, widgetScale, equippedColor);
                var valueRect = new Rect(widgetBounds.x, widgetBounds.y + 32f * widgetScale,
                    widgetBounds.width, equippedTextHeight);
                DrawLabelWithShadow(valueRect, "[" + Mathf.Max(0, amount) + "]",
                    _magazineHudRowStyle, GetMagazineHudTint(equippedColor, 0.94f * opacity),
                    opacity, Mathf.Max(1f, widgetScale));
            }

            if (showLoose)
            {
                var widgetScale = GetScreenScale() * Mathf.Max(0.1f, Plugin.GlobalHudScale.Value) *
                    (Plugin.MagazineHudLooseScale != null ? Plugin.MagazineHudLooseScale.Value : 1f);
                widgetScale = Mathf.Max(0.1f, widgetScale);
                _magazineHudRowStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10f * widgetScale));
                var looseTextHeight = Mathf.Max(24f * widgetScale,
                    _magazineHudRowStyle.fontSize + Mathf.Max(3f, widgetScale * 3f));
                var widgetBounds = GetMagazineWidgetBounds(Plugin.MagazineHudLooseX, Plugin.MagazineHudLooseY,
                    42f * widgetScale, looseTextHeight, 0.965f, 0.735f);
                looseBounds = widgetBounds;
                var amount = previewing ? 120 : HudTelemetryRuntime.MagazineHudLooseAmmo;
                _magazineHudRowStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10f * widgetScale));
                DrawLabelWithShadow(widgetBounds, Mathf.Max(0, amount).ToString(), _magazineHudRowStyle,
                    GetMagazineHudTint(normalMagazineColor, 0.94f * opacity),
                    opacity, Mathf.Max(1f, widgetScale));
            }

            if (editing)
            {
                if (hasSpare)
                {
                    DrawEditOutline(bounds, scale);
                    DrawElementLabel(
                        new Vector2(bounds.center.x, bounds.y - 9f * scale),
                        "MAGAZINE HUD",
                        scale);
                }

                if (showTitle && titleBounds.HasValue)
                {
                    DrawEditOutline(titleBounds.Value, Mathf.Max(0.8f, scale * 0.9f));
                    DrawElementLabel(new Vector2(titleBounds.Value.center.x, titleBounds.Value.y - 8f * scale), "MAG TITLE", Mathf.Max(0.75f, scale));
                    HandleFeedElementDrag(
                        titleBounds.Value,
                        DragTarget.MagazineHudTitle,
                        Plugin.MagazineHudTitleOffsetX,
                        Plugin.MagazineHudTitleOffsetY,
                        Plugin.MagazineHudScale,
                        scale,
                        "13.9");
                }

                if (showNumbers && numbersGroupBounds.HasValue)
                {
                    DrawEditOutline(numbersGroupBounds.Value, Mathf.Max(0.8f, scale * 0.9f));
                    DrawElementLabel(new Vector2(numbersGroupBounds.Value.center.x, numbersGroupBounds.Value.y - 8f * scale), "MAG NUMBERS", Mathf.Max(0.75f, scale));
                    HandleFeedElementDrag(
                        numbersGroupBounds.Value,
                        DragTarget.MagazineHudNumbers,
                        Plugin.MagazineHudNumbersOffsetX,
                        Plugin.MagazineHudNumbersOffsetY,
                        Plugin.MagazineHudScale,
                        scale,
                        "13.9");
                }

                if (equippedBounds.HasValue)
                {
                    var widgetScale = GetScreenScale() * Mathf.Max(0.1f, Plugin.GlobalHudScale.Value) *
                        (Plugin.MagazineHudEquippedScale != null ? Plugin.MagazineHudEquippedScale.Value : 1f);
                    DrawEditOutline(equippedBounds.Value, Mathf.Max(0.8f, widgetScale));
                    DrawElementLabel(new Vector2(equippedBounds.Value.center.x,
                        equippedBounds.Value.y - 9f * widgetScale), "EQUIPPED MAG", Mathf.Max(0.75f, widgetScale));
                    HandlePlayerStatusElementDrag(equippedBounds.Value, DragTarget.MagazineHudEquipped,
                        Plugin.MagazineHudEquippedX, Plugin.MagazineHudEquippedY,
                        Plugin.MagazineHudEquippedScale, "13.9");
                }
                if (looseBounds.HasValue)
                {
                    var widgetScale = GetScreenScale() * Mathf.Max(0.1f, Plugin.GlobalHudScale.Value) *
                        (Plugin.MagazineHudLooseScale != null ? Plugin.MagazineHudLooseScale.Value : 1f);
                    DrawEditOutline(looseBounds.Value, Mathf.Max(0.8f, widgetScale));
                    DrawElementLabel(new Vector2(looseBounds.Value.center.x,
                        looseBounds.Value.y - 9f * widgetScale), "AMMO COUNT", Mathf.Max(0.75f, widgetScale));
                    HandlePlayerStatusElementDrag(looseBounds.Value, DragTarget.MagazineHudLooseAmmo,
                        Plugin.MagazineHudLooseX, Plugin.MagazineHudLooseY,
                        Plugin.MagazineHudLooseScale, "13.9");
                }

                if (hasSpare)
                    HandlePlayerStatusElementDrag(
                        bounds,
                        DragTarget.MagazineHud,
                        Plugin.MagazineHudX,
                        Plugin.MagazineHudY,
                        Plugin.MagazineHudScale,
                        null);
            }
        }

        private static Rect GetMagazineWidgetBounds(ConfigEntry<float> xEntry, ConfigEntry<float> yEntry,
            float width, float height, float defaultX, float defaultY)
        {
            var x = Mathf.Clamp01(xEntry != null ? xEntry.Value : defaultX) * Screen.width;
            var y = Mathf.Clamp01(yEntry != null ? yEntry.Value : defaultY) * Screen.height;
            x = Mathf.Clamp(x, 0f, Mathf.Max(0f, Screen.width - width));
            y = Mathf.Clamp(y, 0f, Mathf.Max(0f, Screen.height - height));
            return new Rect(x, y, width, height);
        }

        private static float GetMagazineHudOffset(ConfigEntry<float> entry)
        {
            return entry != null ? Mathf.Clamp(entry.Value, -600f, 600f) : 0f;
        }

        private static Color GetMagazineHudTint(Color color, float opacity)
        {
            return new Color(color.r, color.g, color.b, color.a * opacity);
        }

        private static void DrawMagazineHudTexture(Rect rect, float fill01, float opacity, float scale, Color color)
        {
            if (_magazineHudTexture == null)
                return;

            fill01 = Mathf.Clamp01(fill01);
            var previousColor = GUI.color;
            var shadowOffset = Mathf.Max(1f, 1.1f * scale);

            DrawHudImageOutlineOnly(rect, _magazineHudTexture, ScaleMode.StretchToFill, true, opacity);

            GUI.color = new Color(0f, 0f, 0f, 0.18f * opacity);
            GUI.DrawTexture(new Rect(rect.x + shadowOffset, rect.y + shadowOffset, rect.width, rect.height), _magazineHudTexture, ScaleMode.StretchToFill, true);

            GUI.color = GetMagazineHudTint(color, 0.20f * opacity);
            GUI.DrawTexture(rect, _magazineHudTexture, ScaleMode.StretchToFill, true);

            if (fill01 > 0f)
            {
                var fillHeight = rect.height * fill01;
                var fillRect = new Rect(rect.x, rect.yMax - fillHeight, rect.width, fillHeight);
                GUI.color = GetMagazineHudTint(color, 0.95f * opacity);
                GUI.DrawTextureWithTexCoords(
                    fillRect,
                    _magazineHudTexture,
                    new Rect(0f, 0f, 1f, fill01),
                    true);
            }

            GUI.color = GetMagazineHudTint(color, 0.16f * opacity);
            GUI.DrawTexture(new Rect(rect.x - 0.5f * scale, rect.y - 0.5f * scale, rect.width + 1f * scale, rect.height + 1f * scale), _magazineHudTexture, ScaleMode.StretchToFill, true);
            GUI.color = previousColor;
        }

        private static void EnsureMagazineHudTexture()
        {
            if (_magazineHudTexture != null || _magazineHudTextureLoadAttempted)
                return;

            _magazineHudTextureLoadAttempted = true;
            try
            {
                var assembly = typeof(ImpactGui).Assembly;
                using (var stream = assembly.GetManifestResourceStream(MagazineHudTextureResourceName))
                {
                    if (stream == null)
                    {
                        Plugin.Log?.LogWarning("ImpactCue: embedded Magazine HUD texture is missing: " + MagazineHudTextureResourceName);
                        return;
                    }

                    using (var memory = new MemoryStream())
                    {
                        stream.CopyTo(memory);
                        var bytes = memory.ToArray();
                        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
                        {
                            name = "ImpactCue_MagazineHud_White",
                            filterMode = FilterMode.Bilinear,
                            wrapMode = TextureWrapMode.Clamp,
                            hideFlags = HideFlags.HideAndDontSave
                        };

                        if (!ImageConversion.LoadImage(texture, bytes, true) || texture.width < 2 || texture.height < 2)
                        {
                            Object.Destroy(texture);
                            Plugin.Log?.LogWarning("ImpactCue: embedded Magazine HUD texture could not be decoded.");
                            return;
                        }

                        _magazineHudTexture = texture;
                    }
                }
            }
            catch (System.Exception ex)
            {
                Plugin.Debug("Magazine HUD texture load failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static IReadOnlyList<MagazineHudRecord> ReadMagazineHudRecordsForRender()
        {
            return HudTelemetryRuntime.MagazineHudRecords;
        }

        private static void RefreshMagazineHudTextCache(IReadOnlyList<MagazineHudRecord> records, bool refreshTitle, bool refreshNumbers)
        {
            var visibleCount = Mathf.Min(records.Count, 12);
            if (refreshTitle && visibleCount != _magazineHudTitleCount)
            {
                _magazineHudTitleCount = visibleCount;
                _magazineHudTitleText = "MAGS " + visibleCount;
            }

            if (!refreshNumbers)
                return;

            unchecked
            {
                var signature = records.Count;
                for (var i = 0; i < records.Count; i++)
                    signature = signature * 397 ^ records[i].Ammo;

                if (signature == _magazineHudTextSignature)
                    return;

                _magazineHudTextSignature = signature;
                MagazineHudRowText.Clear();

                const int maxVisibleMagazines = 12;
                var visible = Mathf.Min(records.Count, maxVisibleMagazines);
                for (var i = 0; i < visible; i++)
                    MagazineHudRowText.Add(Mathf.Max(0, records[i].Ammo).ToString());
            }
        }

        private static void EnsureMagazineHudStyles()
        {
            if (_magazineHudTitleStyle == null)
            {
                _magazineHudTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Clip
                };
            }

            if (_magazineHudRowStyle == null)
            {
                _magazineHudRowStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    clipping = TextClipping.Clip
                };
            }
        }
    }
}
