using System;
using EFT.UI;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;

namespace Dizzlow.ImpactCue;

internal static class VanillaHudController
{
    private static EftBattleUIScreen _screen;
    private static CanvasGroup _group;
    private static bool _added;
    private static float _originalAlpha;
    private static bool _interactive, _blocks;
    private static float _nextCheck, _nextWarning;

    internal static void Bind(object screen)
    {
        if (RuntimeValue.IsMissing(screen)) return;
        var battle = screen as EftBattleUIScreen ?? (screen as Il2CppObjectBase)?.TryCast<EftBattleUIScreen>();
        if (battle == null) return;
        if (RuntimeValue.IsMissing(_screen) || _screen != battle)
        {
            Restore();
            _screen = battle;
        }
        ApplySuppression();
    }

    internal static void Update(float now)
    {
        if (now < _nextCheck) return;
        _nextCheck = now + 0.25f;
        ApplySuppression();
    }

    private static void ApplySuppression()
    {
        try
        {
            if (RuntimeValue.IsMissing(_screen) || _screen == null || !Plugin.ImpactCueEnabled.Value || !Plugin.HideVanillaAmmoPanel.Value || RaidReadout.Hidden)
            {
                Restore();
                return;
            }
            var panel = _screen._ammoCountPanel;
            if (panel == null) { Restore(); return; }
            if (RuntimeValue.IsMissing(_group) || _group == null || _group.gameObject != panel.gameObject)
            {
                Restore();
                var existing = panel.gameObject.GetComponent<CanvasGroup>();
                _added = existing == null;
                _group = _added ? panel.gameObject.AddComponent<CanvasGroup>() : existing;
                if (_group == null) return;
                _originalAlpha = _group.alpha;
                _interactive = _group.interactable;
                _blocks = _group.blocksRaycasts;
            }
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;
        }
        catch (Exception ex)
        {
            var now = Time.realtimeSinceStartup;
            if (now < _nextWarning) return;
            _nextWarning = now + 30f;
            Plugin.Log?.LogWarning("Ammo panel: " + ex.Message);
        }
    }

    private static void Restore()
    {
        var group = _group;
        _group = null;
        if (RuntimeValue.IsMissing(group) || group == null) return;
        group.alpha = _originalAlpha;
        group.interactable = _interactive;
        group.blocksRaycasts = _blocks;
        if (_added) UnityEngine.Object.Destroy(group);
    }

    internal static void Reset()
    {
        _screen = null;
        _nextCheck = 0f;
        try { Restore(); }
        catch (Exception ex) { Plugin.Debug("Ammo panel reset: " + ex.Message); }
    }
}
