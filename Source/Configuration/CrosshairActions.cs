using System;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    public sealed partial class Plugin
    {
        private static void DrawPreviewCrosshairButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("preview.crosshair", "PREVIEW CROSSHAIR"),
                    StandaloneSettingsWindow.ActionButtonKind.Preview,
                    40f,
                    "preview:crosshair"))
                return;

            ImpactGui.PreviewCrosshair(2.5f);
            entry.BoxedValue = false;
        }

        private static void DrawSaveCustomCrosshairButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("save.crosshair.custom", "SAVE MANUAL PRESET"),
                    StandaloneSettingsWindow.ActionButtonKind.Primary,
                    38f,
                    "save:crosshair:custom"))
                return;

            SaveCustomCrosshairPreset();
            ImpactGui.PreviewCrosshair(2.0f);
            entry.BoxedValue = false;
        }

        private static void DrawLoadCustomCrosshairButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("load.crosshair.custom", "LOAD SAVED MANUAL"),
                    StandaloneSettingsWindow.ActionButtonKind.Preview,
                    38f,
                    "load:crosshair:custom"))
                return;

            if (LoadCustomCrosshairPreset())
                ImpactGui.PreviewCrosshair(2.0f);
            entry.BoxedValue = false;
        }

        private static void DrawResetCrosshairButton(ConfigEntryBase entry)
        {
            if (!StandaloneSettingsWindow.DrawActionButton(
                    LocalizationManager.GetUiText("reset.crosshair", "RESET CROSSHAIR"),
                    StandaloneSettingsWindow.ActionButtonKind.Danger,
                    38f,
                    "reset:crosshair"))
                return;

            ResetCrosshairSettings();
            ImpactGui.PreviewCrosshair(2.0f);
            entry.BoxedValue = false;
        }

        internal static bool IsCrosshairFavorite(CrosshairPreset preset)
        {
            var index = (int)preset;
            if (CrosshairFavoriteMask == null || index < 0 || index >= 30)
                return false;

            return (CrosshairFavoriteMask.Value & (1 << index)) != 0;
        }

        internal static void ToggleCrosshairFavorite(CrosshairPreset preset)
        {
            var index = (int)preset;
            if (CrosshairFavoriteMask == null || index < 0 || index >= 30)
                return;

            CrosshairFavoriteMask.Value ^= 1 << index;
            SaveConfig();
        }

        private static void SaveCustomCrosshairPreset()
        {
            RunCrosshairConfigBatch(delegate
            {
                if (CrosshairSavedCustomColor != null && CrosshairColor != null)
                    CrosshairSavedCustomColor.Value = CrosshairColor.Value;
                if (CrosshairSavedCustomOpacity != null && CrosshairOpacity != null)
                    CrosshairSavedCustomOpacity.Value = CrosshairOpacity.Value;
                if (CrosshairSavedCustomScale != null && CrosshairScale != null)
                    CrosshairSavedCustomScale.Value = CrosshairScale.Value;
                if (CrosshairSavedCustomThickness != null && CrosshairThickness != null)
                    CrosshairSavedCustomThickness.Value = CrosshairThickness.Value;
                if (CrosshairSavedCustomGap != null && CrosshairGap != null)
                    CrosshairSavedCustomGap.Value = CrosshairGap.Value;
                if (CrosshairSavedCustomOutline != null && CrosshairOutline != null)
                    CrosshairSavedCustomOutline.Value = CrosshairOutline.Value;
                if (CrosshairSavedCustomOutlineOpacity != null && CrosshairOutlineOpacity != null)
                    CrosshairSavedCustomOutlineOpacity.Value = CrosshairOutlineOpacity.Value;
                if (CrosshairSavedCustomCenterDot != null && CrosshairCenterDot != null)
                    CrosshairSavedCustomCenterDot.Value = CrosshairCenterDot.Value;
                if (CrosshairSavedCustomRotation != null && CrosshairRotation != null)
                    CrosshairSavedCustomRotation.Value = CrosshairRotation.Value;
                if (CrosshairCustomSaved != null)
                    CrosshairCustomSaved.Value = true;
                if (CrosshairPresetEntry != null)
                    CrosshairPresetEntry.Value = CrosshairPreset.Custom;
            });
        }

        private static bool LoadCustomCrosshairPreset()
        {
            if (CrosshairCustomSaved == null || !CrosshairCustomSaved.Value)
                return false;

            RunCrosshairConfigBatch(delegate
            {
                if (CrosshairPresetEntry != null)
                    CrosshairPresetEntry.Value = CrosshairPreset.Custom;
                if (CrosshairColor != null && CrosshairSavedCustomColor != null)
                    CrosshairColor.Value = CrosshairSavedCustomColor.Value;
                if (CrosshairOpacity != null && CrosshairSavedCustomOpacity != null)
                    CrosshairOpacity.Value = CrosshairSavedCustomOpacity.Value;
                if (CrosshairScale != null && CrosshairSavedCustomScale != null)
                    CrosshairScale.Value = CrosshairSavedCustomScale.Value;
                if (CrosshairThickness != null && CrosshairSavedCustomThickness != null)
                    CrosshairThickness.Value = CrosshairSavedCustomThickness.Value;
                if (CrosshairGap != null && CrosshairSavedCustomGap != null)
                    CrosshairGap.Value = CrosshairSavedCustomGap.Value;
                if (CrosshairOutline != null && CrosshairSavedCustomOutline != null)
                    CrosshairOutline.Value = CrosshairSavedCustomOutline.Value;
                if (CrosshairOutlineOpacity != null && CrosshairSavedCustomOutlineOpacity != null)
                    CrosshairOutlineOpacity.Value = CrosshairSavedCustomOutlineOpacity.Value;
                if (CrosshairCenterDot != null && CrosshairSavedCustomCenterDot != null)
                    CrosshairCenterDot.Value = CrosshairSavedCustomCenterDot.Value;
                if (CrosshairRotation != null && CrosshairSavedCustomRotation != null)
                    CrosshairRotation.Value = CrosshairSavedCustomRotation.Value;
            });
            return true;
        }

        internal static void SelectExternalCrosshair(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName) || !ExternalCrosshairManager.Contains(fileName))
                return;

            RunCrosshairConfigBatch(delegate
            {
                if (CrosshairImageFile != null)
                    CrosshairImageFile.Value = fileName;
                if (CrosshairPresetEntry != null)
                    CrosshairPresetEntry.Value = CrosshairPreset.UserImage;
            });
        }

        internal static void ResetCrosshairSettings()
        {
            RunCrosshairConfigBatch(delegate
            {
                if (CrosshairEnabled != null) CrosshairEnabled.Value = false;
                if (CrosshairPresetEntry != null) CrosshairPresetEntry.Value = CrosshairPreset.ClassicCross;
                if (CrosshairImageFile != null) CrosshairImageFile.Value = string.Empty;
                if (CrosshairColor != null) CrosshairColor.Value = Color.white;
                if (CrosshairOpacity != null) CrosshairOpacity.Value = 0.96f;
                if (CrosshairScale != null) CrosshairScale.Value = 1.00f;
                if (CrosshairThickness != null) CrosshairThickness.Value = 2.00f;
                if (CrosshairGap != null) CrosshairGap.Value = 8.00f;
                if (CrosshairOutline != null) CrosshairOutline.Value = true;
                if (CrosshairOutlineOpacity != null) CrosshairOutlineOpacity.Value = 0.78f;
                if (CrosshairCenterDot != null) CrosshairCenterDot.Value = false;
                if (CrosshairRotation != null) CrosshairRotation.Value = 0f;
                if (CrosshairOffsetX != null) CrosshairOffsetX.Value = 0f;
                if (CrosshairOffsetY != null) CrosshairOffsetY.Value = 0f;
                if (CrosshairShowWhileAds != null) CrosshairShowWhileAds.Value = true;
                if (CrosshairShowWhileScoped != null) CrosshairShowWhileScoped.Value = true;
                if (CrosshairEnemyColorChangeEnabled != null) CrosshairEnemyColorChangeEnabled.Value = false;
                if (CrosshairEnemyHoverColor != null) CrosshairEnemyHoverColor.Value = Color.red;
            });
        }

        private static void RunCrosshairConfigBatch(Action changes)
        {
            if (changes == null)
                return;

            var config = Instance != null ? Instance.Config : null;
            if (config == null)
            {
                changes();
                return;
            }

            var previousSaveOnSet = config.SaveOnConfigSet;
            try
            {
                config.SaveOnConfigSet = false;
                changes();
            }
            finally
            {
                config.SaveOnConfigSet = previousSaveOnSet;
                try { config.Save(); }
                catch (Exception ex)
                {
                    Log?.LogWarning("Crosshair config save failed: " + ex.GetType().Name + ": " + ex.Message);
                }
            }
        }
    }
}
