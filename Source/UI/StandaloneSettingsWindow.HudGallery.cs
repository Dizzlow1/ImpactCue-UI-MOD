using System;
using UnityEngine;

namespace Dizzlow.ImpactCue;

internal static partial class StandaloneSettingsWindow
{
    private static readonly object[] HudPresets =
        { CompactHudPreset.Default, CompactHudPreset.TacticalGlass, CompactHudPreset.CombatStrip };
    private static readonly string[] PresetHoverKeys = { "hud:default", "hud:glass", "hud:strip" };
    private static float _gallerySince;
    private static bool HudGalleryOpen => _selectionPopupEntry != null && ReferenceEquals(_selectionPopupEntry, Plugin.PlayerStatusHudPreset);

    private static void DrawTacticalHudPresetSelector(Rect row, CompactHudPreset current)
    {
        float hover = GetAnimatedButtonValue(ButtonHoverAnimations, "hud:picker",
            GUI.enabled && row.Contains(Event.current.mousePosition) ? 1f : 0f, 7.14f);
        if (Event.current.type == EventType.Repaint)
        {
            DrawRoundedFillApprox(row, Color.Lerp(SettingsUiTheme.Colors.ControlSurface,
                SettingsUiTheme.Colors.ControlSurfaceHover, hover), 8f);
            DrawFittedMenuLabel(new Rect(row.x + 12f, row.y, row.width - 44f, row.height),
                TacticalPresetLayout.Name(current), _dropdownValueStyle);
            MenuGlyph(MenuIcon.ChevronDown, new Rect(row.xMax - 27f, row.center.y - 8f, 16f, 16f), Color.white);
        }
        if (GUI.Button(row, GUIContent.none, GUIStyle.none)) OpenHudGallery(-1);
    }

    private static void OpenHudGallery(int focus)
    {
        if (Plugin.PlayerStatusHudPreset == null) return;
        OpenSelectionPopup(Plugin.PlayerStatusHudPreset, default, HudPresets, null);
        _tacticalHudCandidate = (uint)focus < HudPresets.Length ? focus : -1;
        ScrollToPreset();
    }

    private static void ScrollToPreset()
    {
        var max = ClassicHudLayout.GalleryScrollLimit(_selectionPopupRect);
        var index = _tacticalHudCandidate >= 0 ? _tacticalHudCandidate : (int)Plugin.PlayerStatusHudPreset.Value;
        _selectionPopupScroll.y = Mathf.Clamp(ClassicHudLayout.Option(_selectionPopupRect, index).y, 0, max);
    }

    private static void ChooseHudPreset(int index)
    {
        if (!HudGalleryOpen || (uint)index >= HudPresets.Length) return;
        CloseSelectionPopup();
        var next = (CompactHudPreset)HudPresets[index];
        if (Plugin.PlayerStatusHudPreset.Value == next) return;
        Plugin.PlayerStatusHudPreset.Value = next;
        _tacticalHudSelectedElement = string.Empty;
        _tacticalHudAdvancedOpen = _pendingHudDetails = false;
        _settingsScroll = Vector2.zero;
        _layoutDirty = true;
        _hudPageSince = Time.unscaledTime;
        Plugin.SaveConfig();
    }

    private static void HandleHudGalleryKeys(Event e)
    {
        int current = _tacticalHudCandidate >= 0 ? _tacticalHudCandidate : (int)Plugin.PlayerStatusHudPreset.Value;
        switch (e.keyCode)
        {
            case KeyCode.Escape: CloseSelectionPopup(); break;
            case KeyCode.Return:
            case KeyCode.KeypadEnter: ChooseHudPreset(current); break;
            case KeyCode.LeftArrow:
            case KeyCode.UpArrow: _tacticalHudCandidate = (current + HudPresets.Length - 1) % HudPresets.Length; break;
            case KeyCode.RightArrow:
            case KeyCode.DownArrow: _tacticalHudCandidate = (current + 1) % HudPresets.Length; break;
            default: return;
        }
        if (HudGalleryOpen) ScrollToPreset();
        e.Use();
    }

