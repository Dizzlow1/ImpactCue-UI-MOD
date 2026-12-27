using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static GUIStyle _raidLocationBannerStyle;
        private static GUIStyle _raidLocationBannerInfoStyle;
        private static Font _raidLocationBannerFont;
        private static bool _raidLocationBannerFontResolved;
        private static string _raidLocationBannerMapKey = string.Empty;
        private static string _raidLocationBannerText = string.Empty;
        private static ulong _raidLocationBannerSceneHandle = ulong.MaxValue;
        private static float _raidLocationBannerStartedAt = -1f;

        internal static void BeginRaidLocationBanner(string mapKey, string sceneName, ulong sceneHandle)
        {
            mapKey = (mapKey ?? string.Empty).Trim();

            if (_raidLocationBannerStartedAt >= 0f &&
                _raidLocationBannerSceneHandle == sceneHandle &&
                string.Equals(_raidLocationBannerMapKey, mapKey, StringComparison.OrdinalIgnoreCase))
                return;

            var text = ResolveRaidLocationDisplayName(mapKey, sceneName);
            _raidLocationBannerSceneHandle = sceneHandle;
            _raidLocationBannerMapKey = mapKey;
            _raidLocationBannerText = text;
            _raidLocationBannerStartedAt = string.IsNullOrWhiteSpace(text)
                ? -1f
                : Time.realtimeSinceStartup;
        }

        internal static void ResetRaidLocationBanner()
        {
            _raidLocationBannerSceneHandle = ulong.MaxValue;
            _raidLocationBannerMapKey = string.Empty;
            _raidLocationBannerText = string.Empty;
            _raidLocationBannerStartedAt = -1f;
        }

        private static void DrawRaidLocationBanner(bool editing, bool previewing)
        {
            if (Plugin.RaidLocationBannerEnabled == null || !Plugin.RaidLocationBannerEnabled.Value)
                return;
            if (StandaloneSettingsWindow.IsOpen && !previewing)
                return;

            var text = _raidLocationBannerText;
            if (previewing && string.IsNullOrWhiteSpace(text))
                text = ResolveRaidLocationDisplayName("laboratory", string.Empty);

            if (string.IsNullOrWhiteSpace(text))
                return;

            text = FormatRaidLocationBannerText(text);

            var alpha = 1f;
            if (!previewing)
            {
                if (_raidLocationBannerStartedAt < 0f)
                    return;

                var duration = Plugin.RaidLocationBannerDuration != null
                    ? Mathf.Clamp(Plugin.RaidLocationBannerDuration.Value, 1f, 10f)
                    : 4f;
                var elapsed = Time.realtimeSinceStartup - _raidLocationBannerStartedAt;
                if (elapsed < 0f || elapsed >= duration)
                    return;

                var fadeIn = Mathf.Min(0.25f, duration * 0.20f);
                var fadeOut = Mathf.Min(0.75f, duration * 0.30f);
                if (fadeIn > 0.001f && elapsed < fadeIn)
                    alpha = Mathf.SmoothStep(0f, 1f, elapsed / fadeIn);
                else
                {
                    var remaining = duration - elapsed;
                    if (fadeOut > 0.001f && remaining < fadeOut)
                        alpha = Mathf.SmoothStep(0f, 1f, remaining / fadeOut);
                }

                if (alpha <= 0.001f)
                    return;
            }

            if (_raidLocationBannerStyle == null)
            {
                _raidLocationBannerStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Normal,
                    clipping = TextClipping.Clip
                };
            }
            EnsureRaidLocationBannerTacticalFont();

            var screenScale = Mathf.Max(0.72f, GetScreenScale());
            var localScale = Plugin.RaidLocationBannerScale != null
                ? Mathf.Clamp(Plugin.RaidLocationBannerScale.Value, 0.60f, 1.60f)
                : 1f;
            var globalScale = Plugin.GlobalHudScale != null
                ? Mathf.Max(0.1f, Plugin.GlobalHudScale.Value)
                : 1f;
            var scale = screenScale * localScale * globalScale;
            _raidLocationBannerStyle.fontSize = Mathf.Max(16, Mathf.RoundToInt(30f * scale));

            var localOpacity = Plugin.RaidLocationBannerOpacity != null
                ? Mathf.Clamp01(Plugin.RaidLocationBannerOpacity.Value)
                : 0.95f;
            var baseColor = Plugin.RaidLocationBannerColor != null
                ? Plugin.RaidLocationBannerColor.Value
                : Color.white;
            var color = WithAlpha(baseColor, alpha * localOpacity);

            var measured = MeasureText(_raidLocationBannerStyle, text);
            var width = Mathf.Clamp(measured.x + 48f * scale, 140f * scale, Screen.width * 0.90f);
            var height = Mathf.Max(38f, 54f * scale);
            var centerX = (Plugin.RaidLocationBannerX != null ? Mathf.Clamp01(Plugin.RaidLocationBannerX.Value) : 0.50f) * Screen.width;
            var y = (Plugin.RaidLocationBannerY != null ? Mathf.Clamp01(Plugin.RaidLocationBannerY.Value) : 0.050f) * Screen.height;
            centerX = Mathf.Clamp(centerX, width * 0.5f, Math.Max(width * 0.5f, Screen.width - width * 0.5f));
            y = Mathf.Clamp(y, 0f, Math.Max(0f, Screen.height - height));
            var rect = new Rect(centerX - width * 0.5f, y, width, height);

            DrawRaidLocationCrispLabel(rect, text, _raidLocationBannerStyle, color);

            var infoRow = DrawRaidLocationSummaryRow(rect, scale, alpha * localOpacity, previewing);
            var interactionRect = infoRow.height > 0f
                ? Rect.MinMaxRect(Mathf.Min(rect.xMin, infoRow.xMin), rect.yMin, Mathf.Max(rect.xMax, infoRow.xMax), infoRow.yMax)
                : rect;

            if (editing)
                HandleRaidLocationBannerDrag(interactionRect);
        }

        private static Rect DrawRaidLocationSummaryRow(Rect bannerRect, float scale, float opacity, bool editing)
        {
            var showQuest = Plugin.RaidLocationQuestDisplayEnabled == null || Plugin.RaidLocationQuestDisplayEnabled.Value;
            var showQuestCount = showQuest && (Plugin.RaidLocationQuestCountEnabled == null || Plugin.RaidLocationQuestCountEnabled.Value);
            var showBoss = Plugin.RaidLocationBossDisplayEnabled == null || Plugin.RaidLocationBossDisplayEnabled.Value;
            var showBossCount = showBoss && (Plugin.RaidLocationBossCountEnabled == null || Plugin.RaidLocationBossCountEnabled.Value);

            if (!showQuest && !showBoss)
                return default(Rect);

            var questCount = 0;
            var bossCount = 0;
            if (showQuestCount || showBossCount)
            {
                if (!HudTelemetryRuntime.TryGetRaidLocationBannerSummary(out questCount, out bossCount) && editing)
                {
                    questCount = 3;
                    bossCount = 1;
                }
            }

            questCount = Math.Max(0, questCount);
            bossCount = Math.Max(0, bossCount);

            if (_raidLocationBannerInfoStyle == null)
            {
                _raidLocationBannerInfoStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleLeft,
                    fontStyle = FontStyle.Normal,
                    clipping = TextClipping.Clip
                };
            }
            if (_raidLocationBannerFont != null)
                _raidLocationBannerInfoStyle.font = _raidLocationBannerFont;

            var rowScale = Mathf.Clamp(scale, 0.70f, 2.25f);
            var iconSize = Mathf.Max(12f, 15f * rowScale);
            var fontSize = Mathf.Max(10, Mathf.RoundToInt(13f * rowScale));
            _raidLocationBannerInfoStyle.fontSize = fontSize;

            var questText = showQuestCount ? questCount.ToString(CultureInfo.InvariantCulture) : string.Empty;
            var bossText = showBossCount ? bossCount.ToString(CultureInfo.InvariantCulture) : string.Empty;
            var questTextSize = showQuestCount ? MeasureText(_raidLocationBannerInfoStyle, questText) : Vector2.zero;
            var bossTextSize = showBossCount ? MeasureText(_raidLocationBannerInfoStyle, bossText) : Vector2.zero;
            var iconTextGap = Mathf.Max(3f, 4f * rowScale);
            var itemGap = Mathf.Max(12f, 18f * rowScale);

            var questWidth = showQuest
                ? iconSize + (showQuestCount ? iconTextGap + questTextSize.x : 0f)
                : 0f;

            var bossWidth = showBoss
                ? iconSize + (showBossCount ? iconTextGap + bossTextSize.x : 0f)
                : 0f;

            var width = questWidth + (showQuest && showBoss ? itemGap : 0f) + bossWidth;
            var height = Mathf.Max(iconSize, fontSize + 4f * rowScale);
            var y = bannerRect.yMax + Mathf.Max(1f, 2f * rowScale);
            var row = PixelSnapRaidLocationRect(new Rect(bannerRect.center.x - width * 0.5f, y, width, height));

            var questColor = new Color(.56f, .75f, 1.00f, Mathf.Clamp01(opacity));
            var bossColor = new Color(0.96f, 0.30f, 0.24f, Mathf.Clamp01(opacity));

            var x = row.x;
            if (showQuest)
            {
                var questIconRect = PixelSnapRaidLocationRect(new Rect(
                    x,
                    row.y + (height - iconSize) * 0.5f,
                    iconSize,
                    iconSize));
                DrawQuestIcon(questIconRect, questColor);
                x += iconSize;

                if (showQuestCount)
                {
                    x += iconTextGap;
                    DrawRaidLocationCrispLabel(
                        new Rect(x, row.y, questTextSize.x + 4f, height),
                        questText,
                        _raidLocationBannerInfoStyle,
                        questColor);
                    x += questTextSize.x;
                }
            }

            if (showQuest && showBoss)
                x += itemGap;

            if (showBoss)
            {
                var bossIconRect = PixelSnapRaidLocationRect(new Rect(
                    x,
                    row.y + (height - iconSize) * 0.5f,
                    iconSize,
                    iconSize));
                var bossStar = BossIconResolver.GetBossIcon(ImpactBoss.Generic);
                DrawTintedIcon(bossIconRect, bossStar, bossColor);
                x += iconSize;

                if (showBossCount)
                {
                    x += iconTextGap;
                    DrawRaidLocationCrispLabel(
                        new Rect(x, row.y, bossTextSize.x + 4f, height),
                        bossText,
                        _raidLocationBannerInfoStyle,
                        bossColor);
                }
            }

            return row;
        }

        private static Rect PixelSnapRaidLocationRect(Rect rect)
        {
            return new Rect(
                Mathf.Round(rect.x),
                Mathf.Round(rect.y),
                Mathf.Max(1f, Mathf.Round(rect.width)),
                Mathf.Max(1f, Mathf.Round(rect.height)));
        }

        private static void DrawRaidLocationCrispLabel(Rect rect, string text, GUIStyle style, Color color)
        {
            if (style == null || string.IsNullOrEmpty(text))
                return;

            rect = PixelSnapRaidLocationRect(rect);
            var previousTextColor = style.normal.textColor;
            try
            {
                if (IsHudTextOutlineEnabled())
                {
                    var t = Mathf.Max(1f, Mathf.Round(GetHudTextOutlineThickness()));
                    style.normal.textColor = GetHudTextOutlineColor(color.a);
                    GUI.Label(new Rect(rect.x - t, rect.y, rect.width, rect.height), text, style);
                    GUI.Label(new Rect(rect.x + t, rect.y, rect.width, rect.height), text, style);
                    GUI.Label(new Rect(rect.x, rect.y - t, rect.width, rect.height), text, style);
                    GUI.Label(new Rect(rect.x, rect.y + t, rect.width, rect.height), text, style);
                }
                else
                {
                    style.normal.textColor = new Color(0f, 0f, 0f, Mathf.Clamp01(color.a * 0.64f));
                    GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text, style);
                }

                style.normal.textColor = color;
                GUI.Label(rect, text, style);
            }
            finally
            {
                style.normal.textColor = previousTextColor;
            }
        }

        private static void EnsureRaidLocationBannerTacticalFont()
        {
            if (_raidLocationBannerFontResolved)
                return;

            _raidLocationBannerFontResolved = true;
            try
            {
                var installed = Font.GetOSInstalledFontNames();
                if (installed == null || installed.Length == 0)
                    return;

                var preferred = new[]
                {
                    "Bahnschrift SemiCondensed",
                    "Bahnschrift",
                    "DIN Alternate",
                    "Roboto Condensed",
                    "Arial Narrow",
                    "Segoe UI Semibold",
                    "Segoe UI Variable",
                    "Segoe UI",
                    "Segoe UI Symbol",
                    "Segoe UI Emoji",
                    "Yu Gothic UI",
                    "Meiryo UI",
                    "Malgun Gothic",
                    "Microsoft YaHei UI",
                    "Microsoft JhengHei UI",
                    "Noto Sans",
                    "Arial"
                };

                var resolved = new List<string>(preferred.Length);
                for (var p = 0; p < preferred.Length; p++)
                {
                    for (var i = 0; i < installed.Length; i++)
                    {
                        if (!string.Equals(installed[i], preferred[p], StringComparison.OrdinalIgnoreCase))
                            continue;
                        resolved.Add(installed[i]);
                        break;
                    }
                }

                if (resolved.Count == 0)
                    return;

                _raidLocationBannerFont = resolved.Count == 1
                    ? Font.CreateDynamicFontFromOSFont(resolved[0], 32)
                    : Font.CreateDynamicFontFromOSFont(resolved.ToArray(), 32);
                if (_raidLocationBannerFont != null)
                {
                    _raidLocationBannerFont.hideFlags = HideFlags.HideAndDontSave;
                    if (_raidLocationBannerStyle != null)
                        _raidLocationBannerStyle.font = _raidLocationBannerFont;
                }
            }
            catch (Exception ex)
            {
                _raidLocationBannerFont = null;
                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Debug("Raid location banner font creation failed: " + ex.GetType().Name + ": " + ex.Message);
            }
        }

        private static string FormatRaidLocationBannerText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            try
            {
                var languageCode = LocalizationManager.ActiveLanguageCode;
                if (!string.IsNullOrWhiteSpace(languageCode))
                    return CultureInfo.GetCultureInfo(languageCode).TextInfo.ToUpper(text);
            }
            catch { }

            return text.ToUpperInvariant();
        }

        internal static void ReleaseRaidLocationBannerResources()
        {
            if (_raidLocationBannerFont != null)
            {
                try { UnityEngine.Object.Destroy(_raidLocationBannerFont); } catch { }
                _raidLocationBannerFont = null;
            }
            if (_raidLocationBannerStyle != null)
                _raidLocationBannerStyle.font = null;
            if (_raidLocationBannerInfoStyle != null)
                _raidLocationBannerInfoStyle.font = null;
            _raidLocationBannerStyle = null;
            _raidLocationBannerInfoStyle = null;
            _raidLocationBannerFontResolved = false;
        }

        private static string ResolveRaidLocationDisplayName(string mapKey, string sceneName)
        {
            switch ((mapKey ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "factory": return LocalizationManager.GetUiText("raid_location.factory", "Factory");
                case "customs": return LocalizationManager.GetUiText("raid_location.customs", "Customs");
                case "woods": return LocalizationManager.GetUiText("raid_location.woods", "Woods");
                case "lighthouse": return LocalizationManager.GetUiText("raid_location.lighthouse", "Lighthouse");
                case "shoreline": return LocalizationManager.GetUiText("raid_location.shoreline", "Shoreline");
                case "reserve": return LocalizationManager.GetUiText("raid_location.reserve", "Reserve");
                case "interchange": return LocalizationManager.GetUiText("raid_location.interchange", "Interchange");
                case "laboratory": return LocalizationManager.GetUiText("raid_location.laboratory", "The Lab");
                case "streets": return LocalizationManager.GetUiText("raid_location.streets", "Streets of Tarkov");
                case "groundzero": return LocalizationManager.GetUiText("raid_location.groundzero", "Ground Zero");
                case "labyrinth": return LocalizationManager.GetUiText("raid_location.labyrinth", "Labyrinth");
                case "terminal": return LocalizationManager.GetUiText("raid_location.terminal", "Terminal");
                case "icebreaker": return LocalizationManager.GetUiText("raid_location.icebreaker", "Icebreaker");
            }

            if (string.IsNullOrWhiteSpace(sceneName))
                return string.Empty;

            return sceneName.Trim().Replace('_', ' ').Replace('-', ' ');
        }
    }
}
