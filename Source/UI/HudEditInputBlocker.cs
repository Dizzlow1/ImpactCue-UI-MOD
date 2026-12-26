using System;
using EFT;
using EFT.InputSystem;
using HarmonyLib;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class HudEditInputBlocker
    {
        private static bool _applied;
        private static bool _cursorOwned;
        private static CursorLockMode _previousCursorLockState;
        private static bool _previousCursorVisible;

        internal static bool Active =>
            (Plugin.HudPositionEditMode != null && Plugin.HudPositionEditMode.Value) ||
            StandaloneSettingsWindow.IsOpen ||
            StandaloneSettingsWindow.IsHudEditorPanelOpen;

        internal static void Apply(Harmony harmony)
        {
            if (_applied || harmony == null)
                return;

            _applied = true;
            try
            {
                var translateCommand = AccessTools.Method(
                    typeof(GamePlayerOwner),
                    "TranslateCommand");

                if (translateCommand != null)
                {
                    harmony.Patch(
                        translateCommand,
                        prefix: new HarmonyMethod(typeof(HudEditInputBlocker),
                            nameof(TranslateCommandPrefix)));
                }
                else
                {
                    Plugin.Log?.LogWarning("ImpactCue HUD editor: GamePlayerOwner.TranslateCommand was not found.");
                }
            }
            catch (Exception ex)
            {
                Plugin.Log?.LogWarning("ImpactCue HUD editor input blocker initialized partially: " +
                    ex.GetType().Name + ": " + ex.Message);
            }
        }

        internal static void Update()
        {
            RefreshCursorState();
        }

        internal static void LateUpdate()
        {
            RefreshCursorState();
        }

        internal static void RefreshCursorState()
        {
            if (Active)
            {
                if (!_cursorOwned)
                {
                    try
                    {
                        _previousCursorLockState = Cursor.lockState;
                        _previousCursorVisible = Cursor.visible;
                        _cursorOwned = true;
                    }
                    catch
                    {
                        _cursorOwned = false;
                    }
                }

                ForceCursorAvailable();
                return;
            }

            ReleaseCursorOwnership();
        }

        private static void ForceCursorAvailable()
        {
            try
            {
                if (Cursor.lockState != CursorLockMode.None)
                    Cursor.lockState = CursorLockMode.None;
                if (!Cursor.visible)
                    Cursor.visible = true;
            }
            catch { }
        }

        private static void ReleaseCursorOwnership()
        {
            if (!_cursorOwned)
                return;

            try
            {
                Cursor.lockState = _previousCursorLockState;
                Cursor.visible = _previousCursorVisible;
            }
            catch { }
            finally
            {
                _cursorOwned = false;
            }
        }

        internal static void Shutdown()
        {
            ReleaseCursorOwnership();
            _applied = false;
        }

        private static bool TranslateCommandPrefix(ref InputNode.ETranslateResult __result)
        {
            if (!Active)
                return true;

            __result = InputNode.ETranslateResult.Block;
            return false;
        }
    }
}
