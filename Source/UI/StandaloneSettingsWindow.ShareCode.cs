using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private const string ShareCodeInputControlName = "ImpactCueShareCodeInput";
        private static string _shareMessage = string.Empty;
        private static GUIStyle _shareInputStyle;
        private static GUIStyle _shareInputStyleSource;
        private static string _shareInput = string.Empty;
        private static string _sharePreviewSnapshot = string.Empty;
        private static List<KeyValuePair<ConfigEntryBase, string>> _sharePending;
        private static int _shareMissing;

        private static void DrawShareCodePreferences(float width)
        {
            DrawInterfacePreferenceSection(LocalizationManager.GetUiText("settings.share.title", "SHARE HUD SETTINGS"));
            GUILayout.Label(LocalizationManager.GetUiText("settings.share.help",
                "Copy your HUD settings as a code, or paste a code from someone else. Custom image and sound files are not embedded. Personal UI and hotkey settings are excluded."), _descriptionStyle);
            GUILayout.Space(5f);
            if (DrawActionButton(LocalizationManager.GetUiText("settings.share.copy", "COPY SETTINGS CODE"),
                ActionButtonKind.Primary, 32f, "share:copy"))
            {
                try
                {
                    int count;
                    var code = ImpactCueShareCode.Export(Plugin.Instance.Config, out count);
                    GUIUtility.systemCopyBuffer = code;
                    _shareMessage = LocalizationManager.GetUiText("settings.share.copied", "Copied settings code to clipboard.") + " (" + count + ")";
                }
                catch (Exception ex) { _shareMessage = ex.Message; }
            }
            GUILayout.Space(6f);
            GUILayout.Label(LocalizationManager.GetUiText("settings.share.input",
                "PASTE OR TYPE SHARE CODE"), _descriptionStyle);
            if (_shareInputStyle == null || !ReferenceEquals(_shareInputStyleSource, _textFieldStyle))
            {
                _shareInputStyleSource = _textFieldStyle;
                _shareInputStyle = new GUIStyle(_textFieldStyle ?? GUI.skin.textArea)
                {
                    wordWrap = true,
                    alignment = TextAnchor.UpperLeft
                };
            }
            GUI.SetNextControlName(ShareCodeInputControlName);
            var typed = GUILayout.TextArea(_shareInput ?? string.Empty, ImpactCueShareCode.MaxCodeLength,
                _shareInputStyle, GUILayout.Height(108f), GUILayout.ExpandWidth(true));
            var inputEvent = Event.current;
            if (inputEvent != null && inputEvent.type == EventType.MouseDown &&
                inputEvent.button == 0 && GUILayoutUtility.GetLastRect().Contains(inputEvent.mousePosition) &&
                !string.Equals(GUI.GetNameOfFocusedControl(), ShareCodeInputControlName, StringComparison.Ordinal))
            {
                GUI.FocusControl(ShareCodeInputControlName);
            }
            if (!string.Equals(typed, _shareInput, StringComparison.Ordinal))
            {
                _shareInput = typed;
                _sharePending = null;
                _sharePreviewSnapshot = string.Empty;
                _shareMessage = string.Empty;
            }
            GUILayout.Space(4f);
            if (DrawActionButton(LocalizationManager.GetUiText("settings.share.preview", "CHECK ENTERED CODE"),
                ActionButtonKind.Standard, 32f, "share:preview"))
            {
                try
                {
                    _sharePreviewSnapshot = _shareInput ?? string.Empty;
                    _sharePending = ImpactCueShareCode.Preview(Plugin.Instance.Config, _sharePreviewSnapshot, out _shareMissing);
                    _shareMessage = LocalizationManager.GetUiText("settings.share.preview_result", "Settings to change") + ": " +
                        _sharePending.Count + " · " + LocalizationManager.GetUiText("settings.share.unknown", "Unknown skipped") + ": " + _shareMissing;
                }
                catch (Exception ex) { _sharePending = null; _shareMessage = ex.Message; }
            }
            if (_sharePending != null)
            {
                GUILayout.Space(4f);
                GUILayout.Label(LocalizationManager.GetUiText("settings.share.confirm_help",
                    "Confirm to apply. Your current settings are backed up first."), _descriptionStyle);
                if (DrawActionButton(LocalizationManager.GetUiText("settings.share.apply", "CONFIRM IMPORT"),
                    ActionButtonKind.Danger, 32f, "share:apply"))
                {
                    try
                    {
                        if (!string.Equals(_shareInput, _sharePreviewSnapshot, StringComparison.Ordinal))
                            throw new InvalidOperationException("Share code changed after preview.");
                        int unknown;
                        var changes = ImpactCueShareCode.Preview(Plugin.Instance.Config, _sharePreviewSnapshot, out unknown);
                        int count;
                        var backup = ImpactCueShareCode.Export(Plugin.Instance.Config, out count);
                        var backupDirectory = Path.Combine(Path.GetDirectoryName(Plugin.Instance.Config.ConfigFilePath), "ImpactCue-ShareBackups");
                        Directory.CreateDirectory(backupDirectory);
                        File.WriteAllText(Path.Combine(backupDirectory,
                            "before-import-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".txt"),
                            backup, Encoding.UTF8);
                        CommitActiveNumericEdit();
                        CancelSliderConfigBatch(true);
                        ImpactCueShareCode.Apply(changes);
                        _shareMessage = LocalizationManager.GetUiText("settings.share.applied", "Imported settings") + ": " + changes.Count;
                        _sharePending = null;
                    }
                    catch (Exception ex) { _sharePending = null; _shareMessage = ex.Message; }
                }
            }
            if (!string.IsNullOrEmpty(_shareMessage))
            {
                GUILayout.Space(5f);
                GUILayout.Label(_shareMessage, _descriptionStyle);
            }
        }
    }
}
