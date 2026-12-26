using System;
using System.Reflection;
using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class StandaloneSettingsWindow
    {
        private static readonly GUIContent DeveloperShortcutContent = new GUIContent(string.Empty, (Texture)null, "Developer");
        private const string DeveloperShortcutResourceName = "ImpactCue.Settings.DeveloperShortcut.png";
        private const string DeveloperShortcutGlintResourceName = "ImpactCue.Settings.DeveloperShortcutGlint.png";
        private static Texture2D _developerShortcutTexture;
        private static bool _developerShortcutLoadAttempted;
        private static Texture2D _developerShortcutGlintTexture;
        private static bool _developerShortcutGlintLoadAttempted;
        private static bool _developerShortcutWasHovered;
        private static float _developerShortcutGlintStartedAt = -100f;
        private static int _developerShortcutGlintDirection = -1;

        private static void DrawDeveloperShortcutOverlay(Rect navigationRect, NavigationDock dock)
        {
            const float buttonSize = 48f;
            const float edgeInset = 12f;

            Rect buttonRect;
            if (dock == NavigationDock.Left || dock == NavigationDock.Right)
            {
                buttonRect = new Rect(
                    navigationRect.x + edgeInset,
                    navigationRect.yMax - edgeInset - buttonSize,
                    buttonSize,
                    buttonSize);
            }
            else
            {
                buttonRect = new Rect(
                    navigationRect.xMax - edgeInset - buttonSize,
                    navigationRect.yMax - edgeInset - buttonSize,
                    buttonSize,
                    buttonSize);
            }

            var currentEvent = Event.current;
            var hovered = currentEvent != null && buttonRect.Contains(currentEvent.mousePosition);

            if (currentEvent == null || currentEvent.type == EventType.Repaint)
            {
                if (hovered && !_developerShortcutWasHovered)
                    TriggerDeveloperShortcutGlint();
                _developerShortcutWasHovered = hovered;

                var visualRect = buttonRect;
                var texture = GetDeveloperShortcutTexture();
                if (texture != null)
                {
                    var previous = GUI.color;
                    try
                    {
                        GUI.color = Color.white;
                        GUI.DrawTexture(visualRect, texture, ScaleMode.ScaleToFit, true);
                        DrawDeveloperShortcutGlint(visualRect);
                    }
                    finally
                    {
                        GUI.color = previous;
                    }
                }
                else
                {
                    DrawRoundedFillApprox(visualRect, new Color(0.12f, 0.14f, 0.17f, 0.98f), visualRect.width * 0.5f);
                    var style = _tabCenteredTextStyle ?? _tabTextStyle;
                    var oldColor = style.normal.textColor;
                    try
                    {
                        style.normal.textColor = Color.white;
                        GUI.Label(visualRect, "</>", style);
                    }
                    finally
                    {
                        style.normal.textColor = oldColor;
                    }
                }
            }

            if (GUI.Button(buttonRect, DeveloperShortcutContent, GUIStyle.none))
                ActivateMajorCategory(SettingsMajorCategoryId.Developer);
        }

        private static void TriggerDeveloperShortcutGlint()
        {
            _developerShortcutGlintDirection = -_developerShortcutGlintDirection;
            _developerShortcutGlintStartedAt = Time.unscaledTime;
        }

        private static void DrawDeveloperShortcutGlint(Rect visualRect)
        {
            const float duration = 0.65f;
            const int frameCount = 24;

            var elapsed = Time.unscaledTime - _developerShortcutGlintStartedAt;
            if (elapsed < 0f || elapsed >= duration)
                return;

            var texture = GetDeveloperShortcutGlintTexture();
            if (texture == null)
                return;

            var t = Mathf.Clamp01(elapsed / duration);
            var frame = Mathf.Clamp(Mathf.FloorToInt(t * frameCount), 0, frameCount - 1);
            if (_developerShortcutGlintDirection < 0)
                frame = frameCount - 1 - frame;

            var uv = new Rect(frame / (float)frameCount, 0f, 1f / frameCount, 1f);
            var accent = GetInterfaceAccentColor();
            var tint = Color.Lerp(Color.white, accent, 0.10f);
            var previous = GUI.color;
            try
            {
                GUI.color = new Color(tint.r, tint.g, tint.b, 0.96f);
                GUI.DrawTextureWithTexCoords(visualRect, texture, uv, true);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        private static Texture2D GetDeveloperShortcutGlintTexture()
        {
            if (_developerShortcutGlintTexture != null)
                return _developerShortcutGlintTexture;
            if (_developerShortcutGlintLoadAttempted)
                return null;

            _developerShortcutGlintLoadAttempted = true;
            Texture2D texture = null;
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                using (var stream = assembly.GetManifestResourceStream(DeveloperShortcutGlintResourceName))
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

                    texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
                    {
                        name = "ImpactCue Developer Shortcut Glint",
                        filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp,
                        anisoLevel = 0,
                        hideFlags = HideFlags.HideAndDontSave
                    };

                    if (!ImageConversion.LoadImage(texture, (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)bytes, true))
                    {
                        UnityEngine.Object.Destroy(texture);
                        return null;
                    }
                }

                _developerShortcutGlintTexture = texture;
                return _developerShortcutGlintTexture;
            }
            catch (Exception ex)
            {
                if (texture != null)
                {
                    try { UnityEngine.Object.Destroy(texture); } catch { }
                }
                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Debug("Developer shortcut glint load failed: " + ex.GetType().Name + ": " + ex.Message);
                return null;
            }
        }

        private static Texture2D GetDeveloperShortcutTexture()
        {
            if (_developerShortcutTexture != null)
                return _developerShortcutTexture;
            if (_developerShortcutLoadAttempted)
                return null;

            _developerShortcutLoadAttempted = true;
            Texture2D texture = null;
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                using (var stream = assembly.GetManifestResourceStream(DeveloperShortcutResourceName))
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

                    texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false)
                    {
                        name = "ImpactCue Developer Shortcut",
                        filterMode = FilterMode.Bilinear,
                        wrapMode = TextureWrapMode.Clamp,
                        anisoLevel = 0,
                        hideFlags = HideFlags.HideAndDontSave
                    };

                    if (!ImageConversion.LoadImage(texture, (Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<byte>)bytes, true))
                    {
                        UnityEngine.Object.Destroy(texture);
                        return null;
                    }
                }

                _developerShortcutTexture = texture;
                return _developerShortcutTexture;
            }
            catch (Exception ex)
            {
                if (texture != null)
                {
                    try { UnityEngine.Object.Destroy(texture); } catch { }
                }
                if (Plugin.IsDebugLoggingEnabled)
                    Plugin.Debug("Developer shortcut icon load failed: " + ex.GetType().Name + ": " + ex.Message);
                return null;
            }
        }

        private static void ReleaseDeveloperShortcutTexture()
        {
            if (_developerShortcutTexture != null)
            {
                try { UnityEngine.Object.Destroy(_developerShortcutTexture); } catch { }
            }
            if (_developerShortcutGlintTexture != null)
            {
                try { UnityEngine.Object.Destroy(_developerShortcutGlintTexture); } catch { }
            }
            _developerShortcutTexture = null;
            _developerShortcutLoadAttempted = false;
            _developerShortcutGlintTexture = null;
            _developerShortcutGlintLoadAttempted = false;
            _developerShortcutWasHovered = false;
            _developerShortcutGlintStartedAt = -100f;
            _developerShortcutGlintDirection = -1;
        }
    }
}
