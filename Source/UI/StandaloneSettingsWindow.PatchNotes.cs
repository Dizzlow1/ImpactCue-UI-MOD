using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static bool _whatsNewOpen;
        private static Vector2 _whatsNewScroll;
        private static Rect _whatsNewButtonRect;
        private static bool _whatsNewButtonRectValid;

        private static void DrawWhatsNewButton(Rect rect, float hostWidth)
        {
            _whatsNewButtonRect = rect;
            _whatsNewButtonRectValid = true;

            var currentEvent = Event.current;
            var hovered = currentEvent != null && rect.Contains(currentEvent.mousePosition);
            var hover = GetAnimatedButtonValue(
                ButtonHoverAnimations,
                "whats-new:header-hover",
                hovered ? 1f : 0f,
                9f);

            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                var baseColor = _whatsNewOpen
                    ? new Color(0.16f, 0.12f, 0.07f, 0.98f)
                    : new Color(0.045f, 0.052f, 0.064f, 0.96f);
                var hoverColor = _whatsNewOpen
                    ? new Color(0.24f, 0.15f, 0.07f, 1f)
                    : new Color(0.085f, 0.095f, 0.115f, 0.99f);

                DrawRoundedPanelApprox(
                    rect,
                    Color.Lerp(baseColor, hoverColor, hover),
                    new Color(0f, 0f, 0f, 0.42f),
                    4f);

                if (_whatsNewOpen)
                    DrawSolidRect(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), GetInterfaceAccentColor(0.92f));

                var label = hostWidth >= 1020f
                    ? LocalizationManager.GetUiText("whats_new.header", "WHAT'S NEW").ToUpperInvariant()
                    : "NEW";
                var previous = _headerActionTextStyle.normal.textColor;
                try
                {
                    _headerActionTextStyle.normal.textColor = _whatsNewOpen
                        ? GetInterfaceAccentColor()
                        : Color.Lerp(new Color(0.76f, 0.79f, 0.84f, 0.94f), Color.white, hover * 0.70f);
                    GUI.Label(rect, label, _headerActionTextStyle);
                }
                finally
                {
                    _headerActionTextStyle.normal.textColor = previous;
                }
            }

            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                if (_whatsNewOpen)
                {
                    CloseWhatsNew();
                }
                else
                {
                    CloseInterfacePreferences();
                    CloseSettingContextMenu();
                    CloseSelectionPopup();
                    CloseColorPicker();
                    GUI.FocusControl(null);
                    _whatsNewOpen = true;
                    _whatsNewScroll = Vector2.zero;
                }

                _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
                _settingsVisualPreviewUntil = 0f;
                _killEffectPreviewOverlayUntil = 0f;
                ClearResetConfirmation();
            }
        }

        private static void CloseWhatsNew()
        {
            _whatsNewOpen = false;
            _whatsNewButtonRectValid = false;
        }

        private static void DrawWhatsNewPopover(Rect hostRect)
        {
            var availableWidth = Mathf.Max(260f, hostRect.width - 32f);
            var preferredWidth = hostRect.width >= 980f ? 620f : 500f;
            var width = Mathf.Min(preferredWidth, availableWidth);
            width = Mathf.Min(width, Mathf.Max(1f, hostRect.width - 32f));
            var y = HeaderHeight - 8f;
            var minUsableHeight = Mathf.Min(280f, Mathf.Max(180f, hostRect.height - HeaderHeight - 24f));
            var height = Mathf.Min(620f, Mathf.Max(minUsableHeight, hostRect.height - HeaderHeight - 30f));
            height = Mathf.Min(height, Mathf.Max(1f, hostRect.height - y - 16f));
            var x = Mathf.Max(16f, hostRect.width - width - 26f);
            var panelRect = new Rect(x, y, width, height);

            HandleWhatsNewOutsideClick(panelRect);
            if (!_whatsNewOpen)
                return;
            DrawRoundedPanelApprox(
                panelRect,
                GetInterfaceTintColor(0.16f, 0.995f),
                new Color(1f, 1f, 1f, 0.055f),
                9f);
            DrawSolidRect(
                new Rect(panelRect.x + 10f, panelRect.y + 1f, panelRect.width - 20f, 2f),
                GetInterfaceAccentColor(0.78f));

            GUI.Label(
                new Rect(panelRect.x + 18f, panelRect.y + 14f, panelRect.width - 70f, 26f),
                LocalizationManager.GetUiText("whats_new.header", "What's New"),
                _settingNameStyle);
            GUI.Label(
                new Rect(panelRect.x + 18f, panelRect.y + 40f, panelRect.width - 70f, 22f),
                "ImpactCue 2.0.3" +
                "  •  " +
                WhatsNewText("subtitle", "Magazine HUD, Share Codes & Fixes"),
                _descriptionStyle);

            var closeRect = new Rect(panelRect.xMax - 42f, panelRect.y + 13f, 26f, 26f);
            if (DrawCloseButton(closeRect))
            {
                CloseWhatsNew();
                return;
            }

            DrawSolidRect(
                new Rect(panelRect.x + 16f, panelRect.y + 70f, panelRect.width - 32f, 1f),
                new Color(1f, 1f, 1f, 0.07f));

            var contentRect = new Rect(
                panelRect.x + 14f,
                panelRect.y + 80f,
                panelRect.width - 28f,
                Mathf.Max(1f, panelRect.height - 94f));
            GUILayout.BeginArea(contentRect);
            try
            {
                _whatsNewScroll = GUILayout.BeginScrollView(
                    _whatsNewScroll,
                    false,
                    true,
                    GUIStyle.none,
                    GUI.skin.verticalScrollbar,
                    _scrollViewStyle,
                    GUILayout.Width(contentRect.width),
                    GUILayout.Height(contentRect.height));
                try
                {
                    GUILayout.BeginVertical(GUILayout.Width(Mathf.Max(160f, contentRect.width - 20f)));
                    try
                    {
                        DrawPatchNotesContent();
                    }
                    finally
                    {
                        GUILayout.EndVertical();
                    }
                }
                finally
                {
                    GUILayout.EndScrollView();
                }
            }
            finally
            {
                GUILayout.EndArea();
            }
        }

        private static void HandleWhatsNewOutsideClick(Rect panelRect)
        {
            var e = Event.current;
            if (!_whatsNewOpen || e == null || e.type != EventType.MouseDown || e.button != 0)
                return;

            if (panelRect.Contains(e.mousePosition) ||
                (_whatsNewButtonRectValid && _whatsNewButtonRect.Contains(e.mousePosition)))
                return;

            CloseWhatsNew();
            e.Use();
        }

        internal static void DrawPatchNotes(ConfigEntryBase entry)
        {
            DrawPatchNotesContent();
        }

        private static string WhatsNewText(string key, string fallback)
        {
            return LocalizationManager.GetUiText("whats_new.203." + key, fallback);
        }

        private static void DrawPatchNotesContent()
        {
            GUILayout.Label(
                WhatsNewText("heading", "IMPACTCUE 2.0.3 — WHAT'S NEW"),
                _sectionCaptionStyle,
                GUILayout.ExpandWidth(true));
            var headingLine = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.Height(1f));
            DrawSolidRect(headingLine, new Color(1f, 1f, 1f, 0.065f));
            GUILayout.Space(8f);

            DrawPatchNotesGroupHeading(WhatsNewText("added.title", "Added"));
            DrawAddedPatchNotesPanel();

            DrawPatchNotesGroupHeading(WhatsNewText("improved.title", "Improved"));
            DrawPatchNoteBodyPanel(WhatsNewText("improved.body", "• Independent magazine HUD layout editing\n• More accurate reserve-ammo counting\n• F10, Web Config and HUD performance"));

            DrawPatchNotesGroupHeading(WhatsNewText("fixed.title", "Fixed"));
            DrawPatchNoteBodyPanel(WhatsNewText("fixed.body", "• MAGS count and scaled text clipping\n• Breath Bar oxygen updates and preview\n• Stale low-ammo warning state"));

            GUILayout.Space(3f);
            GUILayout.Label(
                WhatsNewText("release_notes", "ImpactCue 2.0.3 Release Notes"),
                _descriptionStyle,
                GUILayout.ExpandWidth(true));
        }

        private static void DrawPatchNotesGroupHeading(string title)
        {
            GUILayout.Space(2f);
            GUILayout.Label(title ?? string.Empty, _sectionCaptionStyle, GUILayout.ExpandWidth(true));
            var line = GUILayoutUtility.GetRect(1f, 1f, GUILayout.ExpandWidth(true), GUILayout.Height(1f));
            DrawSolidRect(line, new Color(1f, 1f, 1f, 0.055f));
            GUILayout.Space(6f);
        }

        private static string WhatsNewBullet(string section, int index, string fallback)
        {
            var text = WhatsNewText(section + ".body", string.Empty);
            if (!string.IsNullOrEmpty(text))
            {
                var lines = text.Split('\n');
                var bulletIndex = 0;
                for (var i = 0; i < lines.Length; i++)
                {
                    var line = (lines[i] ?? string.Empty).Trim();
                    if (!line.StartsWith("•"))
                        continue;

                    if (bulletIndex == index)
                        return line.Length > 1 ? line.Substring(1).Trim() : fallback;
                    bulletIndex++;
                }
            }
            return fallback ?? string.Empty;
        }

        private static void DrawAddedPatchNotesPanel()
        {
            GUILayout.BeginVertical(_cardStyle, GUILayout.ExpandWidth(true));
            try
            {
                DrawPatchNoteSettingListItem(
                    WhatsNewBullet("added", 0, "Custom PNG icons for each faction"),
                    SettingsMajorCategoryId.KillFeed,
                    "custom_faction_icons",
                    true);

                DrawPatchNoteSettingListItem(
                    WhatsNewBullet("added", 1, "Ammo Counter Mode: Magazine Capacity / Carried Ammo"),
                    SettingsMajorCategoryId.TacticalHud,
                    "hud_elements",
                    true);

                DrawPatchNoteSettingListItem(
                    WhatsNewBullet("added", 2, "Share HUD settings using portable codes"),
                    SettingsMajorCategoryId.General,
                    "general",
                    false);

                DrawPatchNoteSettingListItem(
                    WhatsNewBullet("added", 3, "Equipped-magazine and loose-ammo HUD elements"),
                    SettingsMajorCategoryId.TacticalHud,
                    "magazine_hud",
                    true);
            }
            finally
            {
                GUILayout.EndVertical();
            }
            GUILayout.Space(8f);
        }

        private static void DrawPatchNoteSettingListItem(
            string title,
            SettingsMajorCategoryId majorCategory,
            string subcategoryId,
            bool showOpenSetting)
        {
            GUILayout.BeginHorizontal();
            try
            {
                GUILayout.Label(
                    "• " + (title ?? string.Empty),
                    _descriptionStyle,
                    GUILayout.ExpandWidth(true));

                if (showOpenSetting)
                {
                    GUILayout.Space(12f);
                    if (DrawCompactActionButton(
                        LocalizationManager.GetUiText("whats_new.open_setting", "OPEN SETTING"),
                        ActionButtonKind.Primary,
                        136f,
                        30f,
                        "whats-new-direct:" + subcategoryId))
                    {
                        CloseWhatsNew();
                        OpenAndSelectSubcategory(majorCategory, subcategoryId);
                    }
                }
            }
            finally
            {
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4f);
        }

        private static void DrawPatchNoteBodyPanel(string body)
        {
            GUILayout.BeginVertical(_cardStyle, GUILayout.ExpandWidth(true));
            try
            {
                GUILayout.Label(body ?? string.Empty, _descriptionStyle, GUILayout.ExpandWidth(true));
            }
            finally
            {
                GUILayout.EndVertical();
            }
            GUILayout.Space(8f);
        }

        private static void DrawPatchNoteSection(string title, string body, string settingSearch)
        {
            GUILayout.BeginVertical(_cardStyle, GUILayout.ExpandWidth(true));
            try
            {
                GUILayout.Label(title ?? string.Empty, _settingNameStyle, GUILayout.ExpandWidth(true));
                GUILayout.Space(3f);
                GUILayout.Label(body ?? string.Empty, _descriptionStyle, GUILayout.ExpandWidth(true));
                if (!string.IsNullOrWhiteSpace(settingSearch))
                {
                    GUILayout.Space(7f);
                    if (DrawActionButton(LocalizationManager.GetUiText("whats_new.open_setting", "OPEN SETTING"), ActionButtonKind.Primary, 30f, "whats-new:" + settingSearch))
                    {
                        CloseWhatsNew();
                        OpenAndFocus(settingSearch);
                    }
                }
            }
            finally
            {
                GUILayout.EndVertical();
            }
            GUILayout.Space(8f);
        }
    }
}
