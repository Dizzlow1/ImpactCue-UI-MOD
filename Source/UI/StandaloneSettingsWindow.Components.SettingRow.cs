using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static void DrawSettingStatus(SettingView view)
        {
            if (view.Beta && (_selectedMajorCategory == SettingsMajorCategoryId.Favorites || !string.IsNullOrEmpty(_search)))
                GUILayout.Label("Beta", _advancedBadgeStyle, SettingBetaBadgeOptions);
        }

        private static readonly GUILayoutOption[] SwitchLabelOptions =
            { GUILayout.ExpandWidth(true), GUILayout.MinHeight(30f) };
        private static readonly GUILayoutOption[] SwitchButtonOptions =
            { GUILayout.Width(46f), GUILayout.Height(30f) };

        private static bool IsSwitchRow(SettingView view) =>
            view.CustomDrawer == null && view.Entry.SettingType == typeof(bool) && !view.Beta &&
            !HasInlinePreview(view.Entry);

        private static void DrawSwitchRow(SettingView view)
        {
            GUILayout.BeginHorizontal();
            try
            {
                DrawSearchAwareLabel(view.Name, _settingNameStyle, SwitchLabelOptions);
                SettingHint(view.Description);
                GUILayout.Space(6f);
                var toggle = GUILayoutUtility.GetRect(46f, 30f, SwitchButtonOptions);
                DrawToggleAt(view.Entry, toggle, true);
                DrawModifiedSettingMarker(view.Entry, true, true);
                DrawSettingMenuButton(view.Entry, true);
            }
            finally { GUILayout.EndHorizontal(); }
        }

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
                if (IsSwitchRow(view) && string.IsNullOrWhiteSpace(_search))
                {
                    DrawSwitchRow(view);
                    return;
                }

                GUILayout.Space(3f);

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

                        DrawSettingStatus(view);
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

                    GUILayout.Space(3f);
                }
                else
                {
                    var stacked = _settingsPanelWidth < _controlColumnWidth + 415f * GetInterfaceFontScale() ||
                                  (_controlColumnWidth < 252 && HasInlinePreview(entry));
                    if (stacked) GUILayout.BeginVertical();
                    else GUILayout.BeginHorizontal();
                    try
                    {
                        GUILayout.BeginVertical(SettingExpandWidthOptions);
                        try
                        {
                            GUILayout.BeginHorizontal();
                            try
                            {
                                DrawSearchAwareLabel(view.Name, _settingNameStyle, SettingExpandWidthOptions);
                                if (string.IsNullOrEmpty(_search) && !view.Beta) SettingHint(view.Description);
                                DrawSettingStatus(view);
                            }
                            finally
                            {
                                GUILayout.EndHorizontal();
                            }

                            if ((view.Beta || !string.IsNullOrEmpty(_search)) && !string.IsNullOrWhiteSpace(view.Description))
                                DrawSearchAwareLabel(view.Description, _descriptionStyle, SettingExpandWidthOptions);
                        }
                        finally
                        {
                            GUILayout.EndVertical();
                        }

                        GUILayout.Space(stacked ? 8 : 20);
                        if (stacked) GUILayout.BeginHorizontal();
                        try
                        {
                            GUILayout.BeginVertical(stacked ? SettingExpandWidthOptions : GetSettingControlColumnOptions());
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

                                        GUILayout.Space(3f);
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
                        finally { if (stacked) GUILayout.EndHorizontal(); }
                    }
                    finally
                    {
                        if (stacked) GUILayout.EndVertical();
                        else GUILayout.EndHorizontal();
                    }

                    GUILayout.Space(3f);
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
                if (IsSwitchRow(view))
                {
                    GUILayout.FlexibleSpace();
                    DrawSwitchRow(view);
                    GUILayout.FlexibleSpace();
                }
                else DrawCompactValue(view);
            }
            finally { GUILayout.EndVertical(); }
            FocusPaintedSetting(view);
        }

        private static void DrawCompactValue(SettingView view)
        {
            var entry = view.Entry;
            GUILayout.BeginHorizontal();
            try
            {
                DrawSearchAwareLabel(view.Name ?? string.Empty, _settingNameStyle, SwitchLabelOptions);
                if (!view.Beta) SettingHint(view.Description);
                DrawSettingStatus(view);
                GUILayout.Space(4f);
                DrawModifiedSettingMarker(entry, true);
                DrawSettingMenuButton(entry, true);
            }
            finally
            {
                GUILayout.EndHorizontal();
            }

            if (view.Beta && !string.IsNullOrWhiteSpace(view.Description))
            {
                GUILayout.Space(2f);
                DrawSearchAwareLabel(view.Description, _descriptionStyle, SettingExpandWidthOptions);
            }

            GUILayout.FlexibleSpace();
            GUILayout.Space(4f);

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
        }
    }
}
