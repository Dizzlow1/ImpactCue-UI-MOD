using System;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue;

internal static partial class StandaloneSettingsWindow
{
    private enum HudPage { Layout, Ammo, Alerts, Appearance }
    private static HudPage _hudPage;
    private static HudPage? _nextHudPage;
    private static bool _sampleLowAmmo;
    private static bool _pendingHudDetails;
    private static float _detailsSince;
    private static float _widestHudPart;
    private static GUIStyle _measuredPartStyle;
    private static string _measuredPartLanguage;

    private static void DrawTacticalHudInspectorPage(float width)
    {
        var preset = Plugin.PlayerStatusHudPreset?.Value ?? CompactHudPreset.Default;
        if (_tacticalHudLastPreset != preset)
        {
            _hudPage = HudPage.Layout;
            _nextHudPage = null;
            _tacticalHudLastPreset = preset;
            _tacticalHudSelectedElement = string.Empty;
            _tacticalHudAdvancedOpen = _pendingHudDetails = false;
        }

        var rebuild = _tacticalHudBindingPreset != preset || TacticalHudElementBuffer.Count == 0;
        if (rebuild)
        {
            BuildTacticalHudElementBuffer(preset);
            _tacticalHudBindingPreset = preset;
        }
        EnsureTacticalHudSelectedElement();
        if (rebuild || _measuredPartStyle != _dropdownValueStyle || _measuredPartLanguage != LocalizationManager.ActiveLanguageCode)
        {
            _widestHudPart = 0;
            _measuredPartStyle = _dropdownValueStyle;
            _measuredPartLanguage = LocalizationManager.ActiveLanguageCode;
            foreach (var item in TacticalHudElementBuffer)
                _widestHudPart = Mathf.Max(_widestHudPart, MeasureGuiTextWidth(_dropdownValueStyle, GetTacticalHudElementDisplayName(item.Name)));
        }

        var available = Mathf.Max(200f, width - 32f);
        bool showHealthGroup = preset == CompactHudPreset.Default && Plugin.StatusShowHealth != null;
        var layout = new ClassicHudLayout(available, GetInterfaceFontScale(),
            TacticalHudElementBuffer.Count + (showHealthGroup ? 1 : 0), _widestHudPart);
        if (Event.current.type == EventType.Layout && _nextHudPage.HasValue)
        {
            _hudPage = _nextHudPage.Value;
            _nextHudPage = null;
            _detailsSince = Time.unscaledTime;
        }
        if (Event.current.type == EventType.Layout && _pendingHudDetails)
        {
            _pendingHudDetails = false;
            _tacticalHudAdvancedOpen = !_tacticalHudAdvancedOpen;
            _detailsSince = Time.unscaledTime;
            if (_tacticalHudAdvancedOpen)
                _settingsScroll.y = Mathf.Max(0, layout.Height - _settingsViewportHeightForCulling + 218f);
            else
                _settingsScroll.y = 0;
        }

        var area = GUILayoutUtility.GetRect(available, layout.Height, GUILayout.Width(available), GUILayout.Height(layout.Height));
        GUI.BeginGroup(area);
        try
        {
            DrawHudBasicSettings(layout, preset);
            DrawHudVisibility(layout, showHealthGroup);
            DrawHudSample(layout, preset);
        }
        finally { GUI.EndGroup(); }

        if (_tacticalHudAdvancedOpen)
        {
            var progress = MotionProgress(_detailsSince, .18f);
            GUILayout.Space(12f + (1f - progress) * 8f);
            GUILayout.BeginVertical(_cardStyle);
            try
            {
                _tacticalHudInspectorStackedControls = available < 710f || GetInterfaceFontScale() > 1.15f;
                DrawHudDetailTabs(available - 32f);
                GUILayout.Space(12f);
                if (_hudPage == HudPage.Layout)
                {
                    DrawTacticalHudElementButtons(available - 32f);
                    DrawTacticalHudSelectedElementCard(preset);
                }
                else DrawTacticalHudAdvancedSettings(preset);
            }
            finally
            {
                _tacticalHudInspectorStackedControls = false;
                GUILayout.EndVertical();
            }
        }
        GUILayout.Space(12f);
    }

    private static void DrawHudDetailTabs(float width)
    {
        var columns = width >= 485f * GetInterfaceFontScale() ? 4 : 2;
        var height = ClassicHudLayout.PartHeight + (columns == 4 ? 0 : ClassicHudLayout.PartStride);
        var area = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
        for (int i = 0; i < 4; i++)
        {
            var rect = ClassicHudLayout.Part(area, i, columns);
            var page = (HudPage)i;
            var label = page switch
            {
                HudPage.Layout => MenuLabel("Layout", "配置"),
                HudPage.Ammo => MenuLabel("Ammo", "残弾"),
                HudPage.Alerts => MenuLabel("Warnings", "警告"),
                _ => MenuLabel("Appearance", "外観")
            };
            if (DrawSubcategoryTab(rect, label, page == _hudPage, label) && page != _hudPage)
                _nextHudPage = page;
        }
    }

