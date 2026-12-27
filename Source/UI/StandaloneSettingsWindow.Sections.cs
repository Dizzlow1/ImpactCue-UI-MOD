using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dizzlow.ImpactCue;

internal static partial class StandaloneSettingsWindow
{
    private sealed class SettingsSection
    {
        internal readonly SettingsTopic Topic;
        internal readonly string Id;
        internal readonly string Label;
        internal readonly List<SettingView> Items = new();

        internal SettingsSection(string tab, SettingsTopic topic)
        {
            Topic = topic;
            Id = tab + "/" + topic;
            Label = SectionLabel(tab, topic);
        }

        internal bool IsOpen => Topic == SettingsTopic.Main || ExpandedSections.Contains(Id);
    }

    private static readonly List<SettingsSection> VisibleSections = new();
    private static readonly HashSet<string> ExpandedSections = new(StringComparer.Ordinal);
    private static string _pendingSection;

    private static string SectionLabel(string tab, SettingsTopic topic) => topic switch
    {
        SettingsTopic.Layout => MenuLabel("Position & size", "位置とサイズ"),
        SettingsTopic.Colors when tab == "hit_marker" => MenuLabel("Kill color", "キル時の色"),
        SettingsTopic.Colors when tab == "compass_markers" => MenuLabel("Marker style", "マーカーの外観"),
        SettingsTopic.Colors => MenuLabel("Colors", "色"),
        SettingsTopic.Warnings => MenuLabel("Warnings", "警告"),
        SettingsTopic.Behavior when tab == "floating_damage" => MenuLabel("Multiple hits", "連続ヒット時の表示"),
        SettingsTopic.Behavior when tab == "kill_feed_elements" => MenuLabel("Boss icon", "ボスアイコン"),
        SettingsTopic.Behavior when tab == "kill_effect" => MenuLabel("Glow & flash", "発光とフラッシュ"),
        SettingsTopic.Behavior => MenuLabel("More options", "その他の設定"),
        SettingsTopic.Timing when tab == "armor_hit_icon" => MenuLabel("Animation", "アニメーション"),
        SettingsTopic.Timing => MenuLabel("Pitch & playback", "音程と再生タイミング"),
        SettingsTopic.Headshots when tab == "kill_sound" => MenuLabel("Headshots & bosses", "ヘッドショットとボス"),
        SettingsTopic.Headshots => MenuLabel("Headshots", "ヘッドショット"),
        SettingsTopic.Armor => MenuLabel("Armor hits", "アーマー命中音"),
        SettingsTopic.Identity when tab == "kill_feed" => MenuLabel("Victim details", "倒した相手の情報"),
        SettingsTopic.Identity => MenuLabel("Your kill icon", "自分のキルアイコン"),
        SettingsTopic.Reset => MenuLabel("Reset positions", "位置をリセット"),
        _ => string.Empty
    };

    private static void BuildSections(string tab)
    {
        VisibleSections.Clear();
        foreach (var item in ResponsiveSettingsBuffer)
        {
            var topic = ResponsiveSettingsBuffer.Count < 9 ? SettingsTopic.Main : SettingsTopics.For(tab, item.Entry.Definition.Key);
            SettingsSection target = null;
            foreach (var section in VisibleSections)
                if (section.Topic == topic) { target = section; break; }
            if (target == null)
            {
                target = new SettingsSection(tab, topic);
                VisibleSections.Add(target);
            }
            target.Items.Add(item);
        }
        VisibleSections.Sort((a, b) => ((int)a.Topic).CompareTo((int)b.Topic));
    }

    private static void SyncSectionState()
    {
        if (Event.current.type != EventType.Layout) return;
        foreach (var section in VisibleSections)
        {
            if (section.Topic == SettingsTopic.Main) continue;
            if (_pendingSection == section.Id)
            {
                if (!ExpandedSections.Add(section.Id))
                {
                    ExpandedSections.Remove(section.Id);
                    foreach (var item in section.Items)
                    {
                        if (ReferenceEquals(item.Entry, _keyboardSelectedEntry)) _keyboardSelectedEntry = null;
                        if (ReferenceEquals(item.Entry, _pendingSearchFocusEntry)) _pendingSearchFocusEntry = null;
                    }
                }
            }
            else if (_pendingSearchFocusEntry != null && !section.IsOpen)
            {
                foreach (var item in section.Items)
                    if (ReferenceEquals(item.Entry, _pendingSearchFocusEntry)) ExpandedSections.Add(section.Id);
            }
        }
        _pendingSection = null;
    }

    private static void DrawSectionHeading(SettingsSection section)
    {
        var rect = GUILayoutUtility.GetRect(100f, 36f, GUILayout.ExpandWidth(true), GUILayout.Height(36f));
        var hover = GetAnimatedButtonValue(ButtonHoverAnimations, section.Id,
            GUI.enabled && rect.Contains(Event.current.mousePosition) ? 1f : 0f, SettingsUiTheme.Motion.Hover);
        if (Event.current.type == EventType.Repaint)
        {
            var fill = Color.Lerp(SettingsUiTheme.Colors.CardSurface, SettingsUiTheme.Colors.ControlSurfaceHover, hover);
            DrawRoundedFillApprox(rect, fill, 8f);
            DrawMenuChevron(new Rect(rect.x + 8, rect.y, 26, rect.height), section.IsOpen,
                section.IsOpen ? GetInterfaceAccentColor() : SettingsUiTheme.Colors.TextSecondary);
            DrawFittedMenuLabel(new Rect(rect.x + 40f, rect.y, rect.width - 96f, rect.height), section.Label, _dropdownValueStyle);
            GUI.Label(new Rect(rect.xMax - 43, rect.y, 38, rect.height), section.Items.Count.ToString(), _smallStyle);
        }
        if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
        {
            CommitActiveNumericEdit();
            GUI.FocusControl(null);
            _pendingSection = section.Id;
        }
        GUILayout.Space(6);
    }

    private static void FocusPaintedSetting(SettingView view)
    {
        if (_pendingSearchFocusEntry == null || !ReferenceEquals(view.Entry, _pendingSearchFocusEntry) ||
            Event.current.type != EventType.Repaint) return;
        GUI.ScrollTo(GUILayoutUtility.GetLastRect());
        _pendingSearchFocusEntry = null;
    }

    private static void DrawVitalsContext()
    {
        if (_selectedCategory is not ("health" or "breath_bar")) return;
        if (Plugin.PlayerStatusHudEnabled != null && !Plugin.PlayerStatusHudEnabled.Value)
        {
            if (GUILayout.Button(MenuLabel("Compact HUD is off. Enable it", "コンパクトHUDをオンにする"), _buttonStyle, GUILayout.Height(32)))
            {
                Plugin.PlayerStatusHudEnabled.Value = true;
                Plugin.SaveConfig();
            }
            GUILayout.Space(6f);
        }
        if (_selectedCategory != "health" || Plugin.PlayerStatusHudPreset == null ||
            Plugin.PlayerStatusHudPreset.Value == CompactHudPreset.Default) return;
        GUILayout.Label(MenuLabel("Health is visible in the Default preset.", "体力を表示できるプリセットは Default です。"), _descriptionStyle);
        if (GUILayout.Button(MenuLabel("Choose HUD preset", "HUDプリセットを選ぶ"), _buttonStyle, GUILayout.Height(32)))
            OpenHudGallery(0);
        GUILayout.Space(8f);
    }
}