    private static void DrawHudGallery(Rect box)
    {
        var e = Event.current;
        var accent = GetInterfaceAccentColor();
        float enter = MotionProgress(_gallerySince, .18f);
        var close = new Rect(box.width - 48f, 14f, 32f, 32f);
        if (e.type == EventType.Repaint)
        {
            DrawRoundedFillApprox(box, SettingsUiTheme.Colors.CardSurface, 14f);
            GUI.Label(new Rect(20f, 10f, box.width - 82f, 42f), MenuLabel("Choose a preset", "プリセットを選択"), _hudHeadingStyle);
            DrawRoundedFillApprox(close, close.Contains(e.mousePosition) ? SettingsUiTheme.Colors.ControlSurfaceHover :
                SettingsUiTheme.Colors.ControlSurface, 8f);
            MenuGlyph(MenuIcon.Close, new Rect(close.x + 8f, close.y + 8f, 16f, 16f), Color.white);
        }
        if (GUI.Button(close, GUIContent.none, GUIStyle.none)) { CloseSelectionPopup(); return; }

        var viewport = new Rect(18f, 59f, box.width - 36f, box.height - 76f);
        float limit = ClassicHudLayout.GalleryScrollLimit(box);
        if (e.type == EventType.ScrollWheel && viewport.Contains(e.mousePosition))
        {
            _selectionPopupScroll.y = Mathf.Clamp(_selectionPopupScroll.y + e.delta.y * 32f, 0, limit);
            e.Use();
        }
        int chosen = -1;
        GUI.BeginGroup(viewport);
        try
        {
            for (int i = 0; i < HudPresets.Length; i++)
            {
                var hit = ClassicHudLayout.Option(box, i);
                hit.y += 4f - _selectionPopupScroll.y;
                var preset = (CompactHudPreset)HudPresets[i];
                bool current = Plugin.PlayerStatusHudPreset.Value == preset;
                bool hover = hit.Contains(e.mousePosition) && e.mousePosition.y >= 0 && e.mousePosition.y < viewport.height;
                bool focus = i == _tacticalHudCandidate;
                float lift = GetAnimatedButtonValue(ButtonHoverAnimations, PresetHoverKeys[i],
                    hover || focus ? 1f : 0f, 7.14f);
                if (e.type == EventType.Repaint && hit.yMax >= 0 && hit.y < viewport.height)
                {
                    var face = hit;
                    face.y += (1f - enter) * 4f - lift * 3f;
                    var normal = Color.Lerp(SettingsUiTheme.Colors.ControlSurface, SettingsUiTheme.Colors.ControlSurfaceHover, lift);
                    var fill = current ? Color.Lerp(normal, accent, .12f) : normal;
                    DrawRoundedPanelApprox(face, fill, focus || (current && _tacticalHudCandidate < 0) ? accent : normal, 11f);
                    var sample = new Rect(face.x + 7f, face.y + 7f, face.width - 14f, face.height - 76f);
                    DrawRoundedFillApprox(sample, SettingsUiTheme.Colors.WindowSurface, 8f);
                    DrawPresetSample(sample, preset, true);
                    var caption = new Rect(face.x + 14f, face.yMax - 50f - 15f * lift, face.width - 53f, 32f);
                    DrawFittedMenuLabel(caption, TacticalPresetLayout.PresetNames[i], _hudHeadingStyle);
                    if ((hover || focus) && lift > .7f)
                    {
                        var detail = preset switch
                        {
                            CompactHudPreset.TacticalGlass => MenuLabel("Ammo & grenades", "残弾・グレネード"),
                            CompactHudPreset.CombatStrip => MenuLabel("Weapon, ammo & fire mode", "武器・残弾・射撃モード"),
                            _ => MenuLabel("Health, water & ammo", "体力・水分・残弾")
                        };
                        DrawFittedMenuLabel(new Rect(caption.x, face.yMax - 34f, face.width - 28f, 26f), detail, _smallStyle);
                    }
                    MenuGlyph(current ? MenuIcon.Check : MenuIcon.ChevronRight,
                        new Rect(face.xMax - 32f, caption.center.y - 9f, 18f, 18f), accent);
                }
                if (GUI.Button(hit, GUIContent.none, GUIStyle.none)) chosen = i;
            }
        }
        finally { GUI.EndGroup(); }
        if (limit > 0f)
            DrawMenuScrollbar(new Rect(box.width - 16f, viewport.y, 14f, viewport.height), limit);
        if (chosen >= 0) ChooseHudPreset(chosen);
    }
}
