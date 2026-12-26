using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private struct TacticalHudElementBinding
        {
            internal string Name;
            internal ConfigEntryBase Visible;
            internal ConfigEntryBase X;
            internal ConfigEntryBase Y;
            internal ConfigEntryBase Scale;
            internal ConfigEntryBase Opacity;
        }

        private struct TacticalHudPreviewCanvas
        {
            internal Rect Rect;
            internal float Scale;

            internal Rect Map(float x, float y, float width, float height)
            {
                return new Rect(
                    Rect.x + x * Scale,
                    Rect.y + y * Scale,
                    width * Scale,
                    height * Scale);
            }
        }

        private struct TacticalHudPreviewElementLayout
        {
            internal Rect Rect;
            internal float Scale;

            internal Rect Map(float x, float y, float width, float height)
            {
                return new Rect(
                    Rect.x + x * Scale,
                    Rect.y + y * Scale,
                    width * Scale,
                    height * Scale);
            }
        }

        private static readonly List<TacticalHudElementBinding> TacticalHudElementBuffer =
            new List<TacticalHudElementBinding>(12);
        private static readonly Dictionary<string, TacticalHudElementBinding> TacticalHudElementMap =
            new Dictionary<string, TacticalHudElementBinding>(StringComparer.Ordinal);

        private static string _tacticalHudSelectedElement = string.Empty;
        private static bool _tacticalHudAdvancedOpen;
        private static bool _tacticalHudPresetListOpen;
        private static bool _tacticalHudInspectorStackedControls;
        private static CompactHudPreset _tacticalHudLastPreset = (CompactHudPreset)(-1);
        private static CompactHudPreset _tacticalHudBindingPreset = (CompactHudPreset)(-1);
        private static GUIStyle _tacticalHudPreviewTextStyle;
        private static Texture2D _tacticalHudPreviewWeaponTexture;
        private static bool _tacticalHudPreviewWeaponTextureResolved;

        private static void ResetTacticalHudInspectorState()
        {
            TacticalHudElementBuffer.Clear();
            TacticalHudElementMap.Clear();
            _tacticalHudSelectedElement = string.Empty;
            _tacticalHudAdvancedOpen = false;
            _tacticalHudPresetListOpen = false;
            _tacticalHudInspectorStackedControls = false;
            _tacticalHudLastPreset = (CompactHudPreset)(-1);
            _tacticalHudBindingPreset = (CompactHudPreset)(-1);
            _tacticalHudPreviewTextStyle = null;

            _tacticalHudPreviewWeaponTexture = null;
            _tacticalHudPreviewWeaponTextureResolved = false;
        }

        private static bool IsCompactHudInspectorSubcategory(string categoryId)
        {
            if (string.IsNullOrEmpty(categoryId))
                return false;

            switch (categoryId)
            {
                case "hud_elements":
                case "hud_appearance":
                case "hud_advanced":
                case "default_hud":
                case "tactical_glass":
                case "combat_strip":
                    return true;
                default:
                    return false;
            }
        }

        private static string NormalizeTacticalHudSubcategory(string categoryId)
        {
            return IsCompactHudInspectorSubcategory(categoryId) ? "hud_general" : categoryId;
        }

        private static void DrawTacticalHudInspectorPage(float width)
        {
            EnsureStyles();

            var preset = Plugin.PlayerStatusHudPreset != null
                ? Plugin.PlayerStatusHudPreset.Value
                : CompactHudPreset.Default;

            if (_tacticalHudLastPreset != preset)
            {
                _tacticalHudLastPreset = preset;
                _tacticalHudSelectedElement = string.Empty;
            }

            if (_tacticalHudBindingPreset != preset || TacticalHudElementBuffer.Count == 0)
            {
                BuildTacticalHudElementBuffer(preset);
                _tacticalHudBindingPreset = preset;
            }
            EnsureTacticalHudSelectedElement();

            var twoColumn = width >= 900f && GetInterfaceFontScale() <= 1.16f;
            if (twoColumn)
            {
                GUILayout.BeginHorizontal();
                try
                {
                    GUILayout.BeginVertical(GUILayout.Width(Mathf.Max(330f, width * 0.40f)));
                    try
                    {
                        _tacticalHudInspectorStackedControls = true;
                        DrawTacticalHudOverviewCard(preset);
                        GUILayout.Space(10f);
                        DrawTacticalHudSelectedElementCard(preset);
                    }
                    finally
                    {
                        _tacticalHudInspectorStackedControls = false;
                        GUILayout.EndVertical();
                    }

                    GUILayout.Space(10f);

                    GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                    try
                    {
                        DrawTacticalHudPreviewCard(preset);
                    }
                    finally
                    {
                        GUILayout.EndVertical();
                    }
                }
                finally
                {
                    GUILayout.EndHorizontal();
                }
            }
            else
            {
                DrawTacticalHudOverviewCard(preset);
                GUILayout.Space(10f);
                DrawTacticalHudPreviewCard(preset);
                GUILayout.Space(10f);
                DrawTacticalHudSelectedElementCard(preset);
            }

            GUILayout.Space(10f);
            DrawTacticalHudAdvancedSection(preset);
            GUILayout.Space(12f);
        }

        private static void DrawTacticalHudOverviewCard(CompactHudPreset preset)
        {
            GUILayout.BeginVertical(_cardStyle);
            try
            {
                GUILayout.Space(8f);
                GUILayout.Label(LocalizationManager.GetUiText("tactical_inspector.preset", "PRESET"), _sectionCaptionStyle);
                GUILayout.Space(5f);
                DrawTacticalHudPresetSelector(preset);

                GUILayout.Space(12f);
                DrawInspectorUiControlRow("enabled", "Enabled", Plugin.PlayerStatusHudEnabled, "Show the selected Tactical HUD preset in raid.");
                DrawInspectorUiControlRow("hud_scale", "HUD Scale", Plugin.PlayerStatusHudScale, "Overall size multiplier for the selected preset.");
                DrawInspectorUiControlRow("hud_opacity", "HUD Opacity", Plugin.PlayerStatusHudOpacity, "Overall opacity before global HUD opacity.");
                DrawInspectorUiControlRow("separate_elements", "Separate Elements", Plugin.StatusIndependentElementLayout, "Move and resize individual HUD elements independently in HUD Edit Mode.");
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        private static void DrawTacticalHudPreviewCard(CompactHudPreset preset)
        {
            GUILayout.BeginVertical(_cardStyle);
            try
            {
                GUILayout.Space(8f);
                GUILayout.BeginHorizontal();
                try
                {
                    GUILayout.Label(LocalizationManager.GetUiText("tactical_inspector.live_preview", "LIVE PREVIEW"), _sectionCaptionStyle, GUILayout.ExpandWidth(true));
                    GUILayout.Label(LocalizationManager.GetUiText("whats_new.beta", "BETA"), _advancedBadgeStyle, GUILayout.Width(50f), GUILayout.Height(22f));
                    GUILayout.Space(8f);
                    GUILayout.Label(FormatEnumDisplayValue(preset).ToUpperInvariant(), _smallStyle, GUILayout.Width(150f));
                }
                finally
                {
                    GUILayout.EndHorizontal();
                }

                GUILayout.Space(6f);
                DrawTacticalHudPreview(preset);
                GUILayout.Space(8f);

                if (!string.IsNullOrEmpty(_tacticalHudSelectedElement))
                {
                    var accent = GetInterfaceAccentColor();
                    var selectedRect = GUILayoutUtility.GetRect(1f, 24f, GUILayout.ExpandWidth(true), GUILayout.Height(24f));
                    if (Event.current == null || Event.current.type == EventType.Repaint)
                    {
                        DrawRoundedPanelApprox(
                            selectedRect,
                            new Color(accent.r, accent.g, accent.b, 0.07f),
                            new Color(accent.r, accent.g, accent.b, 0.22f),
                            SettingsUiTheme.Metrics.RadiusSmall);
                    }
                    GUI.Label(
                        new Rect(selectedRect.x + 9f, selectedRect.y, selectedRect.width - 18f, selectedRect.height),
                        LocalizationManager.GetUiText("tactical_inspector.selected", "SELECTED") + "  ·  " + GetTacticalHudElementDisplayName(_tacticalHudSelectedElement),
                        _smallStyle);
                    GUILayout.Space(6f);
                }

                GUILayout.Label(LocalizationManager.GetUiText("tactical_inspector.preview_hint", "Click a preview item or an element button to edit it."), _descriptionStyle);
                GUILayout.Space(8f);
                DrawTacticalHudElementButtons();
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        private static void DrawTacticalHudSelectedElementCard(CompactHudPreset preset)
        {
            if (!TryGetSelectedTacticalHudElement(out var selected))
                return;

            GUILayout.BeginVertical(_cardStyle);
            try
            {
                GUILayout.Space(8f);
                GUILayout.Label(LocalizationManager.GetUiText("tactical_inspector.selected_element", "SELECTED ELEMENT"), _sectionCaptionStyle);
                GUILayout.Space(2f);
                GUILayout.Label(GetTacticalHudElementDisplayName(selected.Name), _titleStyle);
                GUILayout.Space(8f);

                DrawInspectorUiControlRow("visible", "Visible", selected.Visible, "Visibility control used by this element.");
                DrawInspectorControlRow(LocalizationManager.GetUiText("tactical_inspector.position_x", "Position X"), selected.X, GetPositionHelpText(preset, true));
                DrawInspectorControlRow(LocalizationManager.GetUiText("tactical_inspector.position_y", "Position Y"), selected.Y, GetPositionHelpText(preset, false));
                DrawInspectorUiControlRow("scale", "Scale", selected.Scale, "Independent size multiplier for this element.");
                DrawInspectorUiControlRow("opacity", "Opacity", selected.Opacity, "Independent opacity multiplier for this element.");

                GUILayout.Space(6f);
                if (_tacticalHudInspectorStackedControls)
                {
                    if (DrawActionButton(LocalizationManager.GetUiText("tactical_inspector.reset_element", "RESET ELEMENT"), ActionButtonKind.Standard, 34f, "tactical-hud-reset-element"))
                        ResetTacticalHudElement(selected);
                    GUILayout.Space(5f);
                    if (DrawActionButton(LocalizationManager.GetUiText("tactical_inspector.reset_preset_layout", "RESET PRESET LAYOUT"), ActionButtonKind.Standard, 34f, "tactical-hud-reset-layout"))
                        Plugin.ResetStatusElementLayout();
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    try
                    {
                        if (DrawActionButton(LocalizationManager.GetUiText("tactical_inspector.reset_element", "RESET ELEMENT"), ActionButtonKind.Standard, 34f, "tactical-hud-reset-element"))
                            ResetTacticalHudElement(selected);
                        GUILayout.Space(8f);
                        if (DrawActionButton(LocalizationManager.GetUiText("tactical_inspector.reset_preset_layout", "RESET PRESET LAYOUT"), ActionButtonKind.Standard, 34f, "tactical-hud-reset-layout"))
                            Plugin.ResetStatusElementLayout();
                    }
                    finally
                    {
                        GUILayout.EndHorizontal();
                    }
                }
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        private static void DrawTacticalHudAdvancedSection(CompactHudPreset preset)
        {
            if (DrawActionButton(
                LocalizationManager.GetUiText("tactical_inspector.advanced", "ADVANCED") + (_tacticalHudAdvancedOpen ? "  ▲" : "  ▼"),
                ActionButtonKind.Standard,
                34f,
                "tactical-hud-advanced"))
            {
                _tacticalHudAdvancedOpen = !_tacticalHudAdvancedOpen;
            }

            if (!_tacticalHudAdvancedOpen)
                return;

            GUILayout.Space(8f);
            GUILayout.BeginVertical(_cardStyle);
            try
            {
                GUILayout.Space(8f);
                GUILayout.Label(LocalizationManager.GetUiText("tactical_inspector.advanced", "ADVANCED"), _sectionCaptionStyle);
                GUILayout.Space(6f);
                DrawTacticalHudAdvancedSettings(preset);
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        private static void DrawTacticalHudPresetSelector(CompactHudPreset current)
        {
            var currentLabel = FormatEnumDisplayValue(current);
            var selectorLabel = currentLabel + (_tacticalHudPresetListOpen ? "   ▲" : "   ▼");
            if (DrawActionButton(selectorLabel, ActionButtonKind.Primary, 38f, "tactical-hud-preset-selector"))
                _tacticalHudPresetListOpen = !_tacticalHudPresetListOpen;

            if (!_tacticalHudPresetListOpen)
                return;

            GUILayout.Space(5f);
            GUILayout.BeginVertical(_cardStyle);
            try
            {
                GUILayout.Space(5f);
                DrawTacticalHudPresetOption(FormatEnumDisplayValue(CompactHudPreset.Default), CompactHudPreset.Default, current);
                GUILayout.Space(4f);
                DrawTacticalHudPresetOption(FormatEnumDisplayValue(CompactHudPreset.TacticalGlass), CompactHudPreset.TacticalGlass, current);
                GUILayout.Space(4f);
                DrawTacticalHudPresetOption(FormatEnumDisplayValue(CompactHudPreset.CombatStrip), CompactHudPreset.CombatStrip, current);
                GUILayout.Space(5f);
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

        private static void DrawTacticalHudPresetOption(string label, CompactHudPreset value, CompactHudPreset current)
        {
            var selected = value == current;
            var buttonLabel = selected
                ? label + "   " + LocalizationManager.GetUiText("tactical_inspector.selected", "SELECTED")
                : label;
            var kind = selected ? ActionButtonKind.Primary : ActionButtonKind.Standard;
            if (!DrawActionButton(buttonLabel, kind, 34f, "tactical-hud-preset-option:" + value))
                return;

            _tacticalHudPresetListOpen = false;
            if (Plugin.PlayerStatusHudPreset == null || Plugin.PlayerStatusHudPreset.Value == value)
                return;

            Plugin.PlayerStatusHudPreset.Value = value;
            _tacticalHudLastPreset = value;
            _tacticalHudSelectedElement = string.Empty;
            _tacticalHudAdvancedOpen = false;
        }

        private static void BuildTacticalHudElementBuffer(CompactHudPreset preset)
        {
            TacticalHudElementBuffer.Clear();
            TacticalHudElementMap.Clear();

            if (preset == CompactHudPreset.TacticalGlass)
            {
                var parts = Plugin.TacticalGlassParts;
                if (parts != null)
                {
                    for (var i = 0; i < parts.Length; i++)
                    {
                        var part = parts[i];
                        if (part == null)
                            continue;
                        AddTacticalHudElement(part.Name, part.Visible, part.X, part.Y, part.Scale, part.Opacity);
                    }
                }
                AddTacticalHudElement("Breath Bar", Plugin.StatusShowHoldBreath, Plugin.StatusHoldBreathX, Plugin.StatusHoldBreathY, Plugin.StatusHoldBreathScale, Plugin.StatusHoldBreathOpacity);
                return;
            }

            if (preset == CompactHudPreset.CombatStrip)
            {
                var parts = Plugin.StripParts;
                if (parts != null)
                {
                    for (var i = 0; i < parts.Length; i++)
                    {
                        var part = parts[i];
                        if (part == null)
                            continue;
                        AddTacticalHudElement(part.Name, part.Visible, part.X, part.Y, part.Scale, part.Opacity);
                    }
                }
                AddTacticalHudElement("Breath Bar", Plugin.StatusShowHoldBreath, Plugin.StatusHoldBreathX, Plugin.StatusHoldBreathY, Plugin.StatusHoldBreathScale, Plugin.StatusHoldBreathOpacity);
                return;
            }

            AddTacticalHudElement("Health Bar", Plugin.StatusShowHealthBar, Plugin.StatusHealthBarX, Plugin.StatusHealthBarY, Plugin.StatusHealthBarScale, Plugin.DefaultHealthBarOpacity);
            AddTacticalHudElement("Health Value", Plugin.StatusShowHealth, Plugin.StatusHealthValueX, Plugin.StatusHealthValueY, Plugin.StatusHealthValueScale, Plugin.DefaultHealthValueOpacity);
            AddTacticalHudElement("Energy", Plugin.StatusShowEnergy, Plugin.StatusEnergyX, Plugin.StatusEnergyY, Plugin.StatusEnergyScale, Plugin.DefaultEnergyOpacity);
            AddTacticalHudElement("Hydration", Plugin.StatusShowHydration, Plugin.StatusHydrationX, Plugin.StatusHydrationY, Plugin.StatusHydrationScale, Plugin.DefaultHydrationOpacity);
            AddTacticalHudElement("Weight", Plugin.StatusShowWeight, Plugin.StatusWeightX, Plugin.StatusWeightY, Plugin.StatusWeightScale, Plugin.DefaultWeightOpacity);
            AddTacticalHudElement("Ammo Count", Plugin.StatusShowAmmo, Plugin.StatusAmmoCountX, Plugin.StatusAmmoCountY, Plugin.StatusAmmoCountScale, Plugin.DefaultAmmoCountOpacity);
            AddTacticalHudElement("Ammo Type", Plugin.WeaponShowAmmoType, Plugin.StatusAmmoTypeX, Plugin.StatusAmmoTypeY, Plugin.StatusAmmoTypeScale, Plugin.DefaultAmmoTypeOpacity);
            AddTacticalHudElement("Fire Mode", Plugin.StatusShowFireMode, Plugin.StatusFireModeX, Plugin.StatusFireModeY, Plugin.StatusFireModeScale, Plugin.DefaultFireModeOpacity);
            AddTacticalHudElement("Grenade", Plugin.StatusShowGrenade, Plugin.StatusGrenadeX, Plugin.StatusGrenadeY, Plugin.StatusGrenadeScale, Plugin.DefaultGrenadeOpacity);
            AddTacticalHudElement("Weapon Name", Plugin.StatusShowWeaponName, Plugin.StatusWeaponNameX, Plugin.StatusWeaponNameY, Plugin.StatusWeaponNameScale, Plugin.DefaultWeaponNameOpacity);
            AddTacticalHudElement("Breath Bar", Plugin.StatusShowHoldBreath, Plugin.StatusHoldBreathX, Plugin.StatusHoldBreathY, Plugin.StatusHoldBreathScale, Plugin.StatusHoldBreathOpacity);
        }

        private static void AddTacticalHudElement(
            string name,
            ConfigEntryBase visible,
            ConfigEntryBase x,
            ConfigEntryBase y,
            ConfigEntryBase scale,
            ConfigEntryBase opacity)
        {
            var binding = new TacticalHudElementBinding
            {
                Name = name ?? "Element",
                Visible = visible,
                X = x,
                Y = y,
                Scale = scale,
                Opacity = opacity
            };
            TacticalHudElementBuffer.Add(binding);
            TacticalHudElementMap[binding.Name] = binding;
        }

        private static void EnsureTacticalHudSelectedElement()
        {
            if (TacticalHudElementBuffer.Count == 0)
            {
                _tacticalHudSelectedElement = string.Empty;
                return;
            }

            if (!string.IsNullOrEmpty(_tacticalHudSelectedElement) &&
                TacticalHudElementMap.ContainsKey(_tacticalHudSelectedElement))
                return;

            _tacticalHudSelectedElement = TacticalHudElementBuffer[0].Name;
        }

        private static bool TryGetSelectedTacticalHudElement(out TacticalHudElementBinding selected)
        {
            if (!string.IsNullOrEmpty(_tacticalHudSelectedElement) &&
                TacticalHudElementMap.TryGetValue(_tacticalHudSelectedElement, out selected))
                return true;

            selected = default(TacticalHudElementBinding);
            return false;
        }

        private static void DrawTacticalHudElementButtons()
        {
            const int columns = 4;
            var index = 0;
            while (index < TacticalHudElementBuffer.Count)
            {
                GUILayout.BeginHorizontal();
                try
                {
                    for (var column = 0; column < columns; column++)
                    {
                        if (index >= TacticalHudElementBuffer.Count)
                        {
                            GUILayout.FlexibleSpace();
                            continue;
                        }

                        var item = TacticalHudElementBuffer[index++];
                        var selected = string.Equals(item.Name, _tacticalHudSelectedElement, StringComparison.Ordinal);
                        var style = selected ? _selectedValueButtonStyle : _buttonStyle;
                        var visible = GetBoolValue(item.Visible, true);
                        var displayName = GetTacticalHudElementDisplayName(item.Name);
                        var label = visible
                            ? displayName
                            : displayName + "  " + LocalizationManager.GetUiText("settings.value.off", "OFF");
                        if (GUILayout.Button(label, style, GUILayout.ExpandWidth(true), GUILayout.Height(30f)))
                            _tacticalHudSelectedElement = item.Name;
                    }
                }
                finally
                {
                    GUILayout.EndHorizontal();
                }
                GUILayout.Space(5f);
            }
        }

        private static void DrawTacticalHudPreview(CompactHudPreset preset)
        {
            const float previewHeight = 260f;
            var rect = GUILayoutUtility.GetRect(320f, previewHeight, GUILayout.ExpandWidth(true), GUILayout.Height(previewHeight));
            if (Event.current == null || Event.current.type == EventType.Repaint)
            {
                DrawRoundedPanelApprox(
                    rect,
                    new Color(0.025f, 0.030f, 0.037f, 0.98f),
                    new Color(1f, 1f, 1f, 0.07f),
                    SettingsUiTheme.Metrics.RadiusCard);

                DrawSolidRect(new Rect(rect.x + 14f, rect.y + 30f, rect.width - 28f, 1f), new Color(1f, 1f, 1f, 0.045f));
            }

            var content = new Rect(rect.x + 16f, rect.y + 39f, rect.width - 32f, rect.height - 51f);
            GUI.BeginGroup(content);
            try
            {
                var viewport = new Rect(0f, 0f, content.width, content.height);
                if (preset == CompactHudPreset.CombatStrip)
                    DrawCombatStripSettingsPreview(viewport);
                else if (preset == CompactHudPreset.TacticalGlass)
                    DrawTacticalGlassSettingsPreview(viewport);
                else
                    DrawDefaultHudSettingsPreview(viewport);
            }
            finally
            {
                GUI.EndGroup();
            }
        }

        private static TacticalHudPreviewCanvas CreateTacticalHudPreviewCanvas(
            Rect viewport,
            float referenceWidth,
            float referenceHeight,
            float maxScale = 2f)
        {
            const float paddingX = 12f;
            const float paddingY = 10f;

            var availableWidth = Mathf.Max(1f, viewport.width - paddingX * 2f);
            var availableHeight = Mathf.Max(1f, viewport.height - paddingY * 2f);
            var scale = Mathf.Min(availableWidth / referenceWidth, availableHeight / referenceHeight);
            scale = Mathf.Clamp(scale, 0.1f, Mathf.Max(0.1f, maxScale));

            var width = referenceWidth * scale;
            var height = referenceHeight * scale;
            return new TacticalHudPreviewCanvas
            {
                Scale = scale,
                Rect = new Rect(
                    viewport.x + (viewport.width - width) * 0.5f,
                    viewport.y + (viewport.height - height) * 0.5f,
                    width,
                    height)
            };
        }

        private static bool UseIndependentTacticalHudPreviewLayout(CompactHudPreset preset)
        {
            if (preset == CompactHudPreset.CombatStrip)
                return true;

            return Plugin.StatusIndependentElementLayout != null && Plugin.StatusIndependentElementLayout.Value;
        }

        private static float GetTacticalHudPreviewOverallScaleRatio()
        {
            var current = GetRawFloatValue(Plugin.PlayerStatusHudScale, 1f);
            var fallback = Mathf.Max(0.01f, current);
            var defaultValue = Mathf.Max(0.01f, GetDefaultFloatValue(Plugin.PlayerStatusHudScale, fallback));
            return Mathf.Clamp(current / defaultValue, 0.10f, 4f);
        }

        private static float GetTacticalHudPreviewOverallOpacity()
        {
            return Mathf.Clamp01(GetRawFloatValue(Plugin.PlayerStatusHudOpacity, 1f));
        }

        private static float GetTacticalHudPreviewElementOpacity(TacticalHudElementBinding binding)
        {
            return GetTacticalHudPreviewOverallOpacity() * Mathf.Clamp01(GetRawFloatValue(binding.Opacity, 1f));
        }

        private static float GetTacticalHudPreviewScaleRatio(TacticalHudElementBinding binding)
        {
            var current = Mathf.Max(0.01f, GetRawFloatValue(binding.Scale, 1f));
            var defaultValue = Mathf.Max(0.01f, GetDefaultFloatValue(binding.Scale, 1f));
            return Mathf.Clamp(current / defaultValue, 0.10f, 8f);
        }

        private static TacticalHudPreviewElementLayout CreateTacticalHudPreviewElementLayout(
            TacticalHudPreviewCanvas canvas,
            Rect viewport,
            TacticalHudElementBinding binding,
            CompactHudPreset preset,
            float baseX,
            float baseY,
            float baseWidth,
            float baseHeight,
            bool forceNormalizedPosition = false)
        {
            var overallScaleRatio = GetTacticalHudPreviewOverallScaleRatio();
            var useIndependent = forceNormalizedPosition || UseIndependentTacticalHudPreviewLayout(preset);
            var localScaleRatio = useIndependent ? GetTacticalHudPreviewScaleRatio(binding) : 1f;

            if (preset == CompactHudPreset.CombatStrip && !forceNormalizedPosition)
            {
                var offsetX = GetRawFloatValue(binding.X, 0f);
                var offsetY = GetRawFloatValue(binding.Y, 0f);
                var scale = canvas.Scale * overallScaleRatio * localScaleRatio;
                return new TacticalHudPreviewElementLayout
                {
                    Scale = scale,
                    Rect = new Rect(
                        canvas.Rect.x + (baseX + offsetX) * canvas.Scale * overallScaleRatio,
                        canvas.Rect.y + (baseY + offsetY) * canvas.Scale * overallScaleRatio,
                        baseWidth * scale,
                        baseHeight * scale)
                };
            }

            if (useIndependent)
            {
                var scale = canvas.Scale * overallScaleRatio * localScaleRatio;
                var width = baseWidth * scale;
                var height = baseHeight * scale;
                var x = Mathf.Clamp01(GetRawFloatValue(binding.X, GetDefaultFloatValue(binding.X, 0f)));
                var y = Mathf.Clamp01(GetRawFloatValue(binding.Y, GetDefaultFloatValue(binding.Y, 0f)));
                return new TacticalHudPreviewElementLayout
                {
                    Scale = scale,
                    Rect = new Rect(
                        viewport.x + x * Mathf.Max(0f, viewport.width - width),
                        viewport.y + y * Mathf.Max(0f, viewport.height - height),
                        width,
                        height)
                };
            }

            var fixedScale = canvas.Scale * overallScaleRatio;
            return new TacticalHudPreviewElementLayout
            {
                Scale = fixedScale,
                Rect = new Rect(
                    canvas.Rect.x + baseX * fixedScale,
                    canvas.Rect.y + baseY * fixedScale,
                    baseWidth * fixedScale,
                    baseHeight * fixedScale)
            };
        }

        private static GUIStyle GetTacticalHudPreviewTextStyle(int fontSize, TextAnchor alignment, Color color)
        {
            if (_tacticalHudPreviewTextStyle == null)
                _tacticalHudPreviewTextStyle = new GUIStyle(_smallStyle);

            _tacticalHudPreviewTextStyle.fontSize = Mathf.Max(7, fontSize);
            _tacticalHudPreviewTextStyle.alignment = alignment;
            _tacticalHudPreviewTextStyle.normal.textColor = color;
            _tacticalHudPreviewTextStyle.clipping = TextClipping.Clip;
            _tacticalHudPreviewTextStyle.wordWrap = false;
            return _tacticalHudPreviewTextStyle;
        }

        private static void DrawDefaultHudSettingsPreview(Rect rect)
        {
            const float referenceWidth = 368f;
            const float referenceHeight = 92f;
            var canvas = CreateTacticalHudPreviewCanvas(rect, referenceWidth, referenceHeight, 2f);
            var preset = CompactHudPreset.Default;

            var weapon = FindBinding("Weapon Name");
            var weaponLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, weapon, preset, 56f, 0f, 244f, 20f);
            DrawDefaultPreviewText(weapon, weaponLayout, "M4A1", 11, TextAnchor.MiddleLeft, new Color(0.94f, 0.96f, 0.98f, 1f));

            var weight = FindBinding("Weight");
            var weightLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, weight, preset, 0f, 23f, 50f, 62f);
            if (GetBoolValue(weight.Visible, true) && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                var alpha = GetTacticalHudPreviewElementOpacity(weight);
                var icon = weightLayout.Map(10f, 2f, 30f, 30f);
                DrawRoundedPanelApprox(
                    icon,
                    new Color(1f, 1f, 1f, 0.035f * alpha),
                    new Color(0.86f, 0.89f, 0.94f, 0.48f * alpha),
                    Mathf.Max(3f, 4f * weightLayout.Scale));
                DrawDefaultPreviewRawLabel(
                    weightLayout.Map(-2f, 34f, 54f, 17f),
                    "36.7 kg",
                    Mathf.RoundToInt(9f * weightLayout.Scale),
                    TextAnchor.MiddleCenter,
                    new Color(0.90f, 0.92f, 0.96f, 0.88f * alpha));
            }
            DrawPreviewHitBinding(weight, weightLayout.Rect);

            var healthBar = FindBinding("Health Bar");
            var healthLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, healthBar, preset, 56f, 19f, 244f, 16f);
            var track = healthLayout.Map(0f, 7f, 244f, 2.5f);
            if (GetBoolValue(healthBar.Visible, true) && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                var alpha = GetTacticalHudPreviewElementOpacity(healthBar);
                var hpColor = Plugin.StatusHealthColor != null
                    ? Plugin.StatusHealthColor.Value
                    : new Color(0.95f, 0.16f, 0.12f, 1f);
                DrawSolidRect(track, new Color(1f, 1f, 1f, 0.11f * alpha));
                DrawSolidRect(
                    new Rect(track.x, track.y, track.width * (379f / 440f), track.height),
                    new Color(hpColor.r, hpColor.g, hpColor.b, 0.95f * alpha));
                for (var i = 1; i < 5; i++)
                {
                    var tx = track.x + track.width * (i / 5f);
                    DrawSolidRect(
                        new Rect(tx, track.y - Mathf.Max(1f, 0.5f * healthLayout.Scale), Mathf.Max(1f, 0.8f * healthLayout.Scale), track.height + Mathf.Max(2f, healthLayout.Scale)),
                        new Color(0f, 0f, 0f, 0.38f * alpha));
                }
            }
            DrawPreviewHitBinding(healthBar, healthLayout.Rect);

            var energy = FindBinding("Energy");
            DrawDefaultPreviewText(
                energy,
                CreateTacticalHudPreviewElementLayout(canvas, rect, energy, preset, 57f, 36f, 64f, 18f),
                "ENERGY 86", 8, TextAnchor.MiddleLeft,
                86f <= (Plugin.StatusEnergyWarningValue != null ? Plugin.StatusEnergyWarningValue.Value : 20f)
                    ? (Plugin.StatusEnergyWarningColor != null ? Plugin.StatusEnergyWarningColor.Value : Color.white)
                    : (Plugin.StatusEnergyColor != null ? Plugin.StatusEnergyColor.Value : new Color(1f, 0.76f, 0.18f, 1f)));

            var hydration = FindBinding("Hydration");
            DrawDefaultPreviewText(
                hydration,
                CreateTacticalHudPreviewElementLayout(canvas, rect, hydration, preset, 131f, 36f, 64f, 18f),
                "WATER 60", 8, TextAnchor.MiddleLeft,
                60f <= (Plugin.StatusHydrationWarningValue != null ? Plugin.StatusHydrationWarningValue.Value : 20f)
                    ? (Plugin.StatusHydrationWarningColor != null ? Plugin.StatusHydrationWarningColor.Value : Color.white)
                    : (Plugin.StatusHydrationColor != null ? Plugin.StatusHydrationColor.Value : new Color(0.28f, 0.76f, 1f, 1f)));

            var healthValue = FindBinding("Health Value");
            DrawDefaultPreviewText(
                healthValue,
                CreateTacticalHudPreviewElementLayout(canvas, rect, healthValue, preset, 205f, 36f, 92f, 18f),
                "HP 379 / 440", 8, TextAnchor.MiddleLeft,
                new Color(0.94f, 0.96f, 0.98f, 1f));

            var ammoCount = FindBinding("Ammo Count");
            var ammoLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, ammoCount, preset, 57f, 59f, 89f, 20f);
            if (GetBoolValue(ammoCount.Visible, true) && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                var alpha = GetTacticalHudPreviewElementOpacity(ammoCount);
                var bullet = ammoLayout.Map(3f, 3f, 10f, 14f);
                DrawRoundedPanelApprox(
                    bullet,
                    new Color(0.93f, 0.95f, 0.98f, 0.10f * alpha),
                    new Color(0.93f, 0.95f, 0.98f, 0.72f * alpha),
                    Mathf.Max(2f, 3f * ammoLayout.Scale));
                DrawDefaultPreviewRawLabel(
                    ammoLayout.Map(22f, 0f, 66f, 18f),
                    "27 / 30",
                    Mathf.RoundToInt(10f * ammoLayout.Scale),
                    TextAnchor.MiddleLeft,
                    GetTacticalHudAmmoPreviewColor(new Color(0.94f, 0.96f, 0.98f, alpha)));
            }
            DrawPreviewHitBinding(ammoCount, ammoLayout.Rect);

            var fireMode = FindBinding("Fire Mode");
            var fireLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, fireMode, preset, 148f, 61f, 26f, 16f);
            if (GetBoolValue(fireMode.Visible, true) && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                var alpha = GetTacticalHudPreviewElementOpacity(fireMode);
                var bulletW = Mathf.Max(1.5f, 2.1f * fireLayout.Scale);
                var bulletH = Mathf.Max(7f, 10f * fireLayout.Scale);
                var gap = Mathf.Max(2f, 3f * fireLayout.Scale);
                var startX = fireLayout.Rect.center.x - (bulletW * 3f + gap * 2f) * 0.5f;
                for (var i = 0; i < 3; i++)
                {
                    var bx = startX + i * (bulletW + gap);
                    DrawRoundedPanelApprox(
                        new Rect(bx, fireLayout.Rect.center.y - bulletH * 0.5f, bulletW, bulletH),
                        new Color(0.94f, 0.96f, 0.98f, 0.75f * alpha),
                        new Color(0.94f, 0.96f, 0.98f, 0.75f * alpha),
                        bulletW * 0.5f);
                }
            }
            DrawPreviewHitBinding(fireMode, fireLayout.Rect);

            var ammoType = FindBinding("Ammo Type");
            DrawDefaultPreviewText(
                ammoType,
                CreateTacticalHudPreviewElementLayout(canvas, rect, ammoType, preset, 180f, 59f, 119f, 18f),
                "5.45x39 PS", 8, TextAnchor.MiddleLeft,
                new Color(0.74f, 0.77f, 0.82f, 1f));

            var grenade = FindBinding("Grenade");
            var grenadeLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, grenade, preset, 310f, 21f, 50f, 56f);
            if (GetBoolValue(grenade.Visible, true) && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                var alpha = GetTacticalHudPreviewElementOpacity(grenade);
                DrawSolidRect(grenadeLayout.Rect, new Color(0.08f, 0.09f, 0.10f, 0.78f * alpha));
                DrawRoundedPanelApprox(
                    grenadeLayout.Rect,
                    new Color(0f, 0f, 0f, 0f),
                    new Color(1f, 1f, 1f, 0.08f * alpha),
                    Mathf.Max(2f, 2f * grenadeLayout.Scale));

                var iconBody = grenadeLayout.Map(5f, 6f, 14f, 17f);
                DrawRoundedPanelApprox(
                    iconBody,
                    new Color(0.90f, 0.93f, 0.97f, 0.08f * alpha),
                    new Color(0.92f, 0.95f, 0.98f, 0.65f * alpha),
                    Mathf.Max(2f, 3f * grenadeLayout.Scale));

                DrawDefaultPreviewRawLabel(
                    grenadeLayout.Map(0f, 4f, 50f, 33f),
                    "4",
                    Mathf.RoundToInt(21f * grenadeLayout.Scale),
                    TextAnchor.MiddleCenter,
                    new Color(0.94f, 0.96f, 0.98f, alpha));

                var footer = grenadeLayout.Map(0f, 42f, 50f, 14f);
                DrawSolidRect(footer, new Color(1f, 1f, 1f, 0.07f * alpha));
                DrawDefaultPreviewRawLabel(
                    footer,
                    "RGD5",
                    Mathf.RoundToInt(7f * grenadeLayout.Scale),
                    TextAnchor.MiddleCenter,
                    new Color(0.74f, 0.77f, 0.82f, 0.92f * alpha));
            }
            DrawPreviewHitBinding(grenade, grenadeLayout.Rect);

            DrawTacticalHudBreathPreview(rect, canvas, preset);
        }

        private static void DrawDefaultPreviewText(
            TacticalHudElementBinding binding,
            TacticalHudPreviewElementLayout layout,
            string text,
            int fontSize,
            TextAnchor alignment,
            Color color)
        {
            if (string.IsNullOrEmpty(binding.Name))
                return;

            if (GetBoolValue(binding.Visible, true) && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                var alpha = GetTacticalHudPreviewElementOpacity(binding);
                color.a *= alpha;
                DrawDefaultPreviewRawLabel(layout.Rect, text, Mathf.RoundToInt(fontSize * layout.Scale), alignment, color);
            }

            DrawPreviewHitBinding(binding, layout.Rect);
        }

        private static void DrawDefaultPreviewRawLabel(
            Rect rect,
            string text,
            int fontSize,
            TextAnchor alignment,
            Color color)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint)
                return;

            GUI.Label(
                rect,
                text ?? string.Empty,
                GetTacticalHudPreviewTextStyle(fontSize, alignment, color));
        }

        private static void DrawTacticalGlassSettingsPreview(Rect rect)
        {
            const float referenceWidth = 216f;
            const float referenceHeight = 58f;
            var canvas = CreateTacticalHudPreviewCanvas(rect, referenceWidth, referenceHeight, 2f);
            var preset = CompactHudPreset.TacticalGlass;
            var independent = Plugin.StatusIndependentElementLayout != null && Plugin.StatusIndependentElementLayout.Value;
            var hudOpacity = GetTacticalHudPreviewOverallOpacity();

            var backgroundVisible = Plugin.TacticalGlassBackgroundVisible == null || Plugin.TacticalGlassBackgroundVisible.Value;
            var backgroundOpacity = Mathf.Clamp01(GetRawFloatValue(Plugin.TacticalGlassBackgroundOpacity, 1f)) * hudOpacity;
            var panelLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, default(TacticalHudElementBinding), preset, 0f, 0f, 216f, 58f);
            if (!independent && backgroundVisible && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                DrawSolidRect(panelLayout.Rect, new Color(0.045f, 0.050f, 0.055f, 0.36f * backgroundOpacity));
                DrawSolidRect(panelLayout.Map(9f, 39f, 198f, 1f), new Color(1f, 1f, 1f, 0.055f * backgroundOpacity));
            }

            var ammo = FindBinding("Ammo Count");
            var ammoLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, ammo, preset, 8f, 0f, 126f, 28f);
            var ammoOpacity = GetTacticalHudPreviewElementOpacity(ammo);
            if (GetBoolValue(ammo.Visible, true) && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                DrawDefaultPreviewRawLabel(
                    ammoLayout.Map(2f, 1f, 55f, 27f),
                    "27",
                    Mathf.RoundToInt(27f * ammoLayout.Scale),
                    TextAnchor.MiddleLeft,
                    GetTacticalHudAmmoPreviewColor(new Color(1f, 1f, 1f, ammoOpacity)));

                var showCapacity = Plugin.TacticalGlassShowMagazineCapacity == null || Plugin.TacticalGlassShowMagazineCapacity.Value;
                if (showCapacity)
                {
                    DrawDefaultPreviewRawLabel(
                        ammoLayout.Map(56f, 8f, 12f, 14f),
                        "/",
                        Mathf.RoundToInt(11f * ammoLayout.Scale),
                        TextAnchor.MiddleLeft,
                        new Color(0.72f, 0.74f, 0.77f, 0.86f * ammoOpacity));
                    DrawDefaultPreviewRawLabel(
                        ammoLayout.Map(70f, 5f, 54f, 18f),
                        "30",
                        Mathf.RoundToInt(14f * ammoLayout.Scale),
                        TextAnchor.MiddleLeft,
                        new Color(0.90f, 0.91f, 0.92f, 0.92f * ammoOpacity));
                }
            }

            var ammoType = FindBinding("Ammo Type");
            var ammoTypeLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, ammoType, preset, 11f, 27f, 126f, 10f);
            if (GetBoolValue(ammoType.Visible, true) && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                var alpha = GetTacticalHudPreviewElementOpacity(ammoType);
                DrawDefaultPreviewRawLabel(
                    ammoTypeLayout.Rect,
                    "5.45 PS",
                    Mathf.RoundToInt(8f * ammoTypeLayout.Scale),
                    TextAnchor.MiddleLeft,
                    new Color(0.72f, 0.74f, 0.77f, 0.86f * alpha));
            }

            var fireMode = FindBinding("Fire Mode");
            var fireLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, fireMode, preset, 143f, 9f, 62f, 13f);
            if (GetBoolValue(fireMode.Visible, true) && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                var alpha = GetTacticalHudPreviewElementOpacity(fireMode);
                DrawDefaultPreviewRawLabel(
                    fireLayout.Rect,
                    "AUTO",
                    Mathf.RoundToInt(9f * fireLayout.Scale),
                    TextAnchor.MiddleRight,
                    new Color(0.72f, 0.74f, 0.77f, 0.86f * alpha));
            }

            var grenade = FindBinding("Grenade");
            var grenadeLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, grenade, preset, 8f, 41f, 198f, 15f);
            if (GetBoolValue(grenade.Visible, true) && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                var alpha = GetTacticalHudPreviewElementOpacity(grenade);
                var grenadeIconRect = grenadeLayout.Map(3f, 3f, 10f, 10f);
                var body = new Rect(
                    grenadeIconRect.x + grenadeIconRect.width * 0.22f,
                    grenadeIconRect.y + grenadeIconRect.height * 0.28f,
                    grenadeIconRect.width * 0.56f,
                    grenadeIconRect.height * 0.60f);
                DrawRoundedPanelApprox(
                    body,
                    new Color(0.90f, 0.93f, 0.97f, 0.08f * alpha),
                    new Color(0.94f, 0.96f, 0.98f, 0.76f * alpha),
                    Mathf.Max(1f, 1.5f * grenadeLayout.Scale));
                DrawSolidRect(
                    new Rect(
                        grenadeIconRect.x + grenadeIconRect.width * 0.44f,
                        grenadeIconRect.y + grenadeIconRect.height * 0.10f,
                        grenadeIconRect.width * 0.12f,
                        grenadeIconRect.height * 0.25f),
                    new Color(0.94f, 0.96f, 0.98f, 0.76f * alpha));

                DrawDefaultPreviewRawLabel(
                    grenadeLayout.Map(17f, 0f, 25f, 15f),
                    "4",
                    Mathf.RoundToInt(10f * grenadeLayout.Scale),
                    TextAnchor.MiddleLeft,
                    new Color(1f, 1f, 1f, alpha));
                DrawDefaultPreviewRawLabel(
                    grenadeLayout.Map(40f, 2f, 154f, 11f),
                    "RGD5",
                    Mathf.RoundToInt(7f * grenadeLayout.Scale),
                    TextAnchor.MiddleLeft,
                    new Color(0.72f, 0.74f, 0.77f, 0.86f * alpha));
            }

            DrawPreviewHitBinding(ammo, ammoLayout.Rect);
            DrawPreviewHitBinding(ammoType, ammoTypeLayout.Rect);
            DrawPreviewHitBinding(fireMode, fireLayout.Rect);
            DrawPreviewHitBinding(grenade, grenadeLayout.Rect);
            DrawTacticalHudBreathPreview(rect, canvas, preset);
        }

        private static void DrawCombatStripSettingsPreview(Rect rect)
        {
            var accent = Plugin.StripAccent != null ? Plugin.StripAccent.Value : new Color(0.10f, 0.82f, 1f, 1f);

            const float referenceWidth = 360f;
            const float referenceHeight = 94f;
            var canvas = CreateTacticalHudPreviewCanvas(rect, referenceWidth, referenceHeight, 2f);
            var preset = CompactHudPreset.CombatStrip;

            var fade = FindBinding("Fade Background");
            var fadeLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, fade, preset, 0f, 10f, 356f, 60f);
            var fadeVisible = GetBoolValue(fade.Visible, true);
            var fadeOpacity = GetTacticalHudPreviewElementOpacity(fade);
            if (fadeVisible && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                DrawRoundedPanelApprox(
                    fadeLayout.Rect,
                    new Color(accent.r, accent.g, accent.b, 0.12f * fadeOpacity),
                    new Color(accent.r, accent.g, accent.b, 0.07f * fadeOpacity),
                    Mathf.Max(4f, 4f * fadeLayout.Scale));
            }

            var weaponIcon = FindBinding("Weapon Icon");
            var weaponLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, weaponIcon, preset, 12f, 9f, 120f, 49f);
            DrawCombatStripPreviewWeapon(weaponIcon, weaponLayout);
            DrawPreviewHitBinding(weaponIcon, weaponLayout.Rect);

            DrawCombatStripPreviewText(
                FindBinding("Weapon Name"),
                CreateTacticalHudPreviewElementLayout(canvas, rect, FindBinding("Weapon Name"), preset, 146f, 12f, 146f, 18f),
                "AKM", 13, TextAnchor.MiddleRight, 1f);

            DrawCombatStripPreviewText(
                FindBinding("Ammo Type"),
                CreateTacticalHudPreviewElementLayout(canvas, rect, FindBinding("Ammo Type"), preset, 132f, 0f, 160f, 11f),
                "7.62 PS", 8, TextAnchor.MiddleRight, 0.72f);

            DrawCombatStripPreviewText(
                FindBinding("Ammo Count"),
                CreateTacticalHudPreviewElementLayout(canvas, rect, FindBinding("Ammo Count"), preset, 194f, 34f, 49f, 34f),
                "27", 29, TextAnchor.MiddleRight, 1f);

            DrawCombatStripPreviewText(
                FindBinding("Magazine Capacity"),
                CreateTacticalHudPreviewElementLayout(canvas, rect, FindBinding("Magazine Capacity"), preset, 244f, 42f, 48f, 25f),
                "/ 30", 16, TextAnchor.MiddleRight, 1f);

            var fireMode = FindBinding("Fire Mode");
            var fireLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, fireMode, preset, 216f, 78f, 76f, 16f);
            DrawCombatStripPreviewText(fireMode, fireLayout, "AUTO", 9, TextAnchor.MiddleCenter, 1f, false);
            DrawPreviewHitBinding(fireMode, fireLayout.Rect);

            var grenadeIcon = FindBinding("Grenade Icon");
            var grenadeIconLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, grenadeIcon, preset, 309f, 32f, 24f, 32f);
            DrawCombatStripPreviewGrenade(grenadeIcon, grenadeIconLayout);
            DrawPreviewHitBinding(grenadeIcon, grenadeIconLayout.Rect);

            DrawCombatStripPreviewText(
                FindBinding("Grenade Count"),
                CreateTacticalHudPreviewElementLayout(canvas, rect, FindBinding("Grenade Count"), preset, 331f, 15f, 25f, 20f),
                "×4", 17, TextAnchor.MiddleCenter, 1f);

            DrawCombatStripPreviewText(
                FindBinding("Grenade Name"),
                CreateTacticalHudPreviewElementLayout(canvas, rect, FindBinding("Grenade Name"), preset, 303f, 77f, 55f, 14f),
                "RGD5", 8, TextAnchor.MiddleCenter, 0.88f);

            var line = FindBinding("Accent Line");
            var lineLayout = CreateTacticalHudPreviewElementLayout(canvas, rect, line, preset, 0f, 69f, 356f, 2f);
            var lineVisible = GetBoolValue(line.Visible, true);
            var lineOpacity = GetTacticalHudPreviewElementOpacity(line);
            if (lineVisible && (Event.current == null || Event.current.type == EventType.Repaint))
                DrawSolidRect(lineLayout.Rect, new Color(accent.r, accent.g, accent.b, 0.92f * lineOpacity));

            var lineHitRect = new Rect(lineLayout.Rect.x, lineLayout.Rect.y - 5f, lineLayout.Rect.width, Mathf.Max(12f, lineLayout.Rect.height + 10f));
            DrawPreviewHitBinding(line, lineHitRect);
            DrawPreviewHitBinding(fade, fadeLayout.Rect);
            DrawTacticalHudBreathPreview(rect, canvas, preset);
        }

        private static void DrawCombatStripPreviewWeapon(TacticalHudElementBinding binding, TacticalHudPreviewElementLayout layout)
        {
            if (string.IsNullOrEmpty(binding.Name))
                return;

            var visible = GetBoolValue(binding.Visible, true);
            var opacity = GetTacticalHudPreviewElementOpacity(binding);
            if (!visible || Event.current != null && Event.current.type != EventType.Repaint)
                return;

            if (!_tacticalHudPreviewWeaponTextureResolved)
            {
                _tacticalHudPreviewWeaponTextureResolved = true;
                try
                {
                    _tacticalHudPreviewWeaponTexture = WeaponIconRegistry.Resolve("59d6088586f774275f37482f", "AKM");
                }
                catch
                {
                    _tacticalHudPreviewWeaponTexture = null;
                }
            }

            var texture = _tacticalHudPreviewWeaponTexture;
            if (texture == null)
            {
                DrawCombatStripPreviewLabel(layout.Rect, "AKM", Mathf.Max(10, Mathf.RoundToInt(13f * layout.Scale)), TextAnchor.MiddleCenter, opacity);
                return;
            }

            var aspect = Mathf.Clamp(WeaponIconRegistry.GetVisibleAspect(texture), 0.35f, 8f);
            var height = Mathf.Min(layout.Rect.height, layout.Rect.width / aspect);
            var width = height * aspect;
            var drawRect = new Rect(layout.Rect.center.x - width * 0.5f, layout.Rect.center.y - height * 0.5f, width, height);
            var uv = WeaponIconRegistry.GetVisibleUv(texture);
            ImpactGui.DrawHudImageWithOutline(
                drawRect, texture, uv, true,
                new Color(1f, 1f, 1f, Mathf.Clamp01(opacity)));
        }

        private static void DrawCombatStripPreviewGrenade(TacticalHudElementBinding binding, TacticalHudPreviewElementLayout layout)
        {
            if (string.IsNullOrEmpty(binding.Name))
                return;

            var visible = GetBoolValue(binding.Visible, true);
            var opacity = GetTacticalHudPreviewElementOpacity(binding);
            if (!visible || Event.current != null && Event.current.type != EventType.Repaint)
                return;

            var alpha = Mathf.Clamp01(opacity);
            var rect = layout.Rect;
            var body = new Rect(rect.x + rect.width * 0.25f, rect.y + rect.height * 0.24f, rect.width * 0.50f, rect.height * 0.58f);
            DrawRoundedPanelApprox(body, new Color(0.88f, 0.91f, 0.95f, 0.12f * alpha), new Color(0.93f, 0.95f, 0.98f, 0.78f * alpha), 4f);
            DrawSolidRect(new Rect(rect.x + rect.width * 0.45f, rect.y + rect.height * 0.08f, rect.width * 0.10f, rect.height * 0.22f), new Color(0.93f, 0.95f, 0.98f, 0.78f * alpha));
        }

        private static void DrawCombatStripPreviewText(
            TacticalHudElementBinding binding,
            TacticalHudPreviewElementLayout layout,
            string text,
            int fontSize,
            TextAnchor alignment,
            float alphaMultiplier,
            bool drawHitBinding = true)
        {
            if (string.IsNullOrEmpty(binding.Name))
                return;

            var visible = GetBoolValue(binding.Visible, true);
            var opacity = GetTacticalHudPreviewElementOpacity(binding);
            if (visible && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                DrawCombatStripPreviewLabel(
                    layout.Rect,
                    text,
                    Mathf.Max(7, Mathf.RoundToInt(fontSize * layout.Scale)),
                    alignment,
                    Mathf.Clamp01(opacity * alphaMultiplier),
                    string.Equals(binding.Name, "Ammo Count", StringComparison.Ordinal)
                        ? (Color?)GetTacticalHudAmmoPreviewColor(new Color(.94f, .96f, 1f, Mathf.Clamp01(opacity * alphaMultiplier)))
                        : null);
            }

            if (drawHitBinding)
                DrawPreviewHitBinding(binding, layout.Rect);
        }

        private static void DrawCombatStripPreviewLabel(Rect rect, string text, int fontSize, TextAnchor alignment, float alpha, Color? colorOverride = null)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint)
                return;

            GUI.Label(
                rect,
                text ?? string.Empty,
                GetTacticalHudPreviewTextStyle(
                    fontSize,
                    alignment,
                    colorOverride ?? new Color(0.94f, 0.96f, 1f, alpha)));
        }

        private static void DrawTacticalHudBreathPreview(Rect viewport, TacticalHudPreviewCanvas canvas, CompactHudPreset preset)
        {
            var breath = FindBinding("Breath Bar");
            if (string.IsNullOrEmpty(breath.Name))
                return;

            var showLabel = Plugin.StatusHoldBreathShowLabel == null || Plugin.StatusHoldBreathShowLabel.Value;
            var showBar = Plugin.StatusHoldBreathShowBar == null || Plugin.StatusHoldBreathShowBar.Value;
            var showNumber = Plugin.StatusHoldBreathShowNumber == null || Plugin.StatusHoldBreathShowNumber.Value;
            var singleIcon = (Plugin.StatusHoldBreathSingleIcon != null && Plugin.StatusHoldBreathSingleIcon.Value) ||
                             (!showLabel && !showBar && !showNumber);
            var barWidth = showBar ? 132f : 0f;
            var labelWidth = showLabel ? (showBar ? 132f : 90f) : 0f;
            var numberWidth = showNumber ? 38f : 0f;
            var gap = showNumber && (showBar || showLabel) ? 8f : 0f;
            var blockWidth = Mathf.Max(barWidth, labelWidth);
            var layout = CreateTacticalHudPreviewElementLayout(
                canvas, viewport, breath, preset,
                0f, 0f, singleIcon ? 30f : 38f + blockWidth + gap + numberWidth, 30f,
                true);

            if (GetBoolValue(breath.Visible, true) && (Event.current == null || Event.current.type == EventType.Repaint))
            {
                var color = Plugin.StatusHoldBreathColor != null ? Plugin.StatusHoldBreathColor.Value : Color.white;
                if (Plugin.StatusHoldBreathWarningEnabled != null && Plugin.StatusHoldBreathWarningEnabled.Value &&
                    HudSupplementPolicy.IsResourceLow(72f, 100f,
                        Plugin.StatusHoldBreathWarningThresholdPercent != null ? Plugin.StatusHoldBreathWarningThresholdPercent.Value : 25f))
                    color = Plugin.StatusHoldBreathWarningColor != null ? Plugin.StatusHoldBreathWarningColor.Value : new Color(1f, .26f, .22f, 1f);
                var alpha = GetTacticalHudPreviewElementOpacity(breath) * color.a;
                if (singleIcon)
                {
                    ImpactGui.DrawBreathFillIcon(layout.Rect, 0.72f, alpha, color);
                    DrawPreviewHitBinding(breath, layout.Rect);
                    return;
                }

                const float iconSize = 30f;
                const float iconGap = 8f;
                var labelHeight = showLabel ? 9f : 0f;
                var labelGap = showLabel && showBar ? 3f : 0f;
                const float barHeight = 5f;
                const float contentY = 4f;
                var contentX = iconSize + iconGap;

                ImpactGui.DrawBreathFillIcon(layout.Map(0f, 0f, iconSize, iconSize), 0.72f, alpha, color);
                if (showLabel)
                    DrawDefaultPreviewRawLabel(
                        layout.Map(contentX, contentY, labelWidth, labelHeight + 2f),
                        LocalizationManager.GetUiText("hud.hold_breath.label", "BREATH"),
                        Mathf.RoundToInt(9f * layout.Scale),
                        TextAnchor.UpperLeft,
                        new Color(color.r, color.g, color.b, 0.78f * alpha));

                if (showBar)
                {
                    var track = layout.Map(contentX, contentY + labelHeight + labelGap, barWidth, barHeight);
                    DrawSolidRect(track, new Color(0f, 0f, 0f, 0.50f * alpha));
                    DrawSolidRect(new Rect(track.x, track.y, track.width * 0.72f, track.height), new Color(color.r, color.g, color.b, alpha));
                    for (var i = 1; i < 5; i++)
                    {
                        var tickX = track.x + track.width * (i / 5f);
                        DrawSolidRect(new Rect(tickX, track.y, Mathf.Max(1f, 0.8f * layout.Scale), track.height), new Color(0f, 0f, 0f, 0.58f * alpha));
                    }
                }

                if (showNumber)
                    DrawDefaultPreviewRawLabel(
                        layout.Map(contentX + blockWidth + gap, contentY, numberWidth, 22f),
                        "72",
                        Mathf.RoundToInt(14f * layout.Scale),
                        TextAnchor.MiddleRight,
                        new Color(color.r, color.g, color.b, alpha));
            }

            DrawPreviewHitBinding(breath, layout.Rect);
        }

        private static Color GetTacticalHudAmmoPreviewColor(Color normalColor)
        {
            if (Plugin.StatusLowAmmoWarningEnabled == null || !Plugin.StatusLowAmmoWarningEnabled.Value ||
                !LowAmmoWarningPolicy.IsBelowThreshold(27, 30,
                    Plugin.StatusLowAmmoWarningThresholdPercent != null ? Plugin.StatusLowAmmoWarningThresholdPercent.Value : 25f))
                return normalColor;
            var color = Plugin.StatusLowAmmoWarningColor != null ? Plugin.StatusLowAmmoWarningColor.Value : new Color(1f, .22f, .18f, 1f);
            color.a *= normalColor.a;
            return color;
        }

        private static void DrawPreviewHitBinding(TacticalHudElementBinding binding, Rect rect)
        {
            if (string.IsNullOrEmpty(binding.Name))
                return;

            var visible = GetBoolValue(binding.Visible, true);
            if (!visible)
                return;

            var currentEvent = Event.current;
            var hovered = currentEvent != null && rect.Contains(currentEvent.mousePosition);
            var selected = string.Equals(binding.Name, _tacticalHudSelectedElement, StringComparison.Ordinal);

            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                if (selected || hovered)
                {
                    var accent = GetInterfaceAccentColor();
                    var border = selected
                        ? new Color(accent.r, accent.g, accent.b, 0.88f)
                        : new Color(1f, 1f, 1f, 0.18f);
                    var fill = selected
                        ? new Color(accent.r, accent.g, accent.b, 0.085f)
                        : new Color(1f, 1f, 1f, 0.018f);
                    DrawRoundedPanelApprox(rect, fill, border, 4f);
                }
            }

            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                _tacticalHudSelectedElement = binding.Name;
        }

        private static float GetRawFloatValue(ConfigEntryBase entry, float fallback)
        {
            return entry != null && entry.BoxedValue is float ? (float)entry.BoxedValue : fallback;
        }

        private static float GetDefaultFloatValue(ConfigEntryBase entry, float fallback)
        {
            return entry != null && entry.DefaultValue is float ? (float)entry.DefaultValue : fallback;
        }

        private static TacticalHudElementBinding FindBinding(string name)
        {
            if (!string.IsNullOrEmpty(name) &&
                TacticalHudElementMap.TryGetValue(name, out var binding))
                return binding;

            return default(TacticalHudElementBinding);
        }

        private static void DrawInspectorUiControlRow(string key, string fallbackLabel, ConfigEntryBase entry, string fallbackDescription)
        {
            var label = LocalizationManager.GetUiText("tactical_inspector." + key, fallbackLabel);
            var description = LocalizationManager.GetUiText("tactical_inspector." + key + "_desc", fallbackDescription);
            DrawInspectorControlRow(label, entry, description);
        }

        private static void DrawLocalizedConfigInspectorControlRow(ConfigEntryBase entry, string fallbackLabel, string fallbackDescription)
        {
            if (entry == null)
                return;

            var definition = entry.Definition;
            var section = definition.Section ?? string.Empty;
            var key = definition.Key ?? string.Empty;
            var label = LocalizationManager.GetSettingName(section, key);
            if (string.IsNullOrWhiteSpace(label))
                label = fallbackLabel ?? key;
            var description = LocalizationManager.GetSettingDescription(section, key, fallbackDescription);
            DrawInspectorControlRow(label, entry, description);
        }

        private static string GetTacticalHudElementDisplayName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return LocalizationManager.GetUiText("tactical_inspector.element.element", "Element");

            switch (name)
            {
                case "Health Bar": return LocalizationManager.GetUiText("tactical_inspector.element.health_bar", name);
                case "Health Value": return LocalizationManager.GetUiText("tactical_inspector.element.health_value", name);
                case "Energy": return LocalizationManager.GetUiText("tactical_inspector.element.energy", name);
                case "Hydration": return LocalizationManager.GetUiText("tactical_inspector.element.hydration", name);
                case "Weight": return LocalizationManager.GetUiText("tactical_inspector.element.weight", name);
                case "Ammo Count": return LocalizationManager.GetUiText("tactical_inspector.element.ammo_count", name);
                case "Ammo Type": return LocalizationManager.GetUiText("tactical_inspector.element.ammo_type", name);
                case "Fire Mode": return LocalizationManager.GetUiText("tactical_inspector.element.fire_mode", name);
                case "Grenade": return LocalizationManager.GetUiText("tactical_inspector.element.grenade", name);
                case "Weapon Name": return LocalizationManager.GetUiText("tactical_inspector.element.weapon_name", name);
                case "Breath Bar": return LocalizationManager.GetUiText("tactical_inspector.element.breath_bar", name);
                case "Weapon Icon": return LocalizationManager.GetUiText("tactical_inspector.element.weapon_icon", name);
                case "Magazine Capacity": return LocalizationManager.GetUiText("tactical_inspector.element.magazine_capacity", name);
                case "Grenade Icon": return LocalizationManager.GetUiText("tactical_inspector.element.grenade_icon", name);
                case "Grenade Count": return LocalizationManager.GetUiText("tactical_inspector.element.grenade_count", name);
                case "Grenade Name": return LocalizationManager.GetUiText("tactical_inspector.element.grenade_name", name);
                case "Accent Line": return LocalizationManager.GetUiText("tactical_inspector.element.accent_line", name);
                case "Fade Background": return LocalizationManager.GetUiText("tactical_inspector.element.fade_background", name);
                default: return name;
            }
        }

        private static void DrawInspectorControlRow(string label, ConfigEntryBase entry, string description)
        {
            if (entry == null)
                return;

            if (_tacticalHudInspectorStackedControls)
            {
                GUILayout.BeginVertical();
                try
                {
                    GUILayout.Label(label ?? string.Empty, _settingNameStyle);
                    if (!string.IsNullOrWhiteSpace(description))
                        GUILayout.Label(description, _descriptionStyle, GUILayout.ExpandWidth(true));
                    GUILayout.Space(5f);
                    DrawValueControl(entry);
                }
                finally
                {
                    GUILayout.EndVertical();
                }
            }
            else
            {
                GUILayout.BeginHorizontal();
                try
                {
                    GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                    try
                    {
                        GUILayout.Label(label ?? string.Empty, _settingNameStyle);
                        if (!string.IsNullOrWhiteSpace(description))
                            GUILayout.Label(description, _descriptionStyle, GUILayout.ExpandWidth(true));
                    }
                    finally
                    {
                        GUILayout.EndVertical();
                    }

                    GUILayout.Space(18f);
                    GUILayout.BeginVertical(GUILayout.Width(_controlColumnWidth));
                    try
                    {
                        DrawValueControl(entry);
                    }
                    finally
                    {
                        GUILayout.EndVertical();
                    }
                }
                finally
                {
                    GUILayout.EndHorizontal();
                }
            }

            GUILayout.Space(6f);
            DrawRowSeparator();
            GUILayout.Space(6f);
        }

        private static string GetPositionHelpText(CompactHudPreset preset, bool xAxis)
        {
            if (preset == CompactHudPreset.CombatStrip)
                return xAxis
                    ? LocalizationManager.GetUiText("tactical_inspector.position_combat_x_desc", "Horizontal pixel offset from the Combat Strip reference position.")
                    : LocalizationManager.GetUiText("tactical_inspector.position_combat_y_desc", "Vertical pixel offset from the Combat Strip reference position.");

            return xAxis
                ? LocalizationManager.GetUiText("tactical_inspector.position_x_desc", "Horizontal screen position for this element.")
                : LocalizationManager.GetUiText("tactical_inspector.position_y_desc", "Vertical screen position for this element.");
        }

        private static void DrawTacticalHudAdvancedSettings(CompactHudPreset preset)
        {
            DrawLocalizedConfigInspectorControlRow(Plugin.AmmoCounterMode, "Ammo Counter Mode", "Choose magazine capacity (30/30) or same-caliber carried ammo (30/100), including spare magazines but excluding the equipped magazine.");
            DrawLocalizedConfigInspectorControlRow(Plugin.WeaponShowChamberAmmo, "Include Chambered Round", "Add a chambered round to the displayed current ammo value.");
            DrawLocalizedConfigInspectorControlRow(Plugin.WeaponUseLeadingZeros, "Ammo Leading Zeros", "Display ammo values such as 027 / 030.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusLowAmmoWarningEnabled, "Low Ammo Warning", "Enable the low-ammo warning for this preset.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusLowAmmoWarningThresholdPercent, "Low Ammo Threshold (%)", "Warn strictly below this magazine percentage.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusLowAmmoWarningSoundEnabled, "Low Ammo Warning Sound", "Play the low-ammo warning sound on subsequent shots.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusLowAmmoWarningVolume, "Low Ammo Warning Volume", "Low-ammo warning sound volume.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusLowAmmoWarningColor, "Low Ammo Warning Color", "Ammo count warning color.");

            if (preset == CompactHudPreset.TacticalGlass)
            {
                DrawLocalizedConfigInspectorControlRow(Plugin.TacticalGlassShowMagazineCapacity, "Show Magazine Capacity", "Show the maximum magazine capacity beside current ammo.");
                DrawLocalizedConfigInspectorControlRow(Plugin.TacticalGlassBackgroundVisible, "Background Visible", "Show the Tactical Glass surface and separator.");
                DrawLocalizedConfigInspectorControlRow(Plugin.TacticalGlassBackgroundOpacity, "Background Opacity", "Opacity of the Tactical Glass background surface.");
                return;
            }

            if (preset == CompactHudPreset.CombatStrip)
            {
                DrawLocalizedConfigInspectorControlRow(Plugin.StripAccent, "Accent Color", "Color used by the Combat Strip accent line and fade background.");
                return;
            }

            DrawLocalizedConfigInspectorControlRow(Plugin.StatusShowMaxHealth, "Show Maximum Health", "Display health as current / maximum.");
            DrawLocalizedConfigInspectorControlRow(Plugin.WeaponShowMagazineCapacity, "Show Magazine Capacity", "Show the maximum magazine capacity beside current ammo.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusHealthWarningPercent, "Low Health Threshold", "Health ratio where the warning color becomes active.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusHydrationWarningValue, "Low Hydration Threshold", "Hydration value where the warning color becomes active.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusEnergyWarningValue, "Low Energy Threshold", "Energy value where the warning color becomes active.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusHealthColor, "Health Line Color", "Normal health line and value color.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusHealthIconColor, "Health Icon Color", "Health icon color.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusHealthWarningColor, "Warning Color", "Color used for low health.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusHydrationColor, "Hydration Color", "Normal hydration color.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusEnergyColor, "Energy Color", "Normal energy color.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusHydrationWarningColor, "Low Hydration Color", "Independent low-hydration warning color.");
            DrawLocalizedConfigInspectorControlRow(Plugin.StatusEnergyWarningColor, "Low Energy Color", "Independent low-energy warning color.");
        }

        private static bool GetBoolValue(ConfigEntryBase entry, bool fallback)
        {
            return entry != null && entry.BoxedValue is bool ? (bool)entry.BoxedValue : fallback;
        }

        private static void ResetTacticalHudElement(TacticalHudElementBinding element)
        {
            Plugin.BeginConfigWriteBatch();
            try
            {
                ResetConfigEntryToDefault(element.Visible);
                ResetConfigEntryToDefault(element.X);
                ResetConfigEntryToDefault(element.Y);
                ResetConfigEntryToDefault(element.Scale);
                ResetConfigEntryToDefault(element.Opacity);
                Plugin.SaveConfig();
            }
            finally
            {
                Plugin.EndConfigWriteBatch(true);
            }
        }

        private static void ResetConfigEntryToDefault(ConfigEntryBase entry)
        {
            if (entry == null)
                return;
            try { entry.BoxedValue = entry.DefaultValue; }
            catch { }
        }
    }
}
