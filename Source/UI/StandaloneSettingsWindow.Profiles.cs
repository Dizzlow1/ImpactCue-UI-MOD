using System;
using System.IO;
using UnityEngine;

namespace Dizzlow.ImpactCue;

internal static partial class StandaloneSettingsWindow
{
    private static HudProfiles _profiles;
    private static bool _profilesOpen, _profileByName, _newProfile;
    private static string _profileQuery = "", _profileStatus = "", _profileChoice;
    private static float _profilesSince;
    private static Vector2 _profilesScroll;

    private static void ToggleProfiles()
    {
        CloseInterfacePreferences();
        CommitActiveNumericEdit();
        CancelSliderConfigBatch(true);
        GUI.FocusControl(null);
        _profilesOpen = true;
        _profilesSince = Time.unscaledTime;
        _newProfile = false;
        _profileChoice = null;
        _profileStatus = _profileQuery = "";
        _profilesScroll = Vector2.zero;
        try
        {
            _profiles ??= new HudProfiles(Plugin.Instance.Config);
            _profiles.Refresh("", _profileByName);
        }
        catch (Exception ex) { ProfileError(ex); }
    }

    private static void CloseProfiles()
    {
        _profilesOpen = false;
        GUI.FocusControl(null);
    }

    private static void ProfileError(Exception ex)
    {
        _profileStatus = ex is ArgumentException
            ? MenuLabel("Choose a valid name (1–32 characters).", "有効な名前を1～32文字で入力してください")
            : MenuLabel("Could not open or save this config.", "保存または読み込みに失敗しました");
        Plugin.Log?.LogWarning("ImpactCue CONFIG: " + ex.Message);
    }

    private static bool ProfileButton(Rect r, string text, bool active = false)
    {
        return DrawActionButtonRect(r, text, active ? ActionButtonKind.Primary : ActionButtonKind.Standard, text, true);
    }

