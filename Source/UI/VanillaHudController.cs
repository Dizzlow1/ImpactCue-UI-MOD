using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class VanillaHudController
    {
        private sealed class PanelState
        {
            internal GameObject GameObject;
            internal CanvasGroup CanvasGroup;
            internal bool AddedCanvasGroup;
            internal bool Suppressed;
            internal float OriginalAlpha = 1f;
            internal bool OriginalInteractable = true;
            internal bool OriginalBlocksRaycasts = true;
            internal bool OriginalIgnoreParentGroups;
        }

        private static object _battleUi;
        private static float _nextApplyAt;
        private static readonly Dictionary<string, PanelState> Panels =
            new Dictionary<string, PanelState>(StringComparer.Ordinal);

        internal static void Bind(object battleUi)
        {
            if (battleUi == null)
                return;

            if (!ReferenceEquals(_battleUi, battleUi))
            {
                RestoreAllPanels();
                _battleUi = battleUi;
                Panels.Clear();
            }

            ApplySuppression();
        }

        internal static void Update(float now)
        {
            if (now < _nextApplyAt)
                return;

            _nextApplyAt = now + 0.25f;
            ApplySuppression();
        }

        internal static void ApplySuppression()
        {
            if (_battleUi == null)
                return;

            var impactCueEnabled = Plugin.ImpactCueEnabled == null || Plugin.ImpactCueEnabled.Value;
            ApplyPanel("_ammoCountPanel", impactCueEnabled && Plugin.HideVanillaAmmoPanel != null && Plugin.HideVanillaAmmoPanel.Value);
        }

        internal static void Reset()
        {
            RestoreAllPanels();
            Panels.Clear();
            _battleUi = null;
            _nextApplyAt = 0f;
        }

        private static void ApplyPanel(string fieldName, bool hide)
        {
            var state = ResolvePanel(fieldName);
            if (state == null || state.GameObject == null || state.CanvasGroup == null)
                return;

            try
            {
                if (hide)
                {
                    if (!state.Suppressed)
                    {
                        state.OriginalAlpha = state.CanvasGroup.alpha;
                        state.OriginalInteractable = state.CanvasGroup.interactable;
                        state.OriginalBlocksRaycasts = state.CanvasGroup.blocksRaycasts;
                        state.OriginalIgnoreParentGroups = state.CanvasGroup.ignoreParentGroups;
                        state.Suppressed = true;
                    }

                    state.CanvasGroup.alpha = 0f;
                    state.CanvasGroup.interactable = false;
                    state.CanvasGroup.blocksRaycasts = false;
                }
                else if (state.Suppressed)
                {
                    RestorePanel(state);
                }
            }
            catch
            {
            }
        }

        private static PanelState ResolvePanel(string fieldName)
        {
            if (Panels.TryGetValue(fieldName, out var cached))
                return cached;

            if (_battleUi == null)
                return null;

            try
            {
                var field = AccessTools.Field(_battleUi.GetType(), fieldName);
                if (field == null)
                    return null;

                var value = field.GetValue(_battleUi);
                GameObject gameObject = null;
                if (value is GameObject direct)
                    gameObject = direct;
                else if (value is Component component)
                    gameObject = component.gameObject;
                else if (value != null)
                {
                    var property = value.GetType().GetProperty(
                        "gameObject",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    gameObject = property != null ? property.GetValue(value, null) as GameObject : null;
                }

                if (gameObject == null)
                    return null;

                var canvasGroup = gameObject.GetComponent<CanvasGroup>();
                var addedCanvasGroup = false;
                if (canvasGroup == null)
                {
                    canvasGroup = gameObject.AddComponent<CanvasGroup>();
                    addedCanvasGroup = canvasGroup != null;
                }

                if (canvasGroup == null)
                    return null;

                var state = new PanelState
                {
                    GameObject = gameObject,
                    CanvasGroup = canvasGroup,
                    AddedCanvasGroup = addedCanvasGroup
                };
                Panels[fieldName] = state;
                return state;
            }
            catch
            {
                return null;
            }
        }

        private static void RestorePanel(PanelState state)
        {
            if (state == null || state.CanvasGroup == null || !state.Suppressed)
                return;

            try
            {
                state.CanvasGroup.alpha = state.OriginalAlpha;
                state.CanvasGroup.interactable = state.OriginalInteractable;
                state.CanvasGroup.blocksRaycasts = state.OriginalBlocksRaycasts;
                state.CanvasGroup.ignoreParentGroups = state.OriginalIgnoreParentGroups;
            }
            catch
            {
            }
            finally
            {
                state.Suppressed = false;
            }
        }

        private static void RestoreAllPanels()
        {
            foreach (var pair in Panels)
                RestorePanel(pair.Value);
        }
    }
}
