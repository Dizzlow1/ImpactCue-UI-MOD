using System;
using EFT;
using EFT.InputSystem;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class HudEditInputBlocker
    {
        private static bool _cursorOwned;
        private static CursorLockMode _previousCursorLockState;
        private static bool _previousCursorVisible;

        internal static bool Active =>
            (Plugin.HudPositionEditMode != null && Plugin.HudPositionEditMode.Value) ||
            StandaloneSettingsWindow.IsOpen ||
            StandaloneSettingsWindow.IsHudEditorPanelOpen;

        internal static void Apply() =>
            ImpactPatch.Install<ImpactCueInputPatch>(typeof(GamePlayerOwner), "TranslateCommand", typeof(ECommand));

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
        }

        private sealed class ImpactCueInputPatch : ImpactPatch
        {
            [PatchPrefix]
            private static bool TranslateCommandPrefix(ref InputNode.ETranslateResult __result)
            {
                if (!Active)
                    return true;

                __result = InputNode.ETranslateResult.Block;
                return false;
            }
        }
    }
}
