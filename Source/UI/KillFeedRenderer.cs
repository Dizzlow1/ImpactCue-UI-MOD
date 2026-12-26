using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static readonly Dictionary<string, float> WeaponTextWidthCache = new Dictionary<string, float>(StringComparer.Ordinal);
        private static readonly HashSet<string> MissingWeaponIconDiagnostics = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private static readonly float[] IdentityIconSizeSteps =
        {
            12f, 14f, 16f, 18f, 20f, 22f, 24f, 28f, 32f, 36f, 40f, 44f,
            48f, 56f, 64f, 72f, 80f, 96f, 112f, 128f, 144f, 160f, 176f, 192f, 224f, 256f
        };
        private static int _weaponTextWidthFontSize = -1;
        private static float _nextFeedWidthRefresh;
        private static float _cachedFeedWidth;
        private static float _cachedFeedWidthScale = -1f;
        private static int _cachedFeedWidthCount = -1;
        private static bool _cachedFeedWidthEditing;
        private static readonly KillFeedEntry PreviewKillFeedEntry = new KillFeedEntry
        {
            Killer = "DIZZLOW",
            Victim = "SCAV",
            WeaponShortName = "AKM",
            WeaponTemplateId = "59d6088586f774275f37482f",
            DistanceMeters = 42f,
            Headshot = true,
            LocalKill = true,
            KillerFaction = ImpactFaction.USEC,
            VictimFaction = ImpactFaction.BlackDivision,
            KillerBoss = ImpactBoss.None,
            VictimBoss = ImpactBoss.Wedge,
            KillerAssetHint = "usec",
            VictimAssetHint = "wedge"
        };

        private static void DrawKillFeed(bool editing, bool previewing, bool settingsPreview = false, float settingsPreviewElapsed = -1f)
        {
            var lifetime = Math.Max(0.5f, Plugin.FeedDuration.Value);
            var maxEntries = Math.Max(1, Plugin.MaxFeedEntries.Value);
            var entries = CombatRuntime.GetVisibleFeed(lifetime, maxEntries);
            var hasEntries = !settingsPreview && entries != null && entries.Count > 0;

            if (!hasEntries && !previewing && !editing &&
                Plugin.FeedHeaderMode.Value != KillFeedHeaderMode.Always)
                return;

            var screenScale = GetScreenScale();
            var scale = Mathf.Clamp(Screen.height / 1080f, 0.72f, 1.55f)
                        * HudScaleLimits.Clamp(Plugin.FeedScale.Value, HudScaleLimits.KillFeedOverallMin, HudScaleLimits.KillFeedOverallMax) * Plugin.GlobalHudScale.Value;
            var width = GetFeedWidth(scale, entries, previewing);
            var rowHeight = 22f * scale;
            var gap = Plugin.FeedEntrySpacing.Value * scale;
            var visibleRows = hasEntries ? entries.Count : (previewing ? 1 : 0);
            var rowCountForBounds = Math.Max(1, visibleRows);
            var rowsHeight = rowCountForBounds * rowHeight + Math.Max(0, rowCountForBounds - 1) * gap;

            var persistentHeader = Plugin.FeedHeaderMode.Value == KillFeedHeaderMode.Always;
            var editOnlyHeader = editing && Plugin.FeedHeaderMode.Value == KillFeedHeaderMode.EditModeOnly;
            var headerHeight = 18f * scale;
            var headerSpacing = Plugin.FeedHeaderSpacing.Value * scale;

            var persistentHeaderBlock = persistentHeader ? headerHeight + headerSpacing : 0f;
            var totalHeight = rowsHeight + persistentHeaderBlock;

            var basePosition = GetFeedBasePosition(width, totalHeight, screenScale);
            var baseX = basePosition.x;
            var baseY = basePosition.y;
            var bounds = new Rect(baseX, baseY, width, Math.Max(rowHeight, totalHeight));
            var independentLayout = Plugin.FeedIndependentElementLayout != null && Plugin.FeedIndependentElementLayout.Value;

            if (editing && !independentLayout)
            {
                HandleFeedDrag(bounds, width, totalHeight, screenScale);
                basePosition = GetFeedBasePosition(width, totalHeight, screenScale);
                baseX = basePosition.x;
                baseY = basePosition.y;
                bounds = new Rect(baseX, baseY, width, Math.Max(rowHeight, totalHeight));
            }

            var entriesY = baseY + persistentHeaderBlock;
            if (persistentHeader)
            {
                _editorHintStyle.fontSize = Mathf.RoundToInt(9.5f * scale);
                _editorHintStyle.normal.textColor = WithAlpha(Color.white, editing ? 0.62f : 0.48f);
                DrawLabelWithOutlineOnly(new Rect(baseX, baseY, width, headerHeight), LocalizationManager.GetUiText("kill_feed.header", "KILL FEED"), _editorHintStyle);
            }
            else if (editOnlyHeader)
            {
                _editorHintStyle.fontSize = Mathf.RoundToInt(9.5f * scale);
                _editorHintStyle.normal.textColor = WithAlpha(Color.white, 0.62f);
                var headerY = Math.Max(0f, baseY - headerSpacing - headerHeight);
                DrawLabelWithOutlineOnly(new Rect(baseX, headerY, width, headerHeight), LocalizationManager.GetUiText("kill_feed.header", "KILL FEED"), _editorHintStyle);
            }
            else if (editing)
            {
                DrawElementLabel(new Vector2(bounds.center.x, Math.Max(10f, bounds.y - 10f * scale)), LocalizationManager.GetUiText("kill_feed.header", "KILL FEED"), scale);
            }

            if (previewing && !hasEntries)
            {
                var preview = PreviewKillFeedEntry;
                preview.Started = Plugin.HudTime;

                var previewCycle = 2.2f;
                var previewClock = settingsPreview && settingsPreviewElapsed >= 0f
                    ? settingsPreviewElapsed
                    : Time.unscaledTime;
                var previewAge = Mathf.Repeat(previewClock, previewCycle);
                GetFeedAnimation(previewAge, previewCycle, scale, out var previewAlpha, out var previewOffsetX,
                    out var previewOffsetY, out var previewScale, out var previewVictimReveal);
                var previewHighlight = GetVictimHighlight(previewAge);
                previewHighlight.AlphaMultiplier *= previewVictimReveal;
                if (editing && independentLayout)
                {
                    previewAlpha = 1f;
                    previewOffsetX = 0f;
                    previewOffsetY = 0f;
                    previewScale = 1f;
                    previewHighlight.AlphaMultiplier = 1f;
                    previewHighlight.FlashAmount = 0f;
                    previewHighlight.BracketAlpha = 1f;
                }
                var previewRect = new Rect(baseX + previewOffsetX, entriesY + previewOffsetY, width, rowHeight);
                DrawFeedRowAnimated(previewRect, preview, previewAlpha, scale, previewHighlight, previewScale,
                    previewAge, editing, editing && independentLayout);
            }

            if (!Plugin.EnableKillFeed.Value || !hasEntries)
            {
                if (editing && independentLayout)
                    HandleFeedDrag(bounds, width, totalHeight, screenScale);
                return;
            }

            var stackPushYForOlderRows = hasEntries && entries.Count > 1
                ? GetCombatLogStackPushOffset(entries, 1, rowHeight + gap, editing)
                : 0f;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var age = Plugin.HudTime - entry.Started;
                GetFeedAnimation(age, lifetime, scale, out var alpha, out var offsetX, out var offsetY,
                    out var rowScale, out var victimReveal);
                if (alpha <= 0f)
                    continue;

                var highlight = GetVictimHighlight(age);
                highlight.AlphaMultiplier *= victimReveal;
                var editRow = editing && independentLayout && i == 0;
                if (editRow)
                {
                    alpha = 1f;
                    offsetX = 0f;
                    offsetY = 0f;
                    rowScale = 1f;
                    highlight.AlphaMultiplier = 1f;
                    highlight.FlashAmount = 0f;
                    highlight.BracketAlpha = 1f;
                }
                var stackPushY = i == 0 ? 0f : stackPushYForOlderRows;
                var rect = new Rect(baseX + offsetX, entriesY + i * (rowHeight + gap) + offsetY + stackPushY, width, rowHeight);
                DrawFeedRowAnimated(rect, entry, alpha, scale, highlight, rowScale, age, editing, editRow);
            }

            if (editing && independentLayout)
                HandleFeedDrag(bounds, width, totalHeight, screenScale);
        }

        private static void GetFeedAnimation(float age, float lifetime, float scale,
            out float alpha, out float offsetX, out float offsetY, out float rowScale,
            out float victimRevealMultiplier)
        {
            var speed = Mathf.Clamp(Plugin.FeedAnimationSpeed.Value, 0.50f, 2.00f);
            var fadeDuration = Math.Max(0.05f, Plugin.FeedFadeDuration.Value);
            var fadeOut = Mathf.Clamp01((lifetime - age) / fadeDuration);

            offsetX = 0f;
            offsetY = 0f;
            rowScale = 1f;
            victimRevealMultiplier = 1f;

            var introAlpha = 1f;

            switch (Plugin.FeedAnimationPreset.Value)
            {
                case KillFeedAnimationPreset.None:
                    introAlpha = 1f;
                    break;

                case KillFeedAnimationPreset.Slide:
                {
                    var intro = Mathf.Clamp01(age / (0.18f / speed));
                    offsetX = Mathf.Lerp(-72f * scale, 0f, EaseOutCubic(intro));
                    introAlpha = Mathf.Clamp01(age / (0.08f / speed));
                    break;
                }

                case KillFeedAnimationPreset.SlidePulse:
                {
                    var intro = Mathf.Clamp01(age / (0.44f / speed));
                    offsetX = Mathf.Lerp(-150f * scale, 0f, EaseOutCubic(intro));
                    introAlpha = Mathf.Clamp01(age / (0.15f / speed));
                    break;
                }

                case KillFeedAnimationPreset.Lift:
                {
                    var intro = Mathf.Clamp01(age / (0.34f / speed));
                    offsetY = Mathf.Lerp(28f * scale, 0f, EaseOutCubic(intro));
                    introAlpha = Mathf.Clamp01(age / (0.14f / speed));
                    break;
                }

                case KillFeedAnimationPreset.Snap:
                {
                    var intro = Mathf.Clamp01(age / (0.20f / speed));
                    offsetX = Mathf.Lerp(-26f * scale, 0f, EaseOutBack(intro));
                    rowScale = Mathf.Lerp(1.07f, 1f, EaseOutCubic(intro));
                    introAlpha = Mathf.Clamp01(age / (0.07f / speed));
                    break;
                }

                case KillFeedAnimationPreset.ReverseSlide:
                {
                    var intro = Mathf.Clamp01(age / (0.40f / speed));
                    offsetX = Mathf.Lerp(130f * scale, 0f, EaseOutCubic(intro));
                    introAlpha = Mathf.Clamp01(age / (0.15f / speed));
                    break;
                }

                case KillFeedAnimationPreset.Drop:
                {
                    var intro = Mathf.Clamp01(age / (0.34f / speed));
                    offsetY = Mathf.Lerp(-42f * scale, 0f, EaseOutBack(intro));
                    introAlpha = Mathf.Clamp01(age / (0.11f / speed));
                    break;
                }

                case KillFeedAnimationPreset.Shock:
                {
                    var intro = Mathf.Clamp01(age / (0.24f / speed));
                    offsetX = Mathf.Lerp(-18f * scale, 0f, EaseOutBack(intro));
                    rowScale = Mathf.Lerp(1.16f, 1f, EaseOutCubic(intro));
                    introAlpha = Mathf.Clamp01(age / (0.05f / speed));
                    break;
                }

                case KillFeedAnimationPreset.Stagger:
                {
                    var intro = Mathf.Clamp01(age / (0.34f / speed));
                    offsetX = Mathf.Lerp(-88f * scale, 0f, EaseOutCubic(intro));
                    introAlpha = Mathf.Clamp01(age / (0.10f / speed));
                    var victimReveal = Mathf.Clamp01((age * speed - 0.18f) / 0.16f);
                    victimRevealMultiplier = Smooth01(victimReveal);
                    break;
                }

                case KillFeedAnimationPreset.Typewriter:
                case KillFeedAnimationPreset.PulseKeys:
                case KillFeedAnimationPreset.WordRelay:
                case KillFeedAnimationPreset.CaretTrack:
                case KillFeedAnimationPreset.QuickRewrite:
                case KillFeedAnimationPreset.DigitalScan:
                case KillFeedAnimationPreset.SegmentPop:
                case KillFeedAnimationPreset.MechanicalTick:
                case KillFeedAnimationPreset.KeyboardBurst:
                case KillFeedAnimationPreset.ProjectileType:
                case KillFeedAnimationPreset.ScrambleResolve:
                case KillFeedAnimationPreset.DirectionalSplit:
                case KillFeedAnimationPreset.CharacterCascade:
                case KillFeedAnimationPreset.ImpactStamp:
                {
                    introAlpha = Mathf.Clamp01(age / (0.05f / speed));
                    break;
                }

                case KillFeedAnimationPreset.SlideType:
                {
                    var intro = Mathf.Clamp01(age / (0.16f / speed));
                    offsetX = Mathf.Lerp(-8f * scale, 0f, EaseOutCubic(intro));
                    introAlpha = Mathf.Clamp01(age / (0.05f / speed));
                    break;
                }

                default:
                    introAlpha = Mathf.Clamp01(age / (0.16f / speed));
                    break;
            }

            if (fadeOut < 1f)
            {
                var exitPhase = 1f - fadeOut;
                offsetY -= 3f * scale * Smooth01(exitPhase);
            }

            alpha = Mathf.Min(Smooth01(introAlpha), fadeOut);
        }

        private static float GetCombatLogStackPushOffset(IReadOnlyList<KillFeedEntry> entries, int index, float rowStride, bool editing)
        {
            if (editing || entries == null || entries.Count < 2 || index <= 0 || rowStride <= 0f)
                return 0f;

            var newest = entries[0];
            if (newest == null)
                return 0f;

            var newestAge = Math.Max(0f, Plugin.HudTime - newest.Started);
            return GetCombatLogStackPushOffsetForAge(index, rowStride, editing, newestAge);
        }

        private static float GetCombatLogStackPushOffsetForAge(int index, float rowStride, bool editing, float newestAge, float durationScale = 1f)
        {
            if (editing || index <= 0 || rowStride <= 0f)
                return 0f;

            var stackMode = Plugin.FeedRowStackAnimation != null
                ? Plugin.FeedRowStackAnimation.Value
                : KillFeedRowStackAnimation.StackPush;
            if (stackMode == KillFeedRowStackAnimation.Off)
                return 0f;

            var speed = Plugin.FeedAnimationSpeed != null
                ? Mathf.Clamp(Plugin.FeedAnimationSpeed.Value, 0.50f, 2.00f)
                : 1f;
            newestAge = Math.Max(0f, newestAge);

            durationScale = Mathf.Clamp(durationScale, 0.50f, 3.00f);
            float duration;
            switch (stackMode)
            {
                case KillFeedRowStackAnimation.SmoothPush:
                    duration = (0.55f * durationScale) / speed;
                    break;
                case KillFeedRowStackAnimation.SnapPush:
                    duration = (0.14f * durationScale) / speed;
                    break;
                default:
                    duration = (0.28f * durationScale) / speed;
                    break;
            }

            if (newestAge >= duration)
                return 0f;

            var progress = Mathf.Clamp01(newestAge / Math.Max(0.01f, duration));
            float eased;
            switch (stackMode)
            {
                case KillFeedRowStackAnimation.SmoothPush:
                    eased = Smooth01(progress);
                    break;
                case KillFeedRowStackAnimation.SnapPush:
                {
                    const float overshoot = 1.15f;
                    var t = progress - 1f;
                    eased = 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
                    break;
                }
                default:
                    eased = EaseOutCubic(progress);
                    break;
            }
            return -rowStride * (1f - eased);
        }

        private static void DrawCombatLogBackdrop(Rect rect, float alpha, float scale)
        {
            if (alpha <= 0.001f || (Plugin.FeedBackdropEnabled != null && !Plugin.FeedBackdropEnabled.Value))
                return;

            var opacity = Plugin.FeedBackdropOpacity != null
                ? Mathf.Clamp01(Plugin.FeedBackdropOpacity.Value)
                : 0.12f;
            if (opacity <= 0.001f)
                return;

            var baseColor = Plugin.FeedBackdropColor != null
                ? Plugin.FeedBackdropColor.Value
                : new Color(0.015f, 0.018f, 0.022f, 1f);
            var padX = 4f * scale;
            var padY = 1f * scale;
            var backdrop = new Rect(rect.x - padX, rect.y + padY, rect.width + padX * 2f, Math.Max(1f, rect.height - padY * 2f));
            var finalAlpha = alpha * opacity * Mathf.Clamp01(baseColor.a);
            DrawSolid(backdrop, new Color(baseColor.r, baseColor.g, baseColor.b, finalAlpha));
        }

        private static float GetFeedWidth(float scale, IReadOnlyList<KillFeedEntry> entries, bool editing)
        {
            var count = entries != null ? entries.Count : 0;
            var now = Time.realtimeSinceStartup;
            if (now < _nextFeedWidthRefresh &&
                count == _cachedFeedWidthCount &&
                editing == _cachedFeedWidthEditing &&
                Mathf.Abs(scale - _cachedFeedWidthScale) < 0.001f)
                return _cachedFeedWidth;

            _cachedFeedWidthCount = count;
            _cachedFeedWidthEditing = editing;
            _cachedFeedWidthScale = scale;
            _nextFeedWidthRefresh = now + 0.20f;
            _cachedFeedWidth = CalculateFeedWidth(scale, entries, editing);
            return _cachedFeedWidth;
        }

        private static float CalculateFeedWidth(float scale, IReadOnlyList<KillFeedEntry> entries, bool editing)
        {
            var width = 0f;
            var elementGap = Math.Max(0f, Plugin.FeedElementSpacing.Value);

            var killerIconWidth = GetReservedActorIconsWidth(entries, editing, true);
            if (killerIconWidth > 0f)
                width += (width > 0f ? elementGap : 0f) + killerIconWidth;

            if (Plugin.ShowKillerName.Value) width += (width > 0f ? elementGap : 0f) + 110f;

            var weaponGroupWidth = GetWeaponGroupWidthUnscaled(scale, entries, editing);
            if (weaponGroupWidth > 0f)
                width += (width > 0f ? elementGap : 0f) + weaponGroupWidth;

            var victimIconWidth = GetReservedActorIconsWidth(entries, editing, false);
            if (victimIconWidth > 0f)
                width += (width > 0f ? elementGap : 0f) + victimIconWidth;

            if (Plugin.ShowVictimName.Value) width += (width > 0f ? elementGap : 0f) + GetMaxVictimSlotWidthUnscaled(scale, entries, editing);
            if (Plugin.ShowDistance.Value) width += (width > 0f ? elementGap : 0f) + 42f;
            if (Plugin.ShowFeedHeadshotMarker.Value) width += (width > 0f ? elementGap : 0f) + 14f;
            return Math.Max(44f * scale, width * scale);
        }

        private static float GetReservedActorIconsWidth(IReadOnlyList<KillFeedEntry> entries, bool editing, bool killerSide)
        {
            if (killerSide && (Plugin.ShowKillerName == null || !Plugin.ShowKillerName.Value))
                return 0f;

            var showFaction = Plugin.ShowFactionIcon != null && Plugin.ShowFactionIcon.Value;
            var showBoss = Plugin.ShowBossIcon != null && Plugin.ShowBossIcon.Value;
            var showOwnLogo = killerSide && Plugin.OwnKillLogoEnabled != null && Plugin.OwnKillLogoEnabled.Value;
            if (!showFaction && !showBoss && !showOwnLogo)
                return 0f;

            var factionSize = SnapIdentityIconSize(Plugin.FactionIconSize != null ? HudScaleLimits.Clamp(Plugin.FactionIconSize.Value, HudScaleLimits.FactionIconSizeMin, HudScaleLimits.FactionIconSizeMax, 18f) : 18f);

            if (editing)
            {
                bool bossVisual, ownKillVisual;
                var faction = ResolveFeedActorIcon(ImpactFaction.USEC, ImpactBoss.None, "usec", string.Empty, false,
                    false, out bossVisual, out ownKillVisual);
                var boss = ResolveFeedActorIcon(ImpactFaction.BlackDivision, ImpactBoss.Wedge, string.Empty, string.Empty, false,
                    false, out bossVisual, out ownKillVisual);
                return faction != null || boss != null ? factionSize : 0f;
            }

            if (entries == null)
                return 0f;

            var maxWidth = 0f;
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var faction = killerSide ? entry.KillerFaction : entry.VictimFaction;
                var boss = killerSide ? entry.KillerBoss : entry.VictimBoss;
                var hint = killerSide ? entry.KillerAssetHint : entry.VictimAssetHint;
                var role = killerSide ? entry.KillerRole : entry.VictimRole;
                var isFollower = killerSide ? entry.KillerIsFollower : entry.VictimIsFollower;
                bool bossVisual, ownKillVisual;
                var width = ResolveFeedActorIcon(faction, boss, hint, role, isFollower, killerSide && entry.LocalKill,
                    out bossVisual, out ownKillVisual) != null ? factionSize : 0f;
                maxWidth = Math.Max(maxWidth, width);
            }

            return maxWidth;
        }

        private static float GetVictimTextWidth(string victim, float scale)
        {
            victim = string.IsNullOrWhiteSpace(victim) ? "UNKNOWN" : victim;
            _feedNameStyle.fontSize = Mathf.RoundToInt(11.2f * scale);
            var pixels = MeasureText(_feedNameStyle, victim).x + 4f * scale;
            return Mathf.Clamp(pixels, 112f * scale, 220f * scale);
        }

        private static float GetVictimSlotWidth(string victim, float scale)
        {
            var textWidth = GetVictimTextWidth(victim, scale);
            return Plugin.VictimHighlight.Value == VictimHighlightStyle.BracketBlink
                ? textWidth + 18f * scale
                : textWidth;
        }

        private static float GetMaxVictimSlotWidthUnscaled(float scale, IReadOnlyList<KillFeedEntry> entries, bool editing)
        {
            var maxScaled = GetVictimSlotWidth(editing ? "VICTIM NAME" : "UNKNOWN", scale);
            if (entries != null)
            {
                for (var i = 0; i < entries.Count; i++)
                {
                    var victim = entries[i] != null && !string.IsNullOrWhiteSpace(entries[i].Victim)
                        ? entries[i].Victim
                        : "UNKNOWN";
                    maxScaled = Math.Max(maxScaled, GetVictimSlotWidth(victim, scale));
                }
            }

            return maxScaled / Math.Max(0.01f, scale);
        }

        private static float GetWeaponNameWidth(float scale, IReadOnlyList<KillFeedEntry> entries, bool editing)
        {
            _feedNameStyle.fontSize = Mathf.RoundToInt(11.2f * scale);
            var maxPixels = MeasureText(_feedNameStyle, editing ? "M4A1" : "WEAPON").x;

            if (entries != null)
            {
                for (var i = 0; i < entries.Count; i++)
                {
                    var weapon = string.IsNullOrWhiteSpace(entries[i].WeaponShortName) ? "WEAPON" : entries[i].WeaponShortName;
                    maxPixels = Math.Max(maxPixels, MeasureText(_feedNameStyle, weapon).x);
                }
            }

            return Mathf.Clamp(maxPixels / Math.Max(0.01f, scale) + 4f, 36f, 220f);
        }

        private static void DrawFeedRowAnimated(Rect rect, KillFeedEntry entry, float alpha, float scale,
            VictimHighlightState highlight, float rowScale, float age, bool editing, bool editControls)
        {
            if (editControls)
                rowScale = 1f;
            rowScale = Mathf.Clamp(rowScale, 0.85f, 1.16f);
            if (Math.Abs(rowScale - 1f) < 0.001f)
            {
                DrawFeedRow(rect, entry, alpha, scale, highlight, age, editing, editControls);
                return;
            }

            var previousMatrix = GUI.matrix;
            var pivot = new Vector2(rect.x, rect.center.y);
            try
            {
                GUIUtility.ScaleAroundPivot(new Vector2(rowScale, rowScale), pivot);
                DrawFeedRow(rect, entry, alpha, scale, highlight, age, editing, editControls);
            }
            finally
            {
                GUI.matrix = previousMatrix;
            }
        }

        private static void DrawFeedRow(Rect rect, KillFeedEntry entry, float alpha, float scale,
            VictimHighlightState highlight, float age, bool editing, bool editControls)
        {
            var independentLayout = Plugin.FeedIndependentElementLayout != null && Plugin.FeedIndependentElementLayout.Value;
            if (independentLayout)
            {
                DrawFeedRowIndependent(rect, entry, alpha, scale, highlight, age, editing, editControls);
                return;
            }

            DrawCombatLogBackdrop(rect, alpha, scale);
            DrawFeedRowStandard(rect, entry, alpha, scale, highlight, age, editing && editControls);
        }

        private static float GetFeedElementScale(ConfigEntry<float> entry)
        {
            return entry != null ? HudScaleLimits.Clamp(entry.Value, HudScaleLimits.KillFeedElementMin, HudScaleLimits.KillFeedElementMax) : 1f;
        }

        private static float GetFeedElementOffset(ConfigEntry<float> entry)
        {
            return entry != null ? entry.Value : 0f;
        }

        private static float ReserveFeedSlot(ref float cursor, ref bool hasPrevious, float width, float gap)
        {
            if (width <= 0f)
                return cursor;
            if (hasPrevious)
                cursor += gap;
            var x = cursor;
            cursor += width;
            hasPrevious = true;
            return x;
        }

        private static Texture2D ResolveFeedActorIcon(ImpactFaction faction, ImpactBoss boss, string assetHint,
            string role, bool isFollower, bool localKill, out bool bossVisual, out bool ownKillVisual)
        {
            bossVisual = false;
            ownKillVisual = false;
            if (localKill && Plugin.OwnKillLogoEnabled != null && Plugin.OwnKillLogoEnabled.Value)
            {
                var ownLogo = OwnKillLogoManager.GetConfiguredTexture();
                if (ownLogo != null)
                {
                    ownKillVisual = true;
                    return ownLogo;
                }
            }
            var showFaction = Plugin.ShowFactionIcon != null && Plugin.ShowFactionIcon.Value;
            var showBoss = Plugin.ShowBossIcon != null && Plugin.ShowBossIcon.Value;
            var customKind = CustomFactionIconPolicy.GetKind(faction, boss, role, isFollower);
            var customBossVisual = CustomFactionIconPolicy.IsBossStyle(customKind);
            if (customBossVisual ? showBoss : showFaction)
            {
                var customIcon = CustomFactionIconManager.GetConfiguredTexture(customKind);
                if (customIcon != null)
                {
                    bossVisual = customBossVisual;
                    return customIcon;
                }
            }
            if (showBoss && boss != ImpactBoss.None)
            {
                var bossIcon = ResolveBossIdentityIcon(boss, faction);
                if (bossIcon != null)
                {
                    bossVisual = true;
                    return bossIcon;
                }
            }
            return showFaction ? ResolveFactionIdentityIcon(faction, boss, assetHint) : null;
        }

        private static bool HasFeedActorIcon(ImpactFaction faction, ImpactBoss boss, string assetHint,
            string role, bool isFollower, bool localKill)
        {
            bool bossVisual, ownKillVisual;
            return ResolveFeedActorIcon(faction, boss, assetHint, role, isFollower, localKill, out bossVisual, out ownKillVisual) != null;
        }

        private static Rect DrawIndependentActorIcon(float slotX, Rect rowRect, ImpactFaction faction, ImpactBoss boss,
            string assetHint, string role, bool isFollower, bool localKill, float alpha, float baseScale, ConfigEntry<float> offsetXEntry,
            ConfigEntry<float> offsetYEntry, ConfigEntry<float> scaleEntry)
        {
            bool bossVisual, ownKillVisual;
            var texture = ResolveFeedActorIcon(faction, boss, assetHint, role, isFollower, localKill, out bossVisual, out ownKillVisual);
            if (texture == null)
                return new Rect();

            var localScale = GetFeedElementScale(scaleEntry);
            var size = SnapIdentityIconSize((Plugin.FactionIconSize != null ? HudScaleLimits.Clamp(Plugin.FactionIconSize.Value, HudScaleLimits.FactionIconSizeMin, HudScaleLimits.FactionIconSizeMax, 18f) : 18f) * baseScale * localScale);
            var x = slotX + GetFeedElementOffset(offsetXEntry) * baseScale;
            var y = rowRect.center.y - size * 0.5f + GetFeedElementOffset(offsetYEntry) * baseScale;
            var rect = new Rect(x, y, size, size);

            if (ownKillVisual)
            {
                var color = Plugin.OwnKillLogoColor != null ? Plugin.OwnKillLogoColor.Value : Color.white;
                var opacity = Plugin.OwnKillLogoOpacity != null ? Mathf.Clamp01(Plugin.OwnKillLogoOpacity.Value) : 1f;
                DrawIdentityTexture(rect, texture, WithAlpha(color, alpha * opacity));
            }
            else if (bossVisual)
            {
                var color = Plugin.BossIconColor != null ? Plugin.BossIconColor.Value : new Color(1.00f, 0.22f, 0.22f, 1.00f);
                var opacity = Plugin.BossIconOpacity != null ? Plugin.BossIconOpacity.Value : 1f;
                if (Plugin.BossIconGlow != null && Plugin.BossIconGlow.Value)
                {
                    var glowStrength = Plugin.BossIconGlowStrength != null ? Mathf.Clamp01(Plugin.BossIconGlowStrength.Value) : 0.24f;
                    var outerPad = 3f * baseScale * localScale;
                    DrawIdentityTexture(new Rect(rect.x - outerPad, rect.y - outerPad, rect.width + outerPad * 2f, rect.height + outerPad * 2f),
                        texture, WithAlpha(color, alpha * opacity * glowStrength * 0.30f), false);
                    var innerPad = 1.5f * baseScale * localScale;
                    DrawIdentityTexture(new Rect(rect.x - innerPad, rect.y - innerPad, rect.width + innerPad * 2f, rect.height + innerPad * 2f),
                        texture, WithAlpha(color, alpha * opacity * glowStrength * 0.55f), false);
                }
                DrawIdentityTexture(rect, texture, WithAlpha(color, alpha * Mathf.Clamp01(opacity)));
            }
            else
            {
                var color = Plugin.FactionIconColor != null ? Plugin.FactionIconColor.Value : Color.white;
                var opacity = Plugin.FactionIconOpacity != null ? Plugin.FactionIconOpacity.Value : 0.95f;
                DrawIdentityTexture(rect, texture, WithAlpha(color, alpha * Mathf.Clamp01(opacity)));
            }

            return rect;
        }

        private static void DrawFeedElementEditVisual(bool editing, bool editControls, Rect bounds, float scale, string label,
            DragTarget target, ConfigEntry<float> offsetX, ConfigEntry<float> offsetY, ConfigEntry<float> elementScale)
        {
            if (!editing || !editControls || bounds.width <= 0f || bounds.height <= 0f)
                return;

            DrawEditOutline(bounds, Mathf.Max(0.8f, scale));
            DrawElementLabel(new Vector2(bounds.center.x, bounds.y - 8f * scale), label, Mathf.Max(0.75f, scale));
            HandleFeedElementDrag(bounds, target, offsetX, offsetY, elementScale, scale,
                LocalizationManager.GetSettingName("05. Kill Feed Layout", "Independent Kill Feed Element Layout"));
        }

        private static void DrawFeedRowIndependent(Rect rect, KillFeedEntry entry, float alpha, float scale,
            VictimHighlightState highlight, float age, bool editing, bool editControls)
        {
            var killer = string.IsNullOrWhiteSpace(entry.Killer) ? "UNKNOWN" : entry.Killer;
            var victim = string.IsNullOrWhiteSpace(entry.Victim) ? "UNKNOWN" : entry.Victim;
            var victimAlpha = alpha * Mathf.Clamp01(highlight.AlphaMultiplier);
            var victimFactionBaseColor = GetVictimFactionNameColor(entry.VictimFaction, entry.VictimBoss, GetCachedVictimColorRole(entry), entry.VictimIsFollower);
            var victimBaseColor = Color.Lerp(victimFactionBaseColor, Color.white, Mathf.Clamp01(highlight.FlashAmount));
            var victimColor = WithAlpha(victimBaseColor, victimAlpha);
            var killerColor = WithAlpha(Plugin.KillerNameColor.Value, alpha);
            var weaponColor = WithAlpha(Plugin.WeaponNameColor.Value, alpha);
            var distanceColor = WithAlpha(Plugin.DistanceColor.Value, alpha);
            var headshotColor = WithAlpha(Plugin.HeadshotColor.Value, alpha);

            var cursor = rect.x;
            var hasPrevious = false;
            var gap = Math.Max(0f, Plugin.FeedElementSpacing.Value) * scale;
            var iconBaseSize = SnapIdentityIconSize((Plugin.FactionIconSize != null ? HudScaleLimits.Clamp(Plugin.FactionIconSize.Value, HudScaleLimits.FactionIconSizeMin, HudScaleLimits.FactionIconSizeMax, 18f) : 18f) * scale);

            var hasKillerIcon = Plugin.ShowKillerName.Value && HasFeedActorIcon(entry.KillerFaction, entry.KillerBoss,
                entry.KillerAssetHint, entry.KillerRole, entry.KillerIsFollower, entry.LocalKill);
            var killerIconSlotX = ReserveFeedSlot(ref cursor, ref hasPrevious, hasKillerIcon ? iconBaseSize : 0f, gap);
            if (hasKillerIcon)
            {
                var killerIconBounds = DrawIndependentActorIcon(killerIconSlotX, rect, entry.KillerFaction, entry.KillerBoss,
                    entry.KillerAssetHint, entry.KillerRole, entry.KillerIsFollower, entry.LocalKill, alpha, scale,
                    Plugin.FeedKillerIconOffsetX, Plugin.FeedKillerIconOffsetY, Plugin.FeedKillerIconScale);
                DrawFeedElementEditVisual(editing, editControls, killerIconBounds, scale, "KILLER ICON", DragTarget.KillFeedKillerIcon,
                    Plugin.FeedKillerIconOffsetX, Plugin.FeedKillerIconOffsetY, Plugin.FeedKillerIconScale);
            }

            if (Plugin.ShowKillerName.Value)
            {
                var slotX = ReserveFeedSlot(ref cursor, ref hasPrevious, 110f * scale, gap);
                var local = GetFeedElementScale(Plugin.FeedKillerNameScale);
                var w = 110f * scale * local;
                var h = rect.height * local;
                var bounds = new Rect(slotX + GetFeedElementOffset(Plugin.FeedKillerNameOffsetX) * scale,
                    rect.center.y - h * 0.5f + GetFeedElementOffset(Plugin.FeedKillerNameOffsetY) * scale, w, h);
                _feedNameStyle.fontSize = Mathf.RoundToInt(11.2f * scale * local);
                DrawFeedAnimatedText(bounds, killer, _feedNameStyle, killerColor, alpha, 1f * scale * local,
                    age, 0, scale * local, editControls);
                DrawFeedElementEditVisual(editing, editControls, bounds, scale, "KILLER NAME", DragTarget.KillFeedKillerName,
                    Plugin.FeedKillerNameOffsetX, Plugin.FeedKillerNameOffsetY, Plugin.FeedKillerNameScale);
            }

            var weaponTexture = ResolveWeaponIcon(entry);
            var showWeaponIcon = Plugin.ShowWeaponIcon != null && Plugin.ShowWeaponIcon.Value && weaponTexture != null;
            var showWeaponName = Plugin.ShowWeaponName != null && Plugin.ShowWeaponName.Value;
            if (showWeaponIcon || showWeaponName)
            {
                var weapon = string.IsNullOrWhiteSpace(entry.WeaponShortName) ? "WEAPON" : entry.WeaponShortName;
                _feedNameStyle.fontSize = Mathf.RoundToInt(11.2f * scale);
                var textBaseWidth = showWeaponName ? GetWeaponTextWidth(weapon, scale) : 0f;
                var iconBaseWidth = showWeaponIcon ? GetWeaponIconWidth(weaponTexture, scale, 1f) : 0f;
                var iconNameGap = showWeaponIcon && showWeaponName ? GetWeaponIconNameGap(scale, 1f) : 0f;
                var baseWidth = textBaseWidth + iconBaseWidth + iconNameGap;
                var slotX = ReserveFeedSlot(ref cursor, ref hasPrevious, baseWidth, gap);
                var local = GetFeedElementScale(Plugin.FeedWeaponScale);
                var groupX = slotX + GetFeedElementOffset(Plugin.FeedWeaponOffsetX) * scale;
                var groupY = rect.center.y - rect.height * local * 0.5f + GetFeedElementOffset(Plugin.FeedWeaponOffsetY) * scale;
                var groupWidth = baseWidth * local;
                var bounds = new Rect(groupX, groupY, groupWidth, rect.height * local);
                var placement = Plugin.WeaponIconPlacementEntry != null
                    ? Plugin.WeaponIconPlacementEntry.Value
                    : WeaponIconPlacement.BeforeWeaponName;
                var drawX = groupX;

                if (showWeaponIcon && (placement == WeaponIconPlacement.BeforeWeaponName || !showWeaponName))
                {
                    var iconBounds = DrawFeedWeaponIcon(rect, drawX, weaponTexture, alpha, scale, local, GetFeedElementOffset(Plugin.FeedWeaponOffsetY));
                    drawX += iconBounds.width;
                    if (showWeaponName)
                        drawX += GetWeaponIconNameGap(scale, local);
                }

                if (showWeaponName)
                {
                    _feedNameStyle.fontSize = Mathf.RoundToInt(11.2f * scale * local);
                    var textBounds = new Rect(drawX, groupY, textBaseWidth * local, rect.height * local);
                    DrawFeedAnimatedText(textBounds, weapon, _feedNameStyle, weaponColor, alpha, 1f * scale * local,
                        age, 1, scale * local, editControls);
                    drawX += textBounds.width;
                }

                if (showWeaponIcon && placement == WeaponIconPlacement.AfterWeaponName && showWeaponName)
                {
                    drawX += GetWeaponIconNameGap(scale, local);
                    DrawFeedWeaponIcon(rect, drawX, weaponTexture, alpha, scale, local, GetFeedElementOffset(Plugin.FeedWeaponOffsetY));
                }

                DrawFeedElementEditVisual(editing, editControls, bounds, scale, "WEAPON", DragTarget.KillFeedWeapon,
                    Plugin.FeedWeaponOffsetX, Plugin.FeedWeaponOffsetY, Plugin.FeedWeaponScale);
            }

            var hasVictimIcon = HasFeedActorIcon(entry.VictimFaction, entry.VictimBoss,
                entry.VictimAssetHint, entry.VictimRole, entry.VictimIsFollower, false);
            var victimIconSlotX = ReserveFeedSlot(ref cursor, ref hasPrevious, hasVictimIcon ? iconBaseSize : 0f, gap);
            if (hasVictimIcon)
            {
                var victimIconBounds = DrawIndependentActorIcon(victimIconSlotX, rect, entry.VictimFaction, entry.VictimBoss,
                    entry.VictimAssetHint, entry.VictimRole, entry.VictimIsFollower, false, alpha, scale,
                    Plugin.FeedVictimIconOffsetX, Plugin.FeedVictimIconOffsetY, Plugin.FeedVictimIconScale);
                DrawFeedElementEditVisual(editing, editControls, victimIconBounds, scale, "VICTIM ICON", DragTarget.KillFeedVictimIcon,
                    Plugin.FeedVictimIconOffsetX, Plugin.FeedVictimIconOffsetY, Plugin.FeedVictimIconScale);
            }

            if (Plugin.ShowVictimName.Value)
            {
                var baseWidth = GetVictimSlotWidth(victim, scale);
                var slotX = ReserveFeedSlot(ref cursor, ref hasPrevious, baseWidth, gap);
                var local = GetFeedElementScale(Plugin.FeedVictimNameScale);
                var bounds = new Rect(slotX + GetFeedElementOffset(Plugin.FeedVictimNameOffsetX) * scale,
                    rect.center.y - rect.height * local * 0.5f + GetFeedElementOffset(Plugin.FeedVictimNameOffsetY) * scale,
                    baseWidth * local, rect.height * local);
                _feedNameStyle.fontSize = Mathf.RoundToInt(11.2f * scale * local);
                if (Plugin.VictimHighlight.Value == VictimHighlightStyle.BracketBlink)
                {
                    var bracketWidth = 9f * scale * local;
                    var victimWidth = GetVictimTextWidth(victim, scale) * local;
                    var bracketColor = WithAlpha(victimFactionBaseColor, alpha * Mathf.Clamp01(highlight.BracketAlpha));
                    var victimReveal = DrawFeedAnimatedText(
                        new Rect(bounds.x + bracketWidth, bounds.y, victimWidth, bounds.height), victim, _feedNameStyle,
                        victimColor, victimAlpha, 1f * scale * local, age, 2, scale * local, editControls);
                    var bracketReveal = Mathf.Clamp01(victimReveal * 1.6f);
                    DrawLabelWithShadow(new Rect(bounds.x, bounds.y, bracketWidth, bounds.height), "<", _feedNameStyle,
                        bracketColor, alpha * highlight.BracketAlpha * bracketReveal, 0.8f * scale * local);
                    var rightReveal = Mathf.Clamp01((victimReveal - 0.72f) / 0.28f);
                    DrawLabelWithShadow(new Rect(bounds.x + bracketWidth + victimWidth, bounds.y, bracketWidth, bounds.height), ">", _feedNameStyle,
                        bracketColor, alpha * highlight.BracketAlpha * rightReveal, 0.8f * scale * local);
                }
                else
                {
                    DrawFeedAnimatedText(bounds, victim, _feedNameStyle, victimColor, victimAlpha, 1f * scale * local,
                        age, 2, scale * local, editControls);
                }
                DrawFeedElementEditVisual(editing, editControls, bounds, scale, "VICTIM NAME", DragTarget.KillFeedVictimName,
                    Plugin.FeedVictimNameOffsetX, Plugin.FeedVictimNameOffsetY, Plugin.FeedVictimNameScale);
            }

            if (Plugin.ShowDistance.Value)
            {
                var slotX = ReserveFeedSlot(ref cursor, ref hasPrevious, 42f * scale, gap);
                var local = GetFeedElementScale(Plugin.FeedDistanceScale);
                var bounds = new Rect(slotX + GetFeedElementOffset(Plugin.FeedDistanceOffsetX) * scale,
                    rect.center.y - rect.height * local * 0.5f + GetFeedElementOffset(Plugin.FeedDistanceOffsetY) * scale,
                    42f * scale * local, rect.height * local);
                string distance;
                if (entry.DistanceMeters >= 0f)
                {
                    var distanceMeters = Mathf.RoundToInt(entry.DistanceMeters);
                    if (entry.CachedDistanceMeters != distanceMeters)
                    {
                        entry.CachedDistanceMeters = distanceMeters;
                        entry.CachedDistanceText = HudNumericTextCache.Meters(distanceMeters);
                    }
                    distance = entry.CachedDistanceText;
                }
                else distance = "--m";
                _feedDistanceStyle.fontSize = Mathf.RoundToInt(11.2f * scale * local);
                DrawFeedAnimatedText(bounds, distance, _feedDistanceStyle, distanceColor, alpha, 1f * scale * local,
                    age, 3, scale * local, editControls);
                DrawFeedElementEditVisual(editing, editControls, bounds, scale, "DISTANCE", DragTarget.KillFeedDistance,
                    Plugin.FeedDistanceOffsetX, Plugin.FeedDistanceOffsetY, Plugin.FeedDistanceScale);
            }

            if (Plugin.ShowFeedHeadshotMarker.Value)
            {
                var slotX = ReserveFeedSlot(ref cursor, ref hasPrevious, 14f * scale, gap);
                var local = GetFeedElementScale(Plugin.FeedHeadshotScale);
                var size = 14f * scale * local;
                var bounds = new Rect(slotX + GetFeedElementOffset(Plugin.FeedHeadshotOffsetX) * scale,
                    rect.center.y - size * 0.5f + GetFeedElementOffset(Plugin.FeedHeadshotOffsetY) * scale, size, size);
                if (entry.Headshot)
                {
                    if (editControls)
                    {
                        DrawHeadshotMarker(bounds.center, 5f * scale * local, headshotColor);
                    }
                    else
                    {
                        GetFeedAuxElementAnimation(age, 4, scale * local, out var markerAlpha, out var markerOffsetX,
                            out var markerOffsetY, out var markerScale);
                        var markerCenter = new Vector2(bounds.center.x + markerOffsetX, bounds.center.y + markerOffsetY);
                        DrawHeadshotMarker(markerCenter, 5f * scale * local * markerScale,
                            WithAlpha(headshotColor, alpha * markerAlpha));
                    }
                }
                DrawFeedElementEditVisual(editing, editControls, bounds, scale, "HEADSHOT", DragTarget.KillFeedHeadshot,
                    Plugin.FeedHeadshotOffsetX, Plugin.FeedHeadshotOffsetY, Plugin.FeedHeadshotScale);
            }
        }

        private static void DrawFeedRowStandard(Rect rect, KillFeedEntry entry, float alpha, float scale,
            VictimHighlightState highlight, float age, bool disableTextAnimation)
        {
            var killer = string.IsNullOrWhiteSpace(entry.Killer) ? "UNKNOWN" : entry.Killer;
            var victim = string.IsNullOrWhiteSpace(entry.Victim) ? "UNKNOWN" : entry.Victim;

            _feedNameStyle.fontSize = Mathf.RoundToInt(11.2f * scale);
            _feedDistanceStyle.fontSize = Mathf.RoundToInt(11.2f * scale);

            var killerColor = WithAlpha(Plugin.KillerNameColor.Value, alpha);
            var victimAlpha = alpha * Mathf.Clamp01(highlight.AlphaMultiplier);
            var victimFactionBaseColor = GetVictimFactionNameColor(entry.VictimFaction, entry.VictimBoss, GetCachedVictimColorRole(entry), entry.VictimIsFollower);
            var victimBaseColor = Color.Lerp(victimFactionBaseColor, Color.white, Mathf.Clamp01(highlight.FlashAmount));
            var victimColor = WithAlpha(victimBaseColor, victimAlpha);
            var weaponColor = WithAlpha(Plugin.WeaponNameColor.Value, alpha);
            var distanceColor = WithAlpha(Plugin.DistanceColor.Value, alpha);
            var headshotColor = WithAlpha(Plugin.HeadshotColor.Value, alpha);

            var x = rect.x;
            var hasPrevious = false;
            var elementGap = Math.Max(0f, Plugin.FeedElementSpacing.Value) * scale;

            if (Plugin.ShowKillerName.Value)
                DrawActorIcons(ref x, ref hasPrevious, rect, entry.KillerFaction, entry.KillerBoss,
                    entry.KillerAssetHint, entry.KillerRole, entry.KillerIsFollower, entry.LocalKill, alpha, scale, elementGap);

            if (Plugin.ShowKillerName.Value)
            {
                if (hasPrevious) x += elementGap;
                DrawFeedAnimatedText(new Rect(x, rect.y, 110f * scale, rect.height), killer,
                    _feedNameStyle, killerColor, alpha, 1f * scale, age, 0, scale, disableTextAnimation);
                x += 110f * scale;
                hasPrevious = true;
            }

            var weaponTexture = ResolveWeaponIcon(entry);
            var showWeaponIcon = Plugin.ShowWeaponIcon != null && Plugin.ShowWeaponIcon.Value && weaponTexture != null;
            var showWeaponName = Plugin.ShowWeaponName != null && Plugin.ShowWeaponName.Value;
            if (showWeaponIcon || showWeaponName)
            {
                if (hasPrevious) x += elementGap;
                var weapon = string.IsNullOrWhiteSpace(entry.WeaponShortName) ? "WEAPON" : entry.WeaponShortName;
                var placement = Plugin.WeaponIconPlacementEntry != null
                    ? Plugin.WeaponIconPlacementEntry.Value
                    : WeaponIconPlacement.BeforeWeaponName;

                if (showWeaponIcon && (placement == WeaponIconPlacement.BeforeWeaponName || !showWeaponName))
                {
                    var iconBounds = DrawFeedWeaponIcon(rect, x, weaponTexture, alpha, scale, 1f, 0f);
                    x += iconBounds.width;
                    if (showWeaponName)
                        x += GetWeaponIconNameGap(scale, 1f);
                }

                if (showWeaponName)
                {
                    var weaponWidth = GetWeaponTextWidth(weapon, scale);
                    DrawFeedAnimatedText(new Rect(x, rect.y, weaponWidth, rect.height), weapon,
                        _feedNameStyle, weaponColor, alpha, 1f * scale, age, 1, scale, disableTextAnimation);
                    x += weaponWidth;
                }

                if (showWeaponIcon && placement == WeaponIconPlacement.AfterWeaponName && showWeaponName)
                {
                    x += GetWeaponIconNameGap(scale, 1f);
                    var iconBounds = DrawFeedWeaponIcon(rect, x, weaponTexture, alpha, scale, 1f, 0f);
                    x += iconBounds.width;
                }

                hasPrevious = true;
            }

            DrawActorIcons(ref x, ref hasPrevious, rect, entry.VictimFaction, entry.VictimBoss,
                entry.VictimAssetHint, entry.VictimRole, entry.VictimIsFollower, false, alpha, scale, elementGap);

            if (Plugin.ShowVictimName.Value)
            {
                if (hasPrevious) x += elementGap;

                if (Plugin.VictimHighlight.Value == VictimHighlightStyle.BracketBlink)
                {
                    var bracketWidth = 9f * scale;
                    var victimWidth = GetVictimTextWidth(victim, scale);
                    var bracketColor = WithAlpha(victimFactionBaseColor, alpha * Mathf.Clamp01(highlight.BracketAlpha));
                    var victimReveal = DrawFeedAnimatedText(
                        new Rect(x + bracketWidth, rect.y, victimWidth, rect.height), victim,
                        _feedNameStyle, victimColor, victimAlpha, 1f * scale, age, 2, scale, disableTextAnimation);
                    var bracketReveal = Mathf.Clamp01(victimReveal * 1.6f);
                    DrawLabelWithShadow(new Rect(x, rect.y, bracketWidth, rect.height), "<",
                        _feedNameStyle, bracketColor, alpha * highlight.BracketAlpha * bracketReveal, 0.8f * scale);
                    var rightReveal = Mathf.Clamp01((victimReveal - 0.72f) / 0.28f);
                    DrawLabelWithShadow(new Rect(x + bracketWidth + victimWidth, rect.y, bracketWidth, rect.height), ">",
                        _feedNameStyle, bracketColor, alpha * highlight.BracketAlpha * rightReveal, 0.8f * scale);
                    x += victimWidth + 18f * scale;
                }
                else
                {
                    var victimWidth = GetVictimTextWidth(victim, scale);
                    DrawFeedAnimatedText(new Rect(x, rect.y, victimWidth, rect.height), victim,
                        _feedNameStyle, victimColor, victimAlpha, 1f * scale, age, 2, scale, disableTextAnimation);
                    x += victimWidth;
                }

                hasPrevious = true;
            }

            if (Plugin.ShowDistance.Value)
            {
                if (hasPrevious) x += elementGap;
                string distance;
                if (entry.DistanceMeters >= 0f)
                {
                    var distanceMeters = Mathf.RoundToInt(entry.DistanceMeters);
                    if (entry.CachedDistanceMeters != distanceMeters)
                    {
                        entry.CachedDistanceMeters = distanceMeters;
                        entry.CachedDistanceText = HudNumericTextCache.Meters(distanceMeters);
                    }
                    distance = entry.CachedDistanceText;
                }
                else
                {
                    distance = "--m";
                }
                DrawFeedAnimatedText(new Rect(x, rect.y, 42f * scale, rect.height), distance,
                    _feedDistanceStyle, distanceColor, alpha, 1f * scale, age, 3, scale, disableTextAnimation);
                x += 42f * scale;
                hasPrevious = true;
            }

            if (Plugin.ShowFeedHeadshotMarker.Value)
            {
                if (hasPrevious) x += elementGap;
                if (entry.Headshot)
                {
                    if (disableTextAnimation)
                    {
                        DrawHeadshotMarker(new Vector2(x + 7f * scale, rect.center.y), 5.0f * scale, headshotColor);
                    }
                    else
                    {
                        GetFeedAuxElementAnimation(age, 4, scale, out var markerAlpha, out var markerOffsetX,
                            out var markerOffsetY, out var markerScale);
                        DrawHeadshotMarker(new Vector2(x + 7f * scale + markerOffsetX, rect.center.y + markerOffsetY),
                            5.0f * scale * markerScale, WithAlpha(headshotColor, alpha * markerAlpha));
                    }
                }
            }
        }

        private static string GetCachedVictimColorRole(KillFeedEntry entry)
        {
            var source = entry.VictimRole ?? string.Empty;
            if (!string.Equals(entry.CachedVictimColorRoleSource, source, StringComparison.Ordinal))
            {
                entry.CachedVictimColorRoleSource = source;
                entry.CachedVictimColorRoleNormalized = source.Trim().ToUpperInvariant();
            }
            return entry.CachedVictimColorRoleNormalized;
        }

        private static Color GetVictimFactionNameColor(ImpactFaction faction, ImpactBoss boss, string normalizedRole, bool isFollower)
        {
            if (Plugin.ColorVictimNameByFaction == null || !Plugin.ColorVictimNameByFaction.Value)
                return Plugin.VictimNameColor.Value;

            if (faction == ImpactFaction.USEC)
                return Plugin.VictimUsecColor != null ? Plugin.VictimUsecColor.Value : new Color(0.28f, 0.66f, 1.00f, 1f);
            if (faction == ImpactFaction.BEAR)
                return Plugin.VictimBearColor != null ? Plugin.VictimBearColor.Value : new Color(1.00f, 0.53f, 0.18f, 1f);

            if (faction == ImpactFaction.Cultist)
                return Plugin.VictimCultistColor != null ? Plugin.VictimCultistColor.Value : new Color(0.72f, 0.34f, 0.82f, 1f);

            if (faction == ImpactFaction.Raider)
                return Plugin.VictimRaiderColor != null ? Plugin.VictimRaiderColor.Value : new Color(0.70f, 0.48f, 0.96f, 1f);

            if (faction == ImpactFaction.Rogue && normalizedRole != "BOSSKNIGHT")
                return Plugin.VictimRogueColor != null ? Plugin.VictimRogueColor.Value : new Color(0.28f, 0.80f, 0.86f, 1f);

            if (isFollower || IsFollowerVictimRole(normalizedRole))
                return Plugin.VictimFollowerColor != null ? Plugin.VictimFollowerColor.Value : new Color(0.95f, 0.68f, 0.24f, 1f);

            if (boss != ImpactBoss.None)
                return Plugin.VictimBossColor != null ? Plugin.VictimBossColor.Value : new Color(1.00f, 0.28f, 0.24f, 1f);

            switch (faction)
            {
                case ImpactFaction.USEC:
                    return Plugin.VictimUsecColor != null ? Plugin.VictimUsecColor.Value : new Color(0.28f, 0.66f, 1.00f, 1f);
                case ImpactFaction.BEAR:
                    return Plugin.VictimBearColor != null ? Plugin.VictimBearColor.Value : new Color(1.00f, 0.53f, 0.18f, 1f);
                case ImpactFaction.Scav:
                    return Plugin.VictimScavColor != null ? Plugin.VictimScavColor.Value : new Color(0.64f, 0.67f, 0.70f, 1f);
                case ImpactFaction.Rogue:
                    return Plugin.VictimRogueColor != null ? Plugin.VictimRogueColor.Value : new Color(0.28f, 0.80f, 0.86f, 1f);
                default:
                    return Plugin.VictimNameColor.Value;
            }
        }

        private static bool IsFollowerVictimRole(string normalizedRole)
        {
            if (string.IsNullOrEmpty(normalizedRole))
                return false;

            if (normalizedRole == "FOLLOWERBIGPIPE" || normalizedRole == "FOLLOWERBIRDEYE" ||
                normalizedRole == "FOLLOWERZRYACHIY")
                return false;

            return normalizedRole.StartsWith("FOLLOWER", StringComparison.Ordinal) ||
                   normalizedRole.Contains("GUARD") ||
                   normalizedRole == "BOSSBOARSNIPER" ||
                   normalizedRole == "TAGILLAHELPERAGRO";
        }

        private static void DrawActorIcons(ref float x, ref bool hasPrevious, Rect rect,
            ImpactFaction faction, ImpactBoss boss, string assetHint, string role, bool isFollower, bool localKill,
            float alpha, float scale, float elementGap)
        {
            bool bossVisual, ownKillVisual;
            var texture = ResolveFeedActorIcon(faction, boss, assetHint, role, isFollower, localKill,
                out bossVisual, out ownKillVisual);
            if (texture == null)
                return;
            var ownKillIcon = ownKillVisual ? texture : null;
            var bossIcon = bossVisual ? texture : null;
            var factionIcon = !ownKillVisual && !bossVisual ? texture : null;

            if (hasPrevious)
                x += elementGap;

            if (ownKillIcon != null)
            {
                var size = SnapIdentityIconSize((Plugin.FactionIconSize != null ? HudScaleLimits.Clamp(Plugin.FactionIconSize.Value, HudScaleLimits.FactionIconSizeMin, HudScaleLimits.FactionIconSizeMax, 18f) : 18f) * scale);
                var color = Plugin.OwnKillLogoColor != null ? Plugin.OwnKillLogoColor.Value : Color.white;
                var opacity = Plugin.OwnKillLogoOpacity != null ? Mathf.Clamp01(Plugin.OwnKillLogoOpacity.Value) : 1f;
                DrawIdentityTexture(new Rect(x, rect.center.y - size * 0.5f, size, size), ownKillIcon, WithAlpha(color, alpha * opacity));
                x += size;
            }
            else if (factionIcon != null)
            {
                var size = SnapIdentityIconSize((Plugin.FactionIconSize != null ? HudScaleLimits.Clamp(Plugin.FactionIconSize.Value, HudScaleLimits.FactionIconSizeMin, HudScaleLimits.FactionIconSizeMax, 18f) : 18f) * scale);
                var color = Plugin.FactionIconColor != null ? Plugin.FactionIconColor.Value : Color.white;
                var opacity = Plugin.FactionIconOpacity != null ? Plugin.FactionIconOpacity.Value : 0.95f;
                DrawIdentityTexture(new Rect(x, rect.center.y - size * 0.5f, size, size),
                    factionIcon, WithAlpha(color, alpha * Mathf.Clamp01(opacity)));
                x += size;
            }

            if (bossIcon != null)
            {

                var size = SnapIdentityIconSize((Plugin.FactionIconSize != null ? HudScaleLimits.Clamp(Plugin.FactionIconSize.Value, HudScaleLimits.FactionIconSizeMin, HudScaleLimits.FactionIconSizeMax, 18f) : 18f) * scale);
                var color = Plugin.BossIconColor != null
                    ? Plugin.BossIconColor.Value
                    : new Color(1.00f, 0.22f, 0.22f, 1.00f);
                var opacity = Plugin.BossIconOpacity != null ? Plugin.BossIconOpacity.Value : 1f;

                if (Plugin.BossIconGlow != null && Plugin.BossIconGlow.Value)
                {
                    var glowStrength = Plugin.BossIconGlowStrength != null
                        ? Mathf.Clamp01(Plugin.BossIconGlowStrength.Value)
                        : 0.24f;
                    var centerY = rect.center.y;

                    var outerPad = 3.0f * scale;
                    DrawIdentityTexture(
                        new Rect(x - outerPad, centerY - (size + outerPad * 2f) * 0.5f,
                            size + outerPad * 2f, size + outerPad * 2f),
                        bossIcon, WithAlpha(color, alpha * opacity * glowStrength * 0.30f), false);

                    var innerPad = 1.5f * scale;
                    DrawIdentityTexture(
                        new Rect(x - innerPad, centerY - (size + innerPad * 2f) * 0.5f,
                            size + innerPad * 2f, size + innerPad * 2f),
                        bossIcon, WithAlpha(color, alpha * opacity * glowStrength * 0.55f), false);
                }

                DrawIdentityTexture(new Rect(x, rect.center.y - size * 0.5f, size, size),
                    bossIcon, WithAlpha(color, alpha * Mathf.Clamp01(opacity)));
                x += size;
            }

            hasPrevious = true;
        }

        private static Texture2D ResolveBossIdentityIcon(ImpactBoss boss, ImpactFaction faction)
        {
            try
            {
                var replacement = TargetIdentityIcons.GetBossReplacement(boss, faction);
                if (replacement != null)
                    return replacement;
            }
            catch { }

            try
            {
                return BossIconResolver.GetBossIcon(boss);
            }
            catch
            {
                return null;
            }
        }

        private static Texture2D ResolveFactionIdentityIcon(ImpactFaction faction, ImpactBoss boss, string assetHint)
        {
            try
            {
                var replacement = TargetIdentityIcons.GetFactionReplacement(faction, boss);
                if (replacement != null)
                    return replacement;
            }
            catch { }

            try
            {
                if (!FactionIconResolver.CanAttempt(faction))
                    return null;
                return FactionIconResolver.GetFactionIcon(faction, assetHint);
            }
            catch
            {
                return null;
            }
        }

        private static float SnapIdentityIconSize(float size)
        {
            size *= 1.12f;
            var best = IdentityIconSizeSteps[0];
            var bestDistance = Mathf.Abs(size - best);
            for (var i = 1; i < IdentityIconSizeSteps.Length; i++)
            {
                var candidate = IdentityIconSizeSteps[i];
                var distance = Mathf.Abs(size - candidate);
                if (distance < bestDistance)
                {
                    best = candidate;
                    bestDistance = distance;
                }
            }

            return best;
        }

        private static Color GetIdentityOutlineColor(Color color)
        {
            return new Color(0f, 0f, 0f, Mathf.Clamp01(color.a * 0.35f));
        }

        private static float GetIdentityOutlineOffset(float size)
        {
            return size >= 24f ? 2f : 1f;
        }

        private static Rect RoundRectToPixels(Rect rect)
        {
            return new Rect(
                Mathf.Round(rect.x),
                Mathf.Round(rect.y),
                Mathf.Round(rect.width),
                Mathf.Round(rect.height));
        }

        private static void DrawIdentityTexture(Rect rect, Texture2D texture, Color color, bool applyOutline = true)
        {
            if (texture == null)
                return;

            color = CustomFactionIconManager.ResolveTint(texture, color);
            rect = RoundRectToPixels(rect);
            var configurableOutline = IsHudImageOutlineEnabled();
            if (configurableOutline && applyOutline)
            {
                DrawHudImageWithOutline(rect, texture, ScaleMode.ScaleToFit, true, color);
                return;
            }

            var previousGuiColor = GUI.color;
            try
            {
                if (!configurableOutline)
                {
                    var outlineColor = GetIdentityOutlineColor(color);
                    var outlineOffset = GetIdentityOutlineOffset(rect.width);
                    if (outlineColor.a > 0.001f)
                    {
                        GUI.color = outlineColor;
                        GUI.DrawTexture(RoundRectToPixels(new Rect(rect.x - outlineOffset, rect.y, rect.width, rect.height)), texture, ScaleMode.ScaleToFit, true);
                        GUI.DrawTexture(RoundRectToPixels(new Rect(rect.x + outlineOffset, rect.y, rect.width, rect.height)), texture, ScaleMode.ScaleToFit, true);
                        GUI.DrawTexture(RoundRectToPixels(new Rect(rect.x, rect.y - outlineOffset, rect.width, rect.height)), texture, ScaleMode.ScaleToFit, true);
                        GUI.DrawTexture(RoundRectToPixels(new Rect(rect.x, rect.y + outlineOffset, rect.width, rect.height)), texture, ScaleMode.ScaleToFit, true);
                    }
                }

                GUI.color = color;
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
            }
            finally
            {
                GUI.color = previousGuiColor;
            }
        }

        private static Texture2D ResolveWeaponIcon(KillFeedEntry entry)
        {
            if (entry == null || Plugin.ShowWeaponIcon == null || !Plugin.ShowWeaponIcon.Value)
                return null;

            if (entry.CachedWeaponIconResolved)
                return entry.CachedWeaponIcon;

            entry.CachedWeaponIconResolved = true;
            try
            {
                entry.CachedWeaponIcon = WeaponIconRegistry.Resolve(entry.WeaponTemplateId, entry.WeaponShortName);
                if (entry.CachedWeaponIcon == null && Plugin.IsDebugLoggingEnabled)
                {
                    var diagnosticKey = (entry.WeaponTemplateId ?? string.Empty) + "|" + (entry.WeaponShortName ?? string.Empty);
                    if (MissingWeaponIconDiagnostics.Count >= 256)
                        MissingWeaponIconDiagnostics.Clear();
                    if (MissingWeaponIconDiagnostics.Add(diagnosticKey))
                    {
                        Plugin.Debug("Kill Feed weapon icon mapping miss: weapon='" +
                                     (entry.WeaponShortName ?? string.Empty) + "' template='" +
                                     (entry.WeaponTemplateId ?? string.Empty) + "'.");
                    }
                }
            }
            catch
            {
                entry.CachedWeaponIcon = null;
            }

            return entry.CachedWeaponIcon;
        }

        private static float GetWeaponIconHeight(float scale, float localScale)
        {
            var configured = Plugin.WeaponIconHeight != null ? Plugin.WeaponIconHeight.Value : 15f;
            return HudScaleLimits.Clamp(configured, HudScaleLimits.WeaponIconHeightMin, HudScaleLimits.WeaponIconHeightMax, 15f) * scale * Mathf.Max(HudScaleLimits.KillFeedElementMin, localScale);
        }

        private static float GetWeaponIconWidth(Texture2D texture, float scale, float localScale)
        {
            if (texture == null || texture.width <= 0 || texture.height <= 0)
                return 0f;

            var height = GetWeaponIconHeight(scale, localScale);
            var aspect = Mathf.Clamp(WeaponIconRegistry.GetVisibleAspect(texture), 0.35f, 8.0f);
            return Mathf.Clamp(height * aspect, 6f * scale * localScale, 480f * scale * localScale);
        }

        private static float GetWeaponIconNameGap(float scale, float localScale)
        {
            var configured = Plugin.WeaponIconGap != null ? Plugin.WeaponIconGap.Value : 4f;
            return Mathf.Clamp(configured, 0f, 20f) * scale * Mathf.Max(0.50f, localScale);
        }

        private static Rect DrawFeedWeaponIcon(Rect rowRect, float x, Texture2D texture, float alpha,
            float scale, float localScale, float extraOffsetY)
        {
            if (texture == null)
                return new Rect();

            var height = GetWeaponIconHeight(scale, localScale);
            var width = GetWeaponIconWidth(texture, scale, localScale);
            var y = rowRect.center.y - height * 0.5f + extraOffsetY * scale;
            var rect = new Rect(x, y, width, height);
            var color = Plugin.WeaponIconColor != null ? Plugin.WeaponIconColor.Value : Color.white;
            var opacity = Plugin.WeaponIconOpacity != null ? Mathf.Clamp01(Plugin.WeaponIconOpacity.Value) : 0.95f;
            DrawMirroredWeaponTexture(rect, texture, WithAlpha(color, alpha * opacity));
            return rect;
        }

        private static void DrawMirroredWeaponTexture(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null)
                return;

            rect = RoundRectToPixels(rect);
            var visibleUv = WeaponIconRegistry.GetVisibleUv(texture);
            var mirroredUv = new Rect(visibleUv.x + visibleUv.width, visibleUv.y, -visibleUv.width, visibleUv.height);
            if (IsHudImageOutlineEnabled())
            {
                DrawHudImageWithOutline(rect, texture, mirroredUv, true, color);
                return;
            }

            var previousGuiColor = GUI.color;
            try
            {
                var outlineColor = GetIdentityOutlineColor(color);
                const float outlineOffset = 1f;
                if (outlineColor.a > 0.001f)
                {
                    GUI.color = outlineColor;
                    GUI.DrawTextureWithTexCoords(RoundRectToPixels(new Rect(rect.x - outlineOffset, rect.y, rect.width, rect.height)), texture, mirroredUv, true);
                    GUI.DrawTextureWithTexCoords(RoundRectToPixels(new Rect(rect.x + outlineOffset, rect.y, rect.width, rect.height)), texture, mirroredUv, true);
                    GUI.DrawTextureWithTexCoords(RoundRectToPixels(new Rect(rect.x, rect.y - outlineOffset, rect.width, rect.height)), texture, mirroredUv, true);
                    GUI.DrawTextureWithTexCoords(RoundRectToPixels(new Rect(rect.x, rect.y + outlineOffset, rect.width, rect.height)), texture, mirroredUv, true);
                }

                GUI.color = color;
                GUI.DrawTextureWithTexCoords(rect, texture, mirroredUv, true);
            }
            finally
            {
                GUI.color = previousGuiColor;
            }
        }

        private static float GetWeaponGroupWidthUnscaled(float scale, IReadOnlyList<KillFeedEntry> entries, bool editing)
        {
            var showName = Plugin.ShowWeaponName != null && Plugin.ShowWeaponName.Value;
            var showIcon = Plugin.ShowWeaponIcon != null && Plugin.ShowWeaponIcon.Value;
            var nameWidth = showName ? GetWeaponNameWidth(scale, entries, editing) : 0f;
            var iconWidth = showIcon ? GetMaxWeaponIconWidthUnscaled(scale, entries, editing) : 0f;
            if (nameWidth <= 0f && iconWidth <= 0f)
                return 0f;

            var gap = nameWidth > 0f && iconWidth > 0f
                ? GetWeaponIconNameGap(1f, 1f)
                : 0f;
            return nameWidth + iconWidth + gap;
        }

        private static float GetMaxWeaponIconWidthUnscaled(float scale, IReadOnlyList<KillFeedEntry> entries, bool editing)
        {
            if (Plugin.ShowWeaponIcon == null || !Plugin.ShowWeaponIcon.Value)
                return 0f;

            var maxScaled = 0f;
            if (editing)
            {
                var texture = WeaponIconRegistry.Resolve("59d6088586f774275f37482f", "AKM");
                maxScaled = GetWeaponIconWidth(texture, scale, 1f);
            }

            if (entries != null)
            {
                for (var i = 0; i < entries.Count; i++)
                {
                    var texture = ResolveWeaponIcon(entries[i]);
                    maxScaled = Math.Max(maxScaled, GetWeaponIconWidth(texture, scale, 1f));
                }
            }

            return maxScaled / Math.Max(0.01f, scale);
        }

        private static float GetWeaponTextWidth(string weapon, float scale)
        {
            var fontSize = Mathf.RoundToInt(11.2f * scale);
            _feedNameStyle.fontSize = fontSize;
            if (_weaponTextWidthFontSize != fontSize)
            {
                _weaponTextWidthFontSize = fontSize;
                WeaponTextWidthCache.Clear();
            }

            weapon = string.IsNullOrWhiteSpace(weapon) ? "WEAPON" : weapon;
            if (WeaponTextWidthCache.TryGetValue(weapon, out var cached))
                return cached;

            var pixels = MeasureText(_feedNameStyle, weapon).x + 4f * scale;
            cached = Mathf.Clamp(pixels, 36f * scale, 220f * scale);
            if (WeaponTextWidthCache.Count > 128)
                WeaponTextWidthCache.Clear();
            WeaponTextWidthCache[weapon] = cached;
            return cached;
        }

    }
}
