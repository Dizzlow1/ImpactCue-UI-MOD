using System;
using System.Collections.Generic;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        internal static bool DrawActionButton(
            string label,
            ActionButtonKind kind = ActionButtonKind.Standard,
            float height = 32f,
            string animationKey = null)
        {
            EnsureStyles();
            height = Mathf.Min(height, 34f);
            var rect = GUILayoutUtility.GetRect(
                120f,
                height,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(height));
            if (rect.width > 380f)
                rect.width = Mathf.Min(rect.width, Mathf.Max(224f, GetActionButtonMinimumWidth(label, kind) + 22f));
            return DrawActionButtonRect(rect, label, kind, animationKey ?? (kind + ":" + label), false);
        }

        private static bool DrawCompactActionButton(
            string label,
            ActionButtonKind kind,
            float width,
            float height,
            string animationKey)
        {
            EnsureStyles();
            width = Mathf.Max(width, GetActionButtonMinimumWidth(label, kind));
            var rect = GUILayoutUtility.GetRect(
                width,
                height,
                GUILayout.Width(width),
                GUILayout.Height(height));
            return DrawActionButtonRect(rect, label, kind, animationKey, true);
        }

        private static float GetActionButtonMinimumWidth(string label, ActionButtonKind kind)
        {
            var displayLabel = GetActionButtonDisplayLabel(label, kind);
            var labelWidth = _gameButtonTextStyle != null
                ? MeasureGuiTextWidth(_gameButtonTextStyle, displayLabel)
                : (displayLabel != null ? displayLabel.Length * 8f : 0f);
            return Mathf.Ceil(labelWidth + 26f);
        }

        private static string GetActionButtonDisplayLabel(string label, ActionButtonKind kind)
        {
            var text = label ?? string.Empty;
            if (kind == ActionButtonKind.Preview)
                return "▶  " + text;
            if (kind == ActionButtonKind.Stop)
                return "■  " + text;
            return text;
        }

        private static bool DrawActionButtonRect(
            Rect rect,
            string label,
            ActionButtonKind kind,
            string animationKey,
            bool centerLabel)
        {
            var currentEvent = Event.current;
            var hovered = GUI.enabled && currentEvent != null && rect.Contains(currentEvent.mousePosition);
            var hover = GetAnimatedButtonValue(ButtonHoverAnimations, animationKey, hovered ? 1f : 0f, SettingsUiTheme.Motion.Press);

            if (GUI.enabled && currentEvent != null &&
                currentEvent.type == EventType.MouseDown &&
                currentEvent.button == 0 && hovered)
                ButtonPressAnimations[animationKey] = 1f;

            var press = GetAnimatedButtonValue(ButtonPressAnimations, animationKey, 0f, SettingsUiTheme.Motion.Press);

            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                var baseColor = SettingsUiTheme.Colors.ControlSurface;
                var hoverColor = SettingsUiTheme.Colors.ControlSurfaceHover;
                var accent = GetInterfaceAccentColor();
                var textColor = SettingsUiTheme.Colors.TextPrimary;

                switch (kind)
                {
                    case ActionButtonKind.Primary:
                        baseColor = Color.Lerp(SettingsUiTheme.Colors.ControlSurface, accent, .24f);
                        hoverColor = Color.Lerp(SettingsUiTheme.Colors.ControlSurfaceHover, accent, .36f);
                        textColor = Color.white;
                        break;
                    case ActionButtonKind.Preview:
                        baseColor = Color.Lerp(SettingsUiTheme.Colors.PreviewSurface, accent, 0.10f);
                        hoverColor = Color.Lerp(SettingsUiTheme.Colors.PreviewSurfaceHover, accent, 0.22f);
                        break;
                    case ActionButtonKind.Stop:
                        baseColor = SettingsUiTheme.Colors.StopSurface;
                        hoverColor = SettingsUiTheme.Colors.StopSurfaceHover;
                        accent = SettingsUiTheme.Colors.StopAccent;
                        break;
                    case ActionButtonKind.Danger:
                        baseColor = SettingsUiTheme.Colors.DangerSurface;
                        hoverColor = SettingsUiTheme.Colors.DangerSurfaceHover;
                        accent = SettingsUiTheme.Colors.DangerAccent;
                        textColor = Color.Lerp(accent, Color.white, .54f);
                        break;
                    case ActionButtonKind.HudEditActive:
                        baseColor = Color.Lerp(SettingsUiTheme.Colors.ActiveSurface, accent, 0.20f);
                        hoverColor = Color.Lerp(SettingsUiTheme.Colors.ActiveSurfaceHover, accent, 0.34f);
                        textColor = Color.white;
                        break;
                }

                var background = Color.Lerp(baseColor, hoverColor, hover);
                background = Color.Lerp(background, SettingsUiTheme.Colors.SurfacePressed, press * 0.22f);
                var borderColor = Color.Lerp(
                    kind == ActionButtonKind.Primary ? GetInterfaceAccentColor(.42f) : SettingsUiTheme.Colors.BorderSubtle,
                    new Color(accent.r, accent.g, accent.b, 0.32f),
                    hover);
                DrawRoundedPanelApprox(rect, background, borderColor, SettingsUiTheme.Metrics.RadiusControl);
                var labelText = GetActionButtonDisplayLabel(label, kind);
                var space = !centerLabel && kind == ActionButtonKind.Primary ? 32f : 10f;
                var labelRect = new Rect(rect.x + 10f, rect.y + press, Mathf.Max(1f, rect.width - 10f - space), rect.height - press);
                if (space > 10f)
                    MenuGlyph(MenuIcon.ChevronRight, new Rect(rect.xMax - 26f, rect.center.y - 8f, 16f, 16f), SettingsUiTheme.Colors.TextSecondary);

                var oldColor = _gameButtonTextStyle.normal.textColor;
                var oldAlignment = _gameButtonTextStyle.alignment;
                try
                {
                    _gameButtonTextStyle.normal.textColor = textColor;
                    if (centerLabel)
                        _gameButtonTextStyle.alignment = TextAnchor.MiddleCenter;
                    DrawFittedMenuLabel(labelRect, labelText, _gameButtonTextStyle);
                }
                finally
                {
                    _gameButtonTextStyle.normal.textColor = oldColor;
                    _gameButtonTextStyle.alignment = oldAlignment;
                }
            }

            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private static bool HasInlinePreview(ConfigEntryBase entry)
        {
            return ResolveInlinePreviewAction(entry) != InlinePreviewAction.None;
        }

        private static InlinePreviewAction ResolveInlinePreviewAction(ConfigEntryBase entry)
        {
            if (entry == null)
                return InlinePreviewAction.None;

            var section = entry.Definition.Section ?? string.Empty;
            var key = entry.Definition.Key ?? string.Empty;

            if (string.Equals(section, "02. Hit Marker", StringComparison.Ordinal) &&
                string.Equals(key, "Style", StringComparison.Ordinal))
                return InlinePreviewAction.HitMarker;

            if (string.Equals(section, "02. Hit Marker", StringComparison.Ordinal) &&
                (string.Equals(key, "Armor Hit Icon Enabled", StringComparison.Ordinal) ||
                 string.Equals(key, "Penetrated Armor Icon Enabled", StringComparison.Ordinal) ||
                 string.Equals(key, "Blocked Armor Icon Enabled", StringComparison.Ordinal)))
                return InlinePreviewAction.ArmorHitIcon;

            if (string.Equals(section, "03. Floating Damage", StringComparison.Ordinal) &&
                string.Equals(key, "Damage Spread Pattern", StringComparison.Ordinal))
                return InlinePreviewAction.FloatingDamage;

            if (string.Equals(section, "07. Kill Feed Animation", StringComparison.Ordinal) &&
                (string.Equals(key, "Animation Preset", StringComparison.Ordinal) ||
                 string.Equals(key, "Row Stack Animation", StringComparison.Ordinal) ||
                 string.Equals(key, "Victim Highlight Style", StringComparison.Ordinal)))
                return InlinePreviewAction.KillFeed;

            if (string.Equals(section, "04. Kill Feed", StringComparison.Ordinal) &&
                (string.Equals(key, "Row Background Enabled", StringComparison.Ordinal) ||
                 string.Equals(key, "Row Background Opacity", StringComparison.Ordinal) ||
                 string.Equals(key, "Row Background Color", StringComparison.Ordinal)))
                return InlinePreviewAction.KillFeed;

            if (string.Equals(section, "08.5 Weapon Icons", StringComparison.Ordinal))
                return InlinePreviewAction.KillFeed;

            if (string.Equals(section, "12. Kill Effect", StringComparison.Ordinal) &&
                string.Equals(key, "Effect Preset", StringComparison.Ordinal))
                return InlinePreviewAction.KillEffect;

            if (string.Equals(section, "11. Hit Sound", StringComparison.Ordinal))
            {
                if (string.Equals(key, "Body Hit Preset", StringComparison.Ordinal))
                    return InlinePreviewAction.FleshHitSound;
                if (string.Equals(key, "Armor Break Preset", StringComparison.Ordinal))
                    return InlinePreviewAction.ArmorBreakSound;
                if (string.Equals(key, "Armor Hit Preset", StringComparison.Ordinal))
                    return InlinePreviewAction.ArmorHitSound;
                if (string.Equals(key, "Head Hit Preset", StringComparison.Ordinal))
                    return InlinePreviewAction.HeadHitSound;
            }

            if (string.Equals(section, "11. Kill Sound", StringComparison.Ordinal))
            {
                if (string.Equals(key, "Normal Kill Preset", StringComparison.Ordinal))
                    return InlinePreviewAction.NormalKillSound;
                if (string.Equals(key, "Headshot Kill Preset", StringComparison.Ordinal))
                    return InlinePreviewAction.HeadshotKillSound;
                if (string.Equals(key, "Boss Kill Preset", StringComparison.Ordinal))
                    return InlinePreviewAction.BossKillSound;
            }

            return InlinePreviewAction.None;
        }

        private static void DrawInlinePreviewButton(ConfigEntryBase entry)
        {
            var action = ResolveInlinePreviewAction(entry);
            if (action == InlinePreviewAction.None)
                return;

            var active = IsInlinePreviewActive(action);
            var animationKey = GetEntryAnimationKey(
                InlinePreviewAnimationKeyCache,
                entry,
                "inline-preview:");
            var rect = GUILayoutUtility.GetRect(
                32f,
                30f,
                GUILayout.Width(32f),
                GUILayout.Height(30f));

            if (DrawInlinePlayButton(rect, animationKey, active))
                TriggerInlinePreview(action);
        }

        private static bool DrawInlinePlayButton(Rect rect, string animationKey, bool active)
        {
            var currentEvent = Event.current;
            var hovered = GUI.enabled && currentEvent != null && rect.Contains(currentEvent.mousePosition);
            var hover = GetAnimatedButtonValue(
                ButtonHoverAnimations,
                animationKey,
                hovered ? 1f : 0f,
                SettingsUiTheme.Motion.InlinePreview);

            if (GUI.enabled && currentEvent != null &&
                currentEvent.type == EventType.MouseDown &&
                currentEvent.button == 0 &&
                hovered)
                ButtonPressAnimations[animationKey] = 1f;

            var press = GetAnimatedButtonValue(ButtonPressAnimations, animationKey, 0f, SettingsUiTheme.Motion.InlinePreview);

            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                var accent = GetInterfaceAccentColor();
                var baseColor = active
                    ? Color.Lerp(SettingsUiTheme.Colors.ControlSurface, accent, .2f)
                    : SettingsUiTheme.Colors.InlinePreviewSurface;
                var hoverColor = active
                    ? Color.Lerp(SettingsUiTheme.Colors.ControlSurfaceHover, accent, .3f)
                    : SettingsUiTheme.Colors.InlinePreviewSurfaceHover;

                var background = Color.Lerp(baseColor, hoverColor, hover);
                background = Color.Lerp(
                    background,
                    SettingsUiTheme.Colors.SurfacePressed,
                    press * 0.20f);
                DrawRoundedFillApprox(rect, active ? Color.Lerp(background, accent, .19f) : background, SettingsUiTheme.Metrics.RadiusMedium);

                EnsureControlImageTextures();
                var iconSize = 14f;
                var iconRect = new Rect(
                    rect.center.x - iconSize * 0.5f,
                    rect.center.y - iconSize * 0.5f,
                    iconSize,
                    iconSize);
                DrawTintedImage(iconRect, _actionPlayIconTexture, active ? Color.white : new Color(0.93f, 0.95f, 0.98f, 1f));
            }

            PreviewButtonContent.tooltip = LocalizationManager.GetUiText("settings.action.preview_tooltip", "Preview");
            return GUI.Button(rect, PreviewButtonContent, GUIStyle.none);
        }

        private static bool IsInlinePreviewActive(InlinePreviewAction action)
        {
            if (Time.unscaledTime >= _settingsVisualPreviewUntil)
            {
                if (_settingsVisualPreviewKind != SettingsVisualPreviewKind.None)
                    _settingsVisualPreviewKind = SettingsVisualPreviewKind.None;
            }

            switch (action)
            {
                case InlinePreviewAction.HitMarker:
                    return _settingsVisualPreviewKind == SettingsVisualPreviewKind.HitMarker &&
                           Time.unscaledTime < _settingsVisualPreviewUntil;
                case InlinePreviewAction.ArmorHitIcon:
                    return _settingsVisualPreviewKind == SettingsVisualPreviewKind.ArmorHitIcon &&
                           Time.unscaledTime < _settingsVisualPreviewUntil;
                case InlinePreviewAction.FloatingDamage:
                    return _settingsVisualPreviewKind == SettingsVisualPreviewKind.FloatingDamage &&
                           Time.unscaledTime < _settingsVisualPreviewUntil;
                case InlinePreviewAction.KillFeed:
                    return _settingsVisualPreviewKind == SettingsVisualPreviewKind.KillFeed &&
                           Time.unscaledTime < _settingsVisualPreviewUntil;
                case InlinePreviewAction.KillEffect:
                    return Time.unscaledTime < _killEffectPreviewOverlayUntil;
                default:
                    return false;
            }
        }

        private static void TriggerInlinePreview(InlinePreviewAction action)
        {
            switch (action)
            {
                case InlinePreviewAction.HitMarker:
                    ShowSettingsVisualPreview(SettingsVisualPreviewKind.HitMarker);
                    break;
                case InlinePreviewAction.ArmorHitIcon:
                    ShowSettingsVisualPreview(SettingsVisualPreviewKind.ArmorHitIcon);
                    break;
                case InlinePreviewAction.FloatingDamage:
                    ShowSettingsVisualPreview(SettingsVisualPreviewKind.FloatingDamage);
                    break;
                case InlinePreviewAction.KillFeed:
                    ShowSettingsVisualPreview(SettingsVisualPreviewKind.KillFeed);
                    break;
                case InlinePreviewAction.KillEffect:
                    ShowKillEffectPreviewOverlay();
                    break;
                case InlinePreviewAction.FleshHitSound:
                    HitSoundManager.Preview(HitSoundVariant.Flesh);
                    break;
                case InlinePreviewAction.ArmorBreakSound:
                    HitSoundManager.Preview(HitSoundVariant.Break);
                    break;
                case InlinePreviewAction.ArmorHitSound:
                    HitSoundManager.Preview(HitSoundVariant.Armor);
                    break;
                case InlinePreviewAction.HeadHitSound:
                    HitSoundManager.Preview(HitSoundVariant.Head);
                    break;
                case InlinePreviewAction.NormalKillSound:
                    KillSoundManager.Preview(KillSoundVariant.Normal);
                    break;
                case InlinePreviewAction.HeadshotKillSound:
                    KillSoundManager.Preview(KillSoundVariant.Headshot);
                    break;
                case InlinePreviewAction.BossKillSound:
                    KillSoundManager.Preview(KillSoundVariant.Boss);
                    break;
            }
        }
    }
}