    private static void DrawProfiles(Rect window)
    {
        float t = MotionProgress(_profilesSince, .18f);
        float width = Mathf.Min(405, window.width - 30);
        float top = window.height < 310f ? 10f : HeaderHeight;
        float height = Mathf.Min(432, window.height - top - 18f);
        var r = new Rect(window.width - width - 16, top + 8f * (1f - t), width, height);
        var e = Event.current;
        if (e.type == EventType.MouseDown && !r.Contains(e.mousePosition))
        {
            e.Use();
            CloseProfiles();
            return;
        }
        DrawSolidRect(window, new Color(0, 0, 0, .42f * t));
        DrawRoundedPanelApprox(r, SettingsUiTheme.Colors.CardSurface, SettingsUiTheme.Colors.BorderSubtle, 11);
        GUI.BeginGroup(r);
        try
        {
            GUI.Label(new Rect(14, 10, width - 156, 30), "CONFIG", _hudHeadingStyle);
            if (ProfileButton(new Rect(width - 128, 10, 76, 30), _newProfile ? MenuLabel("Back", "戻る") : MenuLabel("+ New", "＋ 新規")))
            {
                _newProfile = !_newProfile;
                _profileQuery = _profileStatus = "";
                _profileChoice = null;
                _profilesScroll = Vector2.zero;
                _profiles?.Filter("", _profileByName);
                GUI.FocusControl(null);
            }
            if (DrawCloseButton(new Rect(width - 44, 10, 30, 30))) { CloseProfiles(); return; }
            if (_profiles == null) { GUI.Label(new Rect(15, 60, width - 30, 38), _profileStatus, _smallStyle); return; }
            var field = new Rect(14, 50, width - 112, 32);
            GUI.SetNextControlName("ImpactCueProfile");
            string input = GUI.TextField(field, _profileQuery, _textFieldStyle);
            if (_profileQuery != input)
            {
                _profileQuery = input;
                _profileChoice = null;
                _profileStatus = "";
                if (!_newProfile) _profiles.Filter(input.Trim(), _profileByName);
                _profilesScroll = Vector2.zero;
            }
            if (input.Length == 0 && GUI.GetNameOfFocusedControl() != "ImpactCueProfile")
                DrawFittedMenuLabel(new Rect(25, 50, field.width - 18, 32), _newProfile ? MenuLabel("Config name", "名前") : MenuLabel("Search configs", "名前で検索"), _smallStyle);
            var action = new Rect(width - 90, 50, 76, 32);
            if (_newProfile)
            {
                if (ProfileButton(action, MenuLabel("Save", "保存"), true))
                {
                    try
                    {
                        _profiles.Save(input.Trim());
                        _newProfile = false;
                        _profileQuery = "";
                        _profiles.Refresh("", _profileByName);
                        _profileStatus = MenuLabel("Saved", "保存しました");
                        GUI.FocusControl(null);
                    }
                    catch (IOException) when (File.Exists(Path.Combine(Path.GetDirectoryName(Plugin.Instance.Config.ConfigFilePath),
                        "ImpactCue-Profiles", "HUD-" + input.Trim() + ".txt")))
                    {
                        _profileStatus = MenuLabel("That name is in use.", "同じ名前があります");
                    }
                    catch (Exception ex) { ProfileError(ex); }
                }
            }
            else if (ProfileButton(action, _profileByName ? "A–Z" : MenuLabel("Recent", "更新順")))
            {
                _profileByName = !_profileByName;
                _profiles.Filter(input.Trim(), _profileByName);
                _profilesScroll = Vector2.zero;
            }

            var y = height - 44f;
            bool canUndo = !_newProfile && _profiles.UndoCode != null;
            bool canApply = !_newProfile && _profileChoice != null;
            var bottom = canUndo || canApply ? y - 8f : height - 12f;
            if (!string.IsNullOrEmpty(_profileStatus))
            {
                var statusHeight = Mathf.Min(46f, bottom - 120f);
                GUI.Label(new Rect(14, bottom - statusHeight, width - 28, statusHeight), _profileStatus, _descriptionStyle);
                bottom -= statusHeight + 4f;
            }
            var list = new Rect(14, 92, width - 28, Mathf.Max(1f, bottom - 92f));
            var names = _profiles.Matches;
            if (names.Count == 0 || _newProfile)
                GUI.Label(new Rect(18, 94, width - 36, Mathf.Min(64, list.height - 2f)), _newProfile
                    ? MenuLabel("Save a copy of your current settings.", "現在の設定を新しい名前で保存します")
                    : input.Length > 0 ? MenuLabel("No matches", "該当なし") : MenuLabel("Select + New to save your settings.", "「＋ 新規」で現在の設定を保存できます"), _descriptionStyle);
            else
            {
                var view = new Rect(0, 0, list.width - 21, Mathf.Max(list.height, names.Count * 38));
                _profilesScroll = GUI.BeginScrollView(list, _profilesScroll, view, false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
                try
                {
                    for (int i = 0; i < names.Count; i++)
                    {
                        var item = new Rect(1, i * 38, view.width - 2, 34);
                        bool pick = names[i] == _profileChoice;
                        DrawRoundedPanelApprox(item, pick ? Color.Lerp(SettingsUiTheme.Colors.ControlSurface, GetInterfaceAccentColor(), .15f) :
                            item.Contains(e.mousePosition) ? SettingsUiTheme.Colors.ControlSurface : SettingsUiTheme.Colors.Surface,
                            pick ? GetInterfaceAccentColor() : SettingsUiTheme.Colors.BorderSubtle, 7);
                        if (GUI.Button(item, GUIContent.none, GUIStyle.none))
                        {
                            _profileChoice = names[i];
                            _profileStatus = "";
                        }
                        DrawFittedMenuLabel(new Rect(12, item.y, item.width - 44, item.height), names[i], ProfileNameStyle);
                        MenuGlyph(names[i] == _profiles.LastApplied ? MenuIcon.Check : MenuIcon.ChevronRight,
                            new Rect(item.xMax - 26, item.center.y - 8, 16, 16), pick ? GetInterfaceAccentColor() : SettingsUiTheme.Colors.TextSecondary);
                    }
                }
                finally { GUI.EndScrollView(); }
            }
            if (canUndo && ProfileButton(new Rect(14, y, 98, 32), MenuLabel("Undo load", "元に戻す")))
                LoadProfile(null);
            if (canApply && ProfileButton(new Rect(width - 106, y, 92, 32), MenuLabel("Apply", "適用"), true))
                LoadProfile(_profileChoice);
        }
        finally { GUI.EndGroup(); }
    }

    private static GUIStyle _profileNameStyle;
    private static GUIStyle _profileSource;
    private static GUIStyle ProfileNameStyle
    {
        get
        {
            if (!ReferenceEquals(_profileSource, _settingNameStyle))
            {
                _profileSource = _settingNameStyle;
                _profileNameStyle = new GUIStyle(_profileSource) { richText = false, wordWrap = false, clipping = TextClipping.Clip };
            }
            return _profileNameStyle;
        }
    }

    private static void LoadProfile(string name)
    {
        try
        {
            _profiles.Load(name);
            MarkLayoutDirty();
            _profileChoice = null;
            _profileStatus = name == null ? MenuLabel("Restored", "元に戻しました") : MenuLabel("Applied", "適用しました");
            _tacticalHudCandidate = -1;
        }
        catch (Exception ex) { ProfileError(ex); }
    }
}
