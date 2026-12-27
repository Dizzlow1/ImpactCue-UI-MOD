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

        private static bool ShareAction(string text, ActionButtonKind kind, string key, bool enabled = true)
        {
            var r = GUILayoutUtility.GetRect(100f, 32f, GUILayout.ExpandWidth(true), GUILayout.Height(32f));
            var previous = GUI.enabled;
            try
            {
                GUI.enabled = previous && enabled;
                return DrawActionButtonRect(r, text, kind, key, true);
            }
            finally { GUI.enabled = previous; }
        }

        private static void DrawShareCodePreferences()
        {
            GUILayout.Label(MenuLabel("Share HUD settings", "HUD設定の共有"), _settingNameStyle);
            GUILayout.Space(3f);
            GUILayout.Label(MenuLabel("Images, sounds, hotkeys and menu preferences stay on this PC.",
                "画像、音声ファイル、キー設定、メニューの表示設定は含まれません。"), _descriptionStyle);
            GUILayout.Space(8f);
            if (ShareAction(LocalizationManager.GetUiText("settings.share.copy", "Copy settings code"),
                ActionButtonKind.Primary, "share:copy"))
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
            GUILayout.Space(16f);
            GUILayout.Label(LocalizationManager.GetUiText("settings.share.input",
                "Paste a settings code"), _settingNameStyle);
            GUILayout.Space(5f);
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
                _shareInputStyle, GUILayout.Height(68f), GUILayout.ExpandWidth(true));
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
            if (ShareAction(LocalizationManager.GetUiText("settings.share.preview", "Check code"),
                ActionButtonKind.Standard, "share:preview", !string.IsNullOrWhiteSpace(_shareInput)))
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
            if (!string.IsNullOrEmpty(_shareMessage))
            {
                GUILayout.Space(6f);
                GUILayout.Label(_shareMessage, _descriptionStyle);
            }
            if (_sharePending != null && _sharePending.Count > 0)
            {
                GUILayout.Space(4f);
                GUILayout.Label(LocalizationManager.GetUiText("settings.share.confirm_help",
                    "Confirm to apply. Your current settings are backed up first."), _descriptionStyle);
                GUILayout.Space(6f);
                if (ShareAction(LocalizationManager.GetUiText("settings.share.apply", "Confirm import"),
                    ActionButtonKind.Danger, "share:apply"))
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
                        MarkLayoutDirty();
                        _shareMessage = LocalizationManager.GetUiText("settings.share.applied", "Imported settings") + ": " + changes.Count;
                        _sharePending = null;
                    }
                    catch (Exception ex) { _sharePending = null; _shareMessage = ex.Message; }
                }
            }
        }
    }
}