    private static void DrawTacticalHudElementButtons(float width)
    {
        int count = TacticalHudElementBuffer.Count;
        if (count == 0) return;
        int columns = ClassicHudLayout.PartColumns(width, _widestHudPart, GetInterfaceFontScale());
        var height = ((count + columns - 1) / columns) * ClassicHudLayout.PartStride;
        var area = GUILayoutUtility.GetRect(width, height, GUILayout.Width(width), GUILayout.Height(height));
        for (int i = 0; i < count; i++)
        {
            var item = TacticalHudElementBuffer[i];
            var label = GetTacticalHudElementDisplayName(item.Name);
            if (item.Visible?.BoxedValue is false)
                label += "  " + LocalizationManager.GetUiText("settings.value.off", "OFF");
            var rect = ClassicHudLayout.Part(area, i, columns);
            if (DrawSubcategoryTab(rect, label, item.Name == _tacticalHudSelectedElement, item.Name))
                _tacticalHudSelectedElement = item.Name;
        }
    }

    private static void HudCard(Rect rect, float heading, MenuIcon icon, string title, float reserved = 0)
    {
        if (Event.current.type != EventType.Repaint) return;
        DrawRoundedFillApprox(rect, SettingsUiTheme.Colors.CardSurface, 12f);
        var textWidth = rect.width - 34f - reserved;
        var x = rect.x + ClassicHudLayout.Inset;
        if (textWidth >= 126f)
        {
            MenuGlyph(icon, new Rect(x, rect.y + heading * .5f - 8f, 17f, 17f), SettingsUiTheme.Colors.TextSecondary);
            x += 25f;
            textWidth -= 25f;
        }
        DrawFittedMenuLabel(new Rect(x, rect.y + 2f, textWidth, heading - 2f),
            title, _hudHeadingStyle);
    }

    private static void DrawHudBasicSettings(ClassicHudLayout layout, CompactHudPreset preset)
    {
        var rect = layout.Settings;
        HudCard(rect, layout.Heading, MenuIcon.Layers, MenuLabel("Preset", "プリセット"));
        var row = new Rect(rect.x + ClassicHudLayout.Inset, rect.y + layout.Heading, rect.width - 34f, ClassicHudLayout.PickerHeight);
        DrawTacticalHudPresetSelector(row, preset);
        row.y = row.yMax + 8f;
        row.height = layout.Row;
        DrawHudSwitch(row, MenuLabel("Enable HUD", "HUDを表示"), Plugin.PlayerStatusHudEnabled);
        row.y = row.yMax + 5f;
        row.height = layout.Row + 31f;
        DrawHudPercentSlider(row, MenuLabel("HUD scale", "HUDサイズ"), Plugin.PlayerStatusHudScale);
        row.y = row.yMax;
        DrawHudPercentSlider(row, MenuLabel("Opacity", "不透明度"), Plugin.PlayerStatusHudOpacity);
        row.y = row.yMax;
        row.height = layout.Row;
        DrawHudSwitch(row, MenuLabel("Move individually", "個別に移動"), Plugin.StatusIndependentElementLayout);
        row.y = row.yMax + 5f;
        if (Event.current.type == EventType.Repaint)
        {
            var hover = GUI.enabled && row.Contains(Event.current.mousePosition);
            DrawRoundedFillApprox(row, hover ? SettingsUiTheme.Colors.ControlSurfaceHover : SettingsUiTheme.Colors.ControlSurface, 8f);
            MenuGlyph(MenuIcon.Sliders, new Rect(row.x + 11, row.center.y - 8, 16, 16), SettingsUiTheme.Colors.TextSecondary);
            DrawFittedMenuLabel(new Rect(row.x + 34, row.y, row.width - 66, row.height),
                MenuLabel("More options", "詳細設定"), _dropdownValueStyle);
            DrawMenuChevron(new Rect(row.xMax - 30, row.y, 24, row.height), _tacticalHudAdvancedOpen, SettingsUiTheme.Colors.TextSecondary);
        }
        if (GUI.Button(row, GUIContent.none, GUIStyle.none)) _pendingHudDetails = true;
    }

