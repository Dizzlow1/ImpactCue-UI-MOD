using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static void DrawSetting(SettingView view)
        {
            var entry = view.Entry;
            if (entry == null)
                return;

            var rowStyle = ReferenceEquals(_keyboardSelectedEntry, entry)
                ? _settingRowSelectedStyle
                : _settingRowStyle;

            GUILayout.BeginVertical(rowStyle);
            try
            {
                GUILayout.Space(7f);

                if (view.CustomDrawer != null)
                {
                    GUILayout.BeginHorizontal();
                    try
                    {
                        GUILayout.BeginVertical(SettingExpandWidthOptions);
                        try
                        {
                            DrawSearchAwareLabel(view.Name, _settingNameStyle);
                            if (!string.IsNullOrWhiteSpace(view.Description))
                                DrawSearchAwareLabel(view.Description, _descriptionStyle, SettingExpandWidthOptions);
                        }
                        finally
                        {
                            GUILayout.EndVertical();
                        }

                        if (view.Beta)
                            GUILayout.Label("BETA", _advancedBadgeStyle, SettingBetaBadgeOptions);
                        if (view.Advanced)
                            GUILayout.Label("ADV", _advancedBadgeStyle, SettingAdvancedBadgeOptions);
                        GUILayout.Space(6f);
                        DrawModifiedSettingMarker(entry, false);
                        DrawSettingMenuButton(entry, false);
                    }
                    finally
                    {
                        GUILayout.EndHorizontal();
                    }

                    GUILayout.Space(8f);
                    try
                    {
                        view.CustomDrawer(entry);
                    }
                    catch (Exception ex)
                    {
                        GUILayout.Label(LocalizationManager.GetUiText("settings.error.action_failed", "Action failed") + ": " + ex.Message, _descriptionStyle);
                        if (Plugin.IsDebugLoggingEnabled)
                            Plugin.Debug("Custom setting drawer failed: " + (view.Name ?? "<unknown>") + " - " + ex.GetType().Name + ": " + ex.Message);
                    }

                    GUILayout.Space(5f);
                }
                else
                {
                    GUILayout.BeginHorizontal();
                    try
                    {
                        GUILayout.BeginVertical(SettingExpandWidthOptions);
                        try
                        {
                            GUILayout.BeginHorizontal();
                            try
                            {
                                DrawSearchAwareLabel(view.Name, _settingNameStyle, SettingExpandWidthOptions);
                                if (view.Beta)
                                    GUILayout.Label("BETA", _advancedBadgeStyle, SettingBetaBadgeOptions);
                                if (view.Advanced)
                                    GUILayout.Label("ADV", _advancedBadgeStyle, SettingAdvancedBadgeOptions);
                            }
                            finally
                            {
                                GUILayout.EndHorizontal();
                            }

                            if (!string.IsNullOrWhiteSpace(view.Description))
                                DrawSearchAwareLabel(view.Description, _descriptionStyle, SettingExpandWidthOptions);
                        }
                        finally
                        {
                            GUILayout.EndVertical();
                        }

                        GUILayout.Space(20f);

                        GUILayout.BeginVertical(GetSettingControlColumnOptions());
                        try
                        {
                            if (HasInlinePreview(entry))
                            {
                                GUILayout.BeginHorizontal();
                                try
                                {
                                    GUILayout.BeginVertical(SettingExpandWidthOptions);
                                    try
                                    {
                                        DrawValueControl(entry);
                                    }
                                    finally
                                    {
                                        GUILayout.EndVertical();
                                    }

                                    GUILayout.Space(5f);
                                    DrawInlinePreviewButton(entry);
                                }
                                finally
                                {
                                    GUILayout.EndHorizontal();
                                }
                            }
                            else
                            {
                                DrawValueControl(entry);
                            }
                        }
                        finally
                        {
                            GUILayout.EndVertical();
                        }

                        GUILayout.Space(6f);
                        DrawModifiedSettingMarker(entry, false);
                        DrawSettingMenuButton(entry, false);
                    }
                    finally
                    {
                        GUILayout.EndHorizontal();
                    }

                    GUILayout.Space(5f);
                }
            }
            finally
            {
                GUILayout.EndVertical();
            }

            DrawRowSeparator();
        }

        private static void DrawCompactSetting(SettingView view, float cardWidth, float cardHeight)
        {
            var entry = view.Entry;
            if (entry == null)
                return;

            var rowStyle = ReferenceEquals(_keyboardSelectedEntry, entry)
                ? _settingRowSelectedStyle
                : _cardStyle;

            GUILayout.BeginVertical(rowStyle, GetCompactCardLayoutOptions(cardWidth, cardHeight));
            try
            {
                GUILayout.Space(4f);

                GUILayout.BeginHorizontal();
                try
                {
                    DrawSearchAwareLabel(view.Name ?? string.Empty, _settingNameStyle, SettingExpandWidthOptions);
                    if (view.Beta)
                        GUILayout.Label("BETA", _advancedBadgeStyle, SettingBetaBadgeOptions);
                    if (view.Advanced)
                    {
                        GUILayout.Space(4f);
                        GUILayout.Label("ADV", _advancedBadgeStyle, SettingAdvancedBadgeOptions);
                    }
                    GUILayout.Space(4f);
                    DrawModifiedSettingMarker(entry, true);
                    DrawSettingMenuButton(entry, true);
                }
                finally
                {
                    GUILayout.EndHorizontal();
                }

                if (!string.IsNullOrWhiteSpace(view.Description))
                {
                    GUILayout.Space(2f);
                    DrawSearchAwareLabel(view.Description, _descriptionStyle, SettingExpandWidthOptions);
                }

                GUILayout.FlexibleSpace();
                GUILayout.Space(6f);

                if (HasInlinePreview(entry))
                {
                    GUILayout.BeginHorizontal();
                    try
                    {
                        GUILayout.BeginVertical(SettingExpandWidthOptions);
                        try
                        {
                            DrawValueControl(entry);
                        }
                        finally
                        {
                            GUILayout.EndVertical();
                        }

                        GUILayout.Space(6f);
                        DrawInlinePreviewButton(entry);
                    }
                    finally
                    {
                        GUILayout.EndHorizontal();
                    }
                }
                else
                {
                    DrawValueControl(entry);
                }

                GUILayout.Space(2f);
            }
            finally
            {
                GUILayout.EndVertical();
            }
        }

    }
}
