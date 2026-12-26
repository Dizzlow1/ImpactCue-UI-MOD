using System;
using System.Reflection;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private const string DeveloperProfileResourceName = "ImpactCue.Settings.DeveloperProfile.png";
        private const string MaschineProfileResourceName = "ImpactCue.Settings.DeveloperProfileMaschine.png";
        private const string MaschineModsUrl = "https://sp-mod.com/user/109459/maschine#mods";

        private static Texture2D _developerProfileTexture;
        private static bool _developerProfileLoadAttempted;
        private static Texture2D _maschineProfileTexture;
        private static bool _maschineProfileLoadAttempted;
        private static float _developerBannerLastVisibleAt = -100f;
        private static float _developerBannerSweepStartedAt = -100f;
        private const float DeveloperRoleShimmerDuration = 1.35f;

        private static GUIStyle _developerBannerTitleStyle;
        private static GUIStyle _developerBannerSubtitleStyle;
        private static GUIStyle _developerNameStyle;
        private static GUIStyle _developerRoleStyle;
        private static GUIStyle _developerDescriptionStyle;
        private static readonly RectOffset DeveloperZeroRectOffset = new RectOffset(0, 0, 0, 0);

        private static void DrawDeveloperPage(float width)
        {
            width = Mathf.Max(320f, width);
            EnsureDeveloperTextStyles();

            var currentEvent = Event.current;
            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                var now = Time.unscaledTime;
                if (now - _developerBannerLastVisibleAt > 0.45f)
                    _developerBannerSweepStartedAt = now;
                _developerBannerLastVisibleAt = now;
            }

            DrawDeveloperBanner(width);
            GUILayout.Space(12f);

            DrawDeveloperIdentityCard(
                width,
                "Dizzlow",
                LocalizationManager.GetUiText("developer.creator_role", "Creator & Developer"),
                LocalizationManager.GetUiText("developer.creator_desc", "Creates and maintains ImpactCue-UI-MOD"),
                GetDeveloperProfileTexture());

            GUILayout.Space(10f);

            DrawDeveloperIdentityCard(
                width,
                "maschine",
                LocalizationManager.GetUiText("developer.contributor_role", "Development Contributor"),
                LocalizationManager.GetUiText("developer.contributor_desc", "Original author of the armor-condition HUD. Shared the core idea and repository behind ImpactCue's Armor HUD. Check out his other great SPT mods too."),
                GetMaschineProfileTexture(),
                MaschineModsUrl);
        }

        private static void DrawDeveloperBanner(float width)
        {
            const float bannerHeight = 88f;
            var rect = GUILayoutUtility.GetRect(
                Mathf.Max(280f, width - 8f),
                bannerHeight,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(bannerHeight));

            var accent = GetInterfaceAccentColor();
            var fill = Color.Lerp(SettingsUiTheme.Colors.CardSurface, SettingsUiTheme.Colors.SelectedSurface, 0.18f);
            DrawRoundedPanelApprox(
                rect,
                fill,
                SettingsUiTheme.Colors.BorderSubtle,
                SettingsUiTheme.Metrics.RadiusCard);

            DrawDeveloperBannerSweep(rect, accent);

            const float logoSize = 52f;
            var logoRect = new Rect(
                rect.x + 18f,
                rect.y + (rect.height - logoSize) * 0.5f,
                logoSize,
                logoSize);

            DrawRoundedPanelApprox(
                logoRect,
                new Color(0.085f, 0.10f, 0.13f, 0.99f),
                new Color(1f, 1f, 1f, 0.075f),
                logoRect.width * 0.5f);

            var logo = GetDeveloperShortcutTexture();
            if (logo != null)
            {
                var previous = GUI.color;
                try
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(
                        new Rect(logoRect.x + 4f, logoRect.y + 4f, logoRect.width - 8f, logoRect.height - 8f),
                        logo,
                        ScaleMode.ScaleToFit,
                        true);
                }
                finally
                {
                    GUI.color = previous;
                }
            }

            var textX = logoRect.xMax + 16f;
            var textWidth = Mathf.Max(120f, rect.xMax - 20f - textX);

            var titleStyle = _developerBannerTitleStyle;
            var titleHeight = Mathf.Max(20f, Mathf.Ceil(titleStyle.lineHeight) + 2f);
            var textY = Mathf.Round(rect.center.y - titleHeight * 0.5f);

            GUI.Label(
                new Rect(textX, textY, textWidth, titleHeight),
                LocalizationManager.GetUiText("developer.title", "DEVELOPER AND SUPPORTER"),
                titleStyle);
        }

        private static void DrawDeveloperBannerSweep(Rect rect, Color accent)
        {
            const float duration = 0.90f;
            var elapsed = Time.unscaledTime - _developerBannerSweepStartedAt;
            if (elapsed < 0f || elapsed >= duration)
                return;

            var t = Mathf.Clamp01(elapsed / duration);
            var eased = t * t * (3f - 2f * t);
            var localWidth = rect.width;
            var sweepWidth = Mathf.Clamp(localWidth * 0.20f, 88f, 170f);
            var centerX = Mathf.Lerp(-sweepWidth, localWidth + sweepWidth, eased);

            GUI.BeginGroup(rect);
            try
            {
                for (var i = -3; i <= 3; i++)
                {
                    var normalized = 1f - Mathf.Abs(i) / 4f;
                    var stripWidth = sweepWidth / 7f;
                    var x = centerX + i * stripWidth - stripWidth * 0.5f;
                    var alpha = 0.008f + 0.022f * normalized;
                    var tint = Color.Lerp(Color.white, accent, 0.08f);
                    DrawSolidRect(new Rect(x, 1f, stripWidth + 1f, rect.height - 2f), new Color(tint.r, tint.g, tint.b, alpha));
                }
            }
            finally
            {
                GUI.EndGroup();
            }
        }


        private static void DrawDeveloperIdentityCard(float width, string name, string role, string description, Texture2D texture, string linkUrl = null)
        {
            const float avatarSize = 64f;
            const float gap = 18f;

            var nameStyle = _developerNameStyle;
            var roleStyle = _developerRoleStyle;
            var descriptionStyle = _developerDescriptionStyle;

            var estimatedWidth = Mathf.Max(280f, width - 8f);
            var estimatedTextWidth = Mathf.Max(90f, estimatedWidth - 18f - avatarSize - gap - 18f);

            var nameHeight = Mathf.Max(18f, Mathf.Ceil(nameStyle.lineHeight) + 2f);
            var roleHeight = Mathf.Max(20f, Mathf.Ceil(roleStyle.lineHeight) + 6f);
            MeasureGuiContent.text = description ?? string.Empty;
            MeasureGuiContent.image = null;
            MeasureGuiContent.tooltip = null;
            var descriptionHeight = Mathf.Max(
                Mathf.Ceil(descriptionStyle.lineHeight) + 3f,
                descriptionStyle.CalcHeight(MeasureGuiContent, estimatedTextWidth));

            const float nameToRoleGap = 5f;
            const float roleToDescriptionGap = 6f;
            var blockHeight = nameHeight + nameToRoleGap + roleHeight + roleToDescriptionGap + descriptionHeight;
            var cardHeight = Mathf.Max(116f, blockHeight + 30f);

            var rect = GUILayoutUtility.GetRect(
                estimatedWidth,
                cardHeight,
                GUILayout.ExpandWidth(true),
                GUILayout.Height(cardHeight));

            DrawRoundedPanelApprox(
                rect,
                SettingsUiTheme.Colors.CardSurface,
                SettingsUiTheme.Colors.BorderSubtle,
                SettingsUiTheme.Metrics.RadiusCard);

            var avatarRect = new Rect(
                rect.x + 18f,
                Mathf.Round(rect.center.y - avatarSize * 0.5f),
                avatarSize,
                avatarSize);

            DrawRoundedPanelApprox(
                avatarRect,
                new Color(0.085f, 0.105f, 0.135f, 0.99f),
                new Color(1f, 1f, 1f, 0.075f),
                avatarSize * 0.5f);

            if (texture != null)
            {
                var iconRect = new Rect(
                    avatarRect.x + 3f,
                    avatarRect.y + 3f,
                    avatarRect.width - 6f,
                    avatarRect.height - 6f);

                var previous = GUI.color;
                try
                {
                    GUI.color = Color.white;
                    GUI.DrawTexture(iconRect, texture, ScaleMode.ScaleToFit, true);
                }
                finally
                {
                    GUI.color = previous;
                }
            }

            var textX = avatarRect.xMax + gap;
            var textWidth = Mathf.Max(90f, rect.xMax - 18f - textX);
            descriptionHeight = Mathf.Max(
                Mathf.Ceil(descriptionStyle.lineHeight) + 3f,
                descriptionStyle.CalcHeight(MeasureGuiContent, textWidth));
            blockHeight = nameHeight + nameToRoleGap + roleHeight + roleToDescriptionGap + descriptionHeight;
            var blockY = Mathf.Round(rect.center.y - blockHeight * 0.5f);

            var nameText = name ?? string.Empty;
            var nameRect = new Rect(textX, blockY, textWidth, nameHeight);

            if (!string.IsNullOrEmpty(linkUrl))
            {
                var nameTextWidth = Mathf.Min(textWidth, MeasureGuiTextWidth(nameStyle, nameText));
                var nameClickRect = new Rect(textX, blockY, nameTextWidth + 6f, nameHeight);
                var currentEvent = Event.current;
                var nameHovered = currentEvent != null && nameClickRect.Contains(currentEvent.mousePosition);
                var nameHover = GetAnimatedButtonValue(
                    ButtonHoverAnimations,
                    "developer-link:" + nameText,
                    nameHovered ? 1f : 0f,
                    SettingsUiTheme.Motion.Hover);

                var oldNameColor = nameStyle.normal.textColor;
                try
                {
                    var accent = new Color(0.98f, 0.67f, 0.24f, 1f);
                    var restColor = oldNameColor;

                    if (currentEvent == null || currentEvent.type == EventType.Repaint)
                    {
                        if (nameHover > 0.001f)
                        {
                            var glowAlpha = 0.09f * nameHover;
                            nameStyle.normal.textColor = new Color(accent.r, accent.g, accent.b, glowAlpha);
                            GUI.Label(new Rect(nameRect.x - 1f, nameRect.y, nameRect.width, nameRect.height), nameText, nameStyle);
                            GUI.Label(new Rect(nameRect.x + 1f, nameRect.y, nameRect.width, nameRect.height), nameText, nameStyle);
                            GUI.Label(new Rect(nameRect.x, nameRect.y - 1f, nameRect.width, nameRect.height), nameText, nameStyle);
                            GUI.Label(new Rect(nameRect.x, nameRect.y + 1f, nameRect.width, nameRect.height), nameText, nameStyle);

                            var underlineWidth = Mathf.Max(1f, nameTextWidth * nameHover);
                            DrawSolidRect(
                                new Rect(nameClickRect.x, nameClickRect.yMax - 1f, underlineWidth, 1f),
                                new Color(accent.r, accent.g, accent.b, 0.88f * nameHover));
                        }
                    }

                    nameStyle.normal.textColor = Color.Lerp(restColor, accent, nameHover * 0.90f);
                    GUI.Label(nameRect, nameText, nameStyle);
                }
                finally
                {
                    nameStyle.normal.textColor = oldNameColor;
                }

                if (GUI.Button(nameClickRect, GUIContent.none, GUIStyle.none))
                    Application.OpenURL(linkUrl);
            }
            else
            {
                GUI.Label(nameRect, nameText, nameStyle);
            }

            var roleText = role ?? string.Empty;
            var roleWidth = Mathf.Clamp(
                MeasureGuiTextWidth(roleStyle, roleText) + 4f,
                96f,
                Mathf.Min(230f, textWidth));
            var roleRect = new Rect(
                textX,
                Mathf.Round(blockY + nameHeight + nameToRoleGap),
                roleWidth,
                roleHeight);

            DrawDeveloperRoleText(roleRect, roleText, roleStyle, name);

            var descriptionY = Mathf.Round(roleRect.yMax + roleToDescriptionGap);
            GUI.Label(
                new Rect(textX, descriptionY, textWidth, descriptionHeight),
                description ?? string.Empty,
                descriptionStyle);
        }

        private static void DrawDeveloperRoleText(Rect rect, string text, GUIStyle style, string uniqueSeed)
        {
            if (string.IsNullOrEmpty(text) || style == null)
                return;

            var currentEvent = Event.current;
            if (currentEvent != null && currentEvent.type != EventType.Repaint)
                return;

            var accent = new Color(0.98f, 0.67f, 0.24f, 1f);
            var baseColor = new Color(0.83f, 0.84f, 0.88f, 0.97f);

            var oldColor = style.normal.textColor;
            var oldClip = style.clipping;
            try
            {
                style.clipping = TextClipping.Overflow;

                style.normal.textColor = new Color(accent.r, accent.g, accent.b, 0.11f);
                GUI.Label(new Rect(rect.x - 1f, rect.y, rect.width, rect.height), text, style);
                GUI.Label(new Rect(rect.x + 1f, rect.y, rect.width, rect.height), text, style);
                GUI.Label(new Rect(rect.x, rect.y - 1f, rect.width, rect.height), text, style);
                GUI.Label(new Rect(rect.x, rect.y + 1f, rect.width, rect.height), text, style);

                style.normal.textColor = baseColor;
                GUI.Label(rect, text, style);

                var seed = string.IsNullOrEmpty(uniqueSeed) ? 0f : Mathf.Abs(uniqueSeed.GetHashCode() % 1000) / 1000f;
                var t = Mathf.Repeat(Time.unscaledTime / DeveloperRoleShimmerDuration + seed, 1f);
                var shimmerWidth = Mathf.Clamp(rect.width * 0.24f, 18f, 42f);
                var x = Mathf.Lerp(-shimmerWidth, rect.width + shimmerWidth, t);
                var clip = new Rect(x - shimmerWidth * 0.5f, 0f, shimmerWidth, rect.height);

                GUI.BeginGroup(rect);
                try
                {
                    GUI.BeginGroup(clip);
                    try
                    {
                        style.normal.textColor = new Color(accent.r, accent.g, accent.b, 0.92f);
                        GUI.Label(new Rect(-clip.x, 0f, rect.width, rect.height), text, style);
                    }
                    finally
                    {
                        GUI.EndGroup();
                    }
                }
                finally
                {
                    GUI.EndGroup();
                }
            }
            finally
            {
                style.normal.textColor = oldColor;
                style.clipping = oldClip;
            }
        }

        private static void EnsureDeveloperTextStyles()
        {
            if (_developerBannerTitleStyle == null)
                _developerBannerTitleStyle = CreateDeveloperTextStyle(_settingNameStyle, TextAnchor.MiddleLeft, false);
            if (_developerBannerSubtitleStyle == null)
                _developerBannerSubtitleStyle = CreateDeveloperTextStyle(_sectionCaptionStyle ?? _smallStyle, TextAnchor.MiddleLeft, false);
            if (_developerNameStyle == null)
                _developerNameStyle = CreateDeveloperTextStyle(_settingNameStyle, TextAnchor.MiddleLeft, false);
            if (_developerRoleStyle == null)
                _developerRoleStyle = CreateDeveloperTextStyle(_smallStyle ?? _descriptionStyle, TextAnchor.MiddleCenter, false);
            if (_developerDescriptionStyle == null)
                _developerDescriptionStyle = CreateDeveloperTextStyle(_descriptionStyle, TextAnchor.MiddleLeft, true);

            SyncDeveloperTextStyle(_developerBannerTitleStyle, _settingNameStyle, TextAnchor.MiddleLeft, false);
            SyncDeveloperTextStyle(_developerBannerSubtitleStyle, _sectionCaptionStyle ?? _smallStyle, TextAnchor.MiddleLeft, false);
            SyncDeveloperTextStyle(_developerNameStyle, _settingNameStyle, TextAnchor.MiddleLeft, false);
            SyncDeveloperTextStyle(_developerRoleStyle, _smallStyle ?? _descriptionStyle, TextAnchor.MiddleCenter, false);
            SyncDeveloperTextStyle(_developerDescriptionStyle, _descriptionStyle, TextAnchor.MiddleLeft, true);

            _developerBannerSubtitleStyle.normal.textColor = new Color(0.70f, 0.74f, 0.80f, 0.84f);
        }

        private static GUIStyle CreateDeveloperTextStyle(GUIStyle source, TextAnchor alignment, bool wordWrap)
        {
            var style = new GUIStyle(source ?? GUI.skin.label);
            SyncDeveloperTextStyle(style, source ?? GUI.skin.label, alignment, wordWrap);
            return style;
        }

        private static void SyncDeveloperTextStyle(GUIStyle target, GUIStyle source, TextAnchor alignment, bool wordWrap)
        {
            if (target == null || source == null)
                return;

            target.font = source.font;
            target.fontSize = source.fontSize;
            target.fontStyle = source.fontStyle;
            target.alignment = alignment;
            target.wordWrap = wordWrap;
            target.clipping = wordWrap ? TextClipping.Clip : TextClipping.Overflow;
            target.padding = DeveloperZeroRectOffset;
            target.margin = DeveloperZeroRectOffset;
            target.contentOffset = Vector2.zero;
            target.fixedWidth = 0f;
            target.fixedHeight = 0f;
            target.normal.textColor = source.normal.textColor;
        }

        private static Texture2D GetDeveloperProfileTexture()
        {
            if (_developerProfileTexture != null)
                return _developerProfileTexture;
            if (_developerProfileLoadAttempted)
                return null;

            _developerProfileLoadAttempted = true;
            _developerProfileTexture = LoadDeveloperProfileTexture(DeveloperProfileResourceName, "ImpactCue Developer Profile");
            return _developerProfileTexture;
        }

        private static Texture2D GetMaschineProfileTexture()
        {
            if (_maschineProfileTexture != null)
                return _maschineProfileTexture;
            if (_maschineProfileLoadAttempted)
                return null;

            _maschineProfileLoadAttempted = true;
            _maschineProfileTexture = LoadDeveloperProfileTexture(MaschineProfileResourceName, "ImpactCue Maschine Profile");
            return _maschineProfileTexture;
        }

        private static Texture2D LoadDeveloperProfileTexture(string resourceName, string textureName)
        {
            Texture2D texture = null;
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                using (var stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null || !stream.CanRead || stream.Length <= 0 || stream.Length > 2 * 1024 * 1024 || stream.Length > int.MaxValue)
                        return null;

                    var bytes = new byte[(int)stream.Length];
                    var offset = 0;
                    while (offset < bytes.Length)
                    {
                        var read = stream.Read(bytes, offset, bytes.Length - offset);
                        if (read <= 0)
                            return null;
                        offset += read;
                    }

                    texture = new Texture2D(2, 2, TextureFormat.RGBA32, true, false)
                    {
                        name = textureName,
                        filterMode = FilterMode.Trilinear,
                        wrapMode = TextureWrapMode.Clamp,
                        anisoLevel = 0,
                        hideFlags = HideFlags.HideAndDontSave
                    };

                    if (!ImageConversion.LoadImage(texture, (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)bytes, false))
                    {
                        UnityEngine.Object.Destroy(texture);
                        return null;
                    }

                    texture.Apply(true, true);
                }

                return texture;
            }
            catch (Exception ex)
            {
                if (texture != null)
                {
                    try { UnityEngine.Object.Destroy(texture); } catch { }
                }
                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Debug("Developer profile icon load failed: " + ex.GetType().Name + ": " + ex.Message);
                return null;
            }
        }

        private static void ReleaseDeveloperProfileTexture()
        {
            if (_developerProfileTexture != null)
            {
                try { UnityEngine.Object.Destroy(_developerProfileTexture); } catch { }
            }
            if (_maschineProfileTexture != null)
            {
                try { UnityEngine.Object.Destroy(_maschineProfileTexture); } catch { }
            }

            _developerProfileTexture = null;
            _developerProfileLoadAttempted = false;
            _maschineProfileTexture = null;
            _maschineProfileLoadAttempted = false;
            _developerBannerLastVisibleAt = -100f;
            _developerBannerSweepStartedAt = -100f;
        }
    }
}
