using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal enum SettingsVisualPreviewKind
    {
        None,
        HitMarker,
        ArmorHitIcon,
        FloatingDamage,
        KillFeed,
    }

    internal static partial class ImpactGui
    {
        private static readonly KillFeedEntry[] KillFeedSettingsPreviewEntries =
        {
            new KillFeedEntry
            {
                Killer = "DIZZLOW", Victim = "SCAV", VictimLevel = 7, WeaponShortName = "AKM", WeaponTemplateId = "59d6088586f774275f37482f", DistanceMeters = 42f,
                Headshot = true, LocalKill = true, KillerFaction = ImpactFaction.USEC,
                VictimFaction = ImpactFaction.Scav, KillerBoss = ImpactBoss.None, VictimBoss = ImpactBoss.None,
                KillerAssetHint = "usec", VictimAssetHint = "scav"
            },
            new KillFeedEntry
            {
                Killer = "BEAR-7", Victim = "RAIDER", VictimLevel = 24, WeaponShortName = "AKS-74U", WeaponTemplateId = "57dc2fa62459775949412633", DistanceMeters = 31f,
                Headshot = false, LocalKill = false, KillerFaction = ImpactFaction.BEAR,
                VictimFaction = ImpactFaction.Raider, KillerBoss = ImpactBoss.None, VictimBoss = ImpactBoss.None,
                KillerAssetHint = "bear", VictimAssetHint = "scav"
            },
            new KillFeedEntry
            {
                Killer = "KNIGHT", Victim = "PMC", VictimLevel = 46, WeaponShortName = "APB", WeaponTemplateId = "5abccb7dd8ce87001773e277", DistanceMeters = 68f,
                Headshot = false, LocalKill = false, KillerFaction = ImpactFaction.Guard,
                VictimFaction = ImpactFaction.USEC, KillerBoss = ImpactBoss.Knight, VictimBoss = ImpactBoss.None,
                KillerAssetHint = "boss", VictimAssetHint = "usec"
            }
        };

        internal static void DrawSettingsVisualPreviewOverlay(SettingsVisualPreviewKind kind, float previewElapsed)
        {
            if (kind == SettingsVisualPreviewKind.None)
                return;
            if (Event.current != null && Event.current.type != EventType.Repaint)
                return;

            EnsureStyles();

            var previousDepth = GUI.depth;
            var previousColor = GUI.color;
            var previousBackgroundColor = GUI.backgroundColor;
            var previousContentColor = GUI.contentColor;
            var previousMatrix = GUI.matrix;
            var previousEnabled = GUI.enabled;
            var previousOpacity = _frameGlobalOpacity;
            try
            {
                _frameGlobalOpacity = Plugin.GlobalHudOpacity != null
                    ? Mathf.Clamp01(Plugin.GlobalHudOpacity.Value)
                    : 1f;

                switch (kind)
                {
                    case SettingsVisualPreviewKind.HitMarker:
                        DrawHitMarker(false, true);
                        break;
                    case SettingsVisualPreviewKind.ArmorHitIcon:
                        ArmorHitIconRenderer.DrawSettingsPreview(previewElapsed);
                        break;
                    case SettingsVisualPreviewKind.FloatingDamage:
                        DrawFloatingDamage(false, true, true);
                        break;
                    case SettingsVisualPreviewKind.KillFeed:
                        DrawKillFeed(false, true, true, previewElapsed);
                        break;
                }
            }
            finally
            {
                _frameGlobalOpacity = previousOpacity;
                GUI.depth = previousDepth;
                GUI.color = previousColor;
                GUI.backgroundColor = previousBackgroundColor;
                GUI.contentColor = previousContentColor;
                GUI.matrix = previousMatrix;
                GUI.enabled = previousEnabled;
            }
        }

        internal static void DrawKillEffectSettingsPreviewCard(Rect contentRect, float previewElapsed)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint)
                return;

            var previousOpacity = _frameGlobalOpacity;
            _frameGlobalOpacity = Plugin.GlobalHudOpacity != null ? Mathf.Clamp01(Plugin.GlobalHudOpacity.Value) : 1f;
            GUI.BeginGroup(contentRect);
            try
            {
                var local = new Rect(0f, 0f, contentRect.width, contentRect.height);
                var duration = Plugin.KillEffectDuration != null ? Mathf.Max(0.40f, Plugin.KillEffectDuration.Value) : 0.40f;
                var age = Mathf.Repeat(Mathf.Max(0f, previewElapsed), duration);
                var t = Mathf.Clamp01(age / duration);
                var fadeIn = Mathf.Clamp01(age / 0.045f);
                var fadeOut = Mathf.Clamp01((duration - age) / Mathf.Max(0.08f, duration * 0.42f));
                var envelope = Mathf.Min(fadeIn, fadeOut);
                var opacity = (Plugin.KillEffectOpacity != null ? Mathf.Clamp01(Plugin.KillEffectOpacity.Value) : 0.9f) * envelope;
                var preset = Plugin.KillEffectPresetEntry != null ? Plugin.KillEffectPresetEntry.Value : KillEffectPreset.CleanPulse;
                var baseColor = ResolveKillEffectColor(preset, false, false);
                var color = WithAlpha(baseColor, opacity);
                var sizeScale = Plugin.KillEffectSize != null ? Mathf.Max(0.25f, Plugin.KillEffectSize.Value) : 1f;
                var scale = Mathf.Clamp(local.height / 180f, 0.75f, 1.35f) * sizeScale;
                var pop = 1f + Mathf.Sin(Mathf.Clamp01(t * 1.35f) * Mathf.PI) * 0.12f;
                var radius = 34f * scale * pop;
                var line = Mathf.Max(1.25f, 2.1f * scale);
                var center = local.center;
                var glowEnabled = Plugin.KillEffectGlow != null && Plugin.KillEffectGlow.Value;
                var glowStrength = Plugin.KillEffectGlowStrength != null ? Mathf.Clamp01(Plugin.KillEffectGlowStrength.Value) : 0.20f;
                if (glowEnabled && glowStrength > 0.001f)
                {
                    DrawKillEffectShape(preset, center, radius * 1.05f, line * 3.0f, WithAlpha(baseColor, opacity * glowStrength), t);
                    DrawKillEffectShape(preset, center, radius * 1.02f, line * 1.8f, WithAlpha(baseColor, opacity * glowStrength * 0.72f), t);
                }
                DrawKillEffectShape(preset, center, radius, line, color, t);
            }
            finally
            {
                GUI.EndGroup();
                _frameGlobalOpacity = previousOpacity;
            }
        }

        private static void DrawKillFeedPreviewContrastGrid(Rect rect)
        {
            var dark = new Color(0.16f, 0.17f, 0.19f, 1f);
            var light = new Color(0.24f, 0.25f, 0.28f, 1f);
            DrawSolid(rect, dark);

            const float cell = 28f;
            var columns = Mathf.CeilToInt(rect.width / cell);
            var rows = Mathf.CeilToInt(rect.height / cell);
            for (var y = 0; y < rows; y++)
            {
                for (var x = 0; x < columns; x++)
                {
                    if (((x + y) & 1) == 0)
                        continue;

                    var cellRect = new Rect(
                        rect.x + x * cell,
                        rect.y + y * cell,
                        Mathf.Min(cell, rect.xMax - (rect.x + x * cell)),
                        Mathf.Min(cell, rect.yMax - (rect.y + y * cell)));
                    if (cellRect.width > 0f && cellRect.height > 0f)
                        DrawSolid(cellRect, light);
                }
            }
        }

        internal static void DrawKillFeedSettingsPreviewCard(Rect contentRect, float previewElapsed)
        {
            if (Event.current != null && Event.current.type != EventType.Repaint)
                return;

            var previousOpacity = _frameGlobalOpacity;
            _frameGlobalOpacity = Plugin.GlobalHudOpacity != null ? Mathf.Clamp01(Plugin.GlobalHudOpacity.Value) : 1f;
            GUI.BeginGroup(contentRect);
            try
            {
                DrawKillFeedPreviewContrastGrid(new Rect(0f, 0f, contentRect.width, contentRect.height));

                var scale = Mathf.Clamp(contentRect.height / 180f, 0.78f, 1.05f);
                var width = Mathf.Min(contentRect.width - 36f, 500f);
                var rowHeight = 22f * scale;
                var gap = Mathf.Max(3f, (Plugin.FeedEntrySpacing != null ? Plugin.FeedEntrySpacing.Value : 6f) * scale);
                var rowStride = rowHeight + gap;

                var cycle = 3.10f;
                var newestAge = Mathf.Repeat(Mathf.Max(0f, previewElapsed), cycle);
                var previewNow = Plugin.HudTime;
                var entries = KillFeedSettingsPreviewEntries;
                entries[0].Started = previewNow - newestAge;
                entries[1].Started = previewNow - 1.1f;
                entries[2].Started = previewNow - 2.0f;

                var totalHeight = entries.Length * rowHeight + (entries.Length - 1) * gap;
                var baseX = (contentRect.width - width) * 0.5f;
                var baseY = (contentRect.height - totalHeight) * 0.5f;

                var stackMode = Plugin.FeedRowStackAnimation != null
                    ? Plugin.FeedRowStackAnimation.Value
                    : KillFeedRowStackAnimation.StackPush;
                string stackModeLabel;
                switch (stackMode)
                {
                    case KillFeedRowStackAnimation.Off:
                        stackModeLabel = "ROW STACK · OFF";
                        break;
                    case KillFeedRowStackAnimation.SmoothPush:
                        stackModeLabel = "ROW STACK · SMOOTH PUSH";
                        break;
                    case KillFeedRowStackAnimation.SnapPush:
                        stackModeLabel = "ROW STACK · SNAP PUSH";
                        break;
                    default:
                        stackModeLabel = "ROW STACK · STACK PUSH";
                        break;
                }

                var previousAlignment = _editorHintStyle.alignment;
                var previousFontSize = _editorHintStyle.fontSize;
                var previousTextColor = _editorHintStyle.normal.textColor;
                try
                {
                    _editorHintStyle.alignment = TextAnchor.MiddleCenter;
                    _editorHintStyle.fontSize = Mathf.RoundToInt(9.5f * scale);
                    _editorHintStyle.normal.textColor = WithAlpha(Color.white, 0.58f);
                    DrawLabelWithOutlineOnly(new Rect(baseX, Mathf.Max(2f, baseY - 20f * scale), width, 16f * scale), stackModeLabel, _editorHintStyle);
                }
                finally
                {
                    _editorHintStyle.alignment = previousAlignment;
                    _editorHintStyle.fontSize = previousFontSize;
                    _editorHintStyle.normal.textColor = previousTextColor;
                }

                for (var i = 0; i < entries.Length; i++)
                {
                    var entry = entries[i];
                    var age = i == 0 ? newestAge : 0.85f + i * 0.18f;
                    GetFeedAnimation(age, 2.6f, scale, out var alpha, out var offsetX, out var offsetY,
                        out var rowScale, out var victimReveal);

                    if (i > 0)
                    {
                        alpha = 0.82f - (i - 1) * 0.10f;
                        offsetX = 0f;
                        offsetY = 0f;
                        rowScale = 1f;
                        victimReveal = 1f;
                    }

                    var highlight = GetVictimHighlight(age);
                    highlight.AlphaMultiplier *= victimReveal;
                    if (i > 0)
                    {
                        highlight.FlashAmount = 0f;
                        highlight.BracketAlpha = 0f;
                    }

                    var stackOffsetY = GetCombatLogStackPushOffsetForAge(i, rowStride, false, newestAge, 2.00f);
                    var rect = new Rect(
                        baseX + offsetX,
                        baseY + i * rowStride + offsetY + stackOffsetY,
                        width,
                        rowHeight);
                    DrawFeedRowAnimated(rect, entry, alpha, scale, highlight, rowScale, age, false, false);
                }
            }
            finally
            {
                GUI.EndGroup();
                _frameGlobalOpacity = previousOpacity;
            }
        }
    }
}
