using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dizzlow.ImpactCue;

internal static partial class StandaloneSettingsWindow
{
    private static readonly string[] TacticalGroups = {
        "hud_general", "vitals", "stamina_hud", "current_weapon", "magazine_hud", "armor_zones",
        "crosshair", "compass", "raid_info", "vanilla_hud", "more"
    };

    private static string TacticalGroup(string id)
    {
        if (id == null) return string.Empty;
        if (id.StartsWith("compass_", StringComparison.Ordinal)) return "compass";
        if (id.StartsWith("crosshair_", StringComparison.Ordinal)) return "crosshair";
        if (id is "health" or "breath_bar") return "vitals";
        if (id is "raid_start_location" or "btr_passenger_hud") return "raid_info";
        return Array.IndexOf(TacticalGroups, id) >= 0 ? id : "more";
    }

    private static string CompactTacticalTab(string id) => id switch
    {
        "hud_general" => MenuLabel("HUD presets", "プリセット"),
        "vitals" => MenuLabel("Health & breath", "体力・息止め"),
        "health" => MenuLabel("Health", "体力"),
        "breath_bar" => MenuLabel("Hold breath", "息止め"),
        "more" => MenuLabel("Other", "その他"),
        "stamina_hud" => MenuLabel("Stamina", "スタミナ"),
        "current_weapon" => MenuLabel("Weapon", "武器"),
        "magazine_hud" => MenuLabel("Magazines", "マガジン"),
        "armor_zones" => MenuLabel("Armor", "防具"),
        "vanilla_hud" => MenuLabel("Game HUD", "ゲーム標準HUD"),
        "crosshair" => MenuLabel("Crosshair", "照準"),
        "compass" => MenuLabel("Compass", "コンパス"),
        "raid_info" => MenuLabel("Raid info", "レイド情報"),
        "raid_start_location" => MenuLabel("Location", "開始地点"),
        "btr_passenger_hud" => MenuLabel("BTR seats", "BTR 座席"),
        "compass_general" or "crosshair_general" => MenuLabel("General", "基本"),
        "compass_appearance" or "crosshair_appearance" => MenuLabel("Appearance", "外観"),
        "compass_markers" => MenuLabel("Markers", "マーカー"),
        "compass_arc" => MenuLabel("Arc", "円弧"),
        "compass_focus_rail" => MenuLabel("Focus rail", "フォーカスレール"),
        "crosshair_custom" => MenuLabel("Shape", "形状"),
        "crosshair_internal" => MenuLabel("Options", "詳細設定"),
        _ => null
    };

    private static readonly List<(string Id, string Target, string Text, float Width)> FolderTabs = new(12);

    private static void BuildFolderTabs(bool tactical)
    {
        FolderTabs.Clear();
        int count = tactical ? TacticalGroups.Length : Categories.Count;
        for (int i = 0; i < count; i++)
        {
            var id = tactical ? TacticalGroups[i] : Categories[i];
            string target = id;
            if (tactical)
            {
                target = null;
                foreach (var child in Categories)
                {
                    if (TacticalGroup(child) != id) continue;
                    target = child;
                    break;
                }
                if (target == null) continue;
            }
            var text = GetCompactSubcategoryLabel(id);
            FolderTabs.Add((id, target, text, GetSubcategoryTabWidth(text)));
        }
    }

    private static void DrawTacticalTabs(float width)
    {
        var active = TacticalGroup(_selectedCategory);
        if (active is not ("compass" or "crosshair" or "raid_info" or "vitals" or "more")) return;
        const float gap = 4f, height = 30f;
        string chosen = null;
        float used = 0f;
        GUILayout.BeginHorizontal(GUILayout.Height(height));
        try
        {
            foreach (var id in Categories)
            {
                if (TacticalGroup(id) != active) continue;
                var text = GetCompactSubcategoryLabel(id);
                float w = Mathf.Clamp(GetSubcategoryTabWidth(text) - 4f, 52f, width);
                if (used > 0f && used + gap + w > width)
                {
                    GUILayout.FlexibleSpace();
                    GUILayout.EndHorizontal();
                    GUILayout.Space(3f);
                    GUILayout.BeginHorizontal(GUILayout.Height(height));
                    used = 0f;
                }
                if (used > 0f) { GUILayout.Space(gap); used += gap; }
                var rect = GUILayoutUtility.GetRect(w, height, GUILayout.Width(w), GUILayout.Height(height));
                if (DrawSubcategoryTab(rect, text, id == _selectedCategory, id)) chosen = id;
                used += w;
            }
            GUILayout.FlexibleSpace();
        }
        finally { GUILayout.EndHorizontal(); }
        GUILayout.Space(7f);
        if (chosen != null && chosen != _selectedCategory) ActivateSettingsTab(chosen);
    }

    private static void ActivateSettingsTab(string id)
    {
        CloseSelectionPopup();
        _search = string.Empty;
        _searchSuggestionsDirty = _searchResultsDirty = true;
        _pendingSearchFocusEntry = _directSearchEntry = null;
        SearchSuggestions.Clear();
        SearchSuggestionKeys.Clear();
        GUI.FocusControl(null);
        _selectedCategory = id;
        _subCategoryCenterPending = true;
        _settingsScroll = Vector2.zero;
        _keyboardSelectedEntry = null;
        _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
        _settingsVisualPreviewUntil = 0f;
        ClearResetConfirmation();
    }
}