    private static void DrawHudPercentSlider(Rect row, string label, ConfigEntryBase entry)
    {
        if (entry == null || !TryGetRange(entry, out var min, out var max)) return;
        float value = GetRawFloatValue(entry, 1f);
        var track = new Rect(row.x, row.yMax - 33f, row.width, 30f);
        var updated = DrawRangeAt(track, entry, value, min, max, false);
        if (Mathf.Abs(updated - value) > .00001f)
        {
            updated = Mathf.Clamp(Mathf.Round(updated * 100f) * .01f, min, max);
            if (Mathf.Abs(updated - value) > .00001f) entry.BoxedValue = updated;
        }
        FinishSliderConfigBatchIfNeeded(entry);
        if (Event.current.type != EventType.Repaint) return;
        var number = new Rect(row.xMax - 80f, row.y, 80f, 30f);
        PaintNumberField(entry, updated, number, _sliderNumericFieldStyle);
        DrawFittedMenuLabel(new Rect(row.x, row.y, row.width - 88f, 30f), label, _dropdownValueStyle);
    }

    private static void DrawHudHover(Rect row)
    {
        if (Event.current.type == EventType.Repaint && GUI.enabled && row.Contains(Event.current.mousePosition))
            DrawRoundedFillApprox(new Rect(row.x - 5f, row.y + 2f, row.width + 10f, row.height - 4f), SettingsUiTheme.Colors.ControlSurface, 7f);
    }

    private static void DrawHudSwitch(Rect row, string label, ConfigEntryBase entry)
    {
        if (entry == null) return;
        DrawHudHover(row);
        DrawFittedMenuLabel(new Rect(row.x, row.y, row.width - 46f, row.height), label, _dropdownValueStyle);
        DrawToggleAt(entry, row, true);
    }

    private static void DrawHudVisibility(ClassicHudLayout layout, bool showHealthGroup)
    {
        HudCard(layout.Elements, layout.Heading, MenuIcon.Grid, MenuLabel("Elements", "表示項目"));
        if (showHealthGroup)
            DrawHudSwitch(layout.Element(0), MenuLabel("Health", "体力表示"), Plugin.StatusShowHealth);
        var previous = GUI.enabled;
        try
        {
            for (var i = 0; i < TacticalHudElementBuffer.Count; i++)
            {
                var item = TacticalHudElementBuffer[i];
                GUI.enabled = previous && (!showHealthGroup || Plugin.StatusShowHealth.Value ||
                    item.Name is not ("Health Bar" or "Health Value"));
                DrawHudSwitch(layout.Element(i + (showHealthGroup ? 1 : 0)), GetTacticalHudElementDisplayName(item.Name), item.Visible);
            }
        }
        finally { GUI.enabled = previous; }
    }

    private static void DrawHudSample(ClassicHudLayout layout, CompactHudPreset preset)
    {
        var rect = layout.Preview;
        bool enabled = Plugin.PlayerStatusHudEnabled?.Value != false;
        var actionWidth = Mathf.Min(rect.width * .48f, Mathf.Max(92f, MeasureGuiTextWidth(_dropdownValueStyle, MenuLabel("Low ammo", "残弾わずか")) + 38f));
        HudCard(rect, layout.Heading, MenuIcon.Eye, MenuLabel("Preview", "プレビュー"), enabled ? actionWidth + 9 : 0);
        if (enabled)
        {
            var toggle = new Rect(rect.xMax - actionWidth - 14f, rect.y + (layout.Heading - 28f) * .5f, actionWidth, 28f);
            if (Event.current.type == EventType.Repaint)
            {
                var active = _sampleLowAmmo;
                var hover = GUI.enabled && toggle.Contains(Event.current.mousePosition);
                var normal = hover ? SettingsUiTheme.Colors.ControlSurfaceHover : SettingsUiTheme.Colors.ControlSurface;
                DrawRoundedFillApprox(toggle, active ? Color.Lerp(normal, GetInterfaceAccentColor(), .26f) : normal, 8);
                MenuGlyph(active ? MenuIcon.Check : MenuIcon.AlertTriangle,
                    new Rect(toggle.x + 9f, toggle.center.y - 7f, 14, 14), active ? Color.white : SettingsUiTheme.Colors.TextSecondary);
                DrawFittedMenuLabel(new Rect(toggle.x + 28f, toggle.y, toggle.width - 34f, toggle.height),
                    MenuLabel("Low ammo", "残弾わずか"), _dropdownValueStyle);
            }
            if (GUI.Button(toggle, GUIContent.none, GUIStyle.none)) _sampleLowAmmo = !_sampleLowAmmo;
        }
        if (Event.current.type != EventType.Repaint) return;
        var viewport = new Rect(rect.x + 16f, rect.y + layout.Heading, rect.width - 32f, rect.height - layout.Heading - 15f);
        DrawRoundedFillApprox(viewport, SettingsUiTheme.Colors.WindowSurface, 9f);
        if (!enabled)
            GUI.Label(viewport, MenuLabel("HUD is off", "HUDはオフです"), _valueLabelStyle);
        else
            DrawPresetSample(viewport, preset, false);
    }
}
