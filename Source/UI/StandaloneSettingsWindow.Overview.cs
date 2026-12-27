using System;
using System.IO;
using UnityEngine;

namespace Dizzlow.ImpactCue;

internal static partial class StandaloneSettingsWindow
{
    private static MenuAction _nextMenuHit;

    private static string MenuLabel(string en, string ja) => LocalizationManager.ActiveLanguageCode == "ja" ? ja : en;

    private static Texture2D _menuTexture;
    private static bool _menuTextureTried;

    private static Texture2D MenuTexture()
    {
        if (_menuTexture != null || _menuTextureTried) return _menuTexture;
        _menuTextureTried = true;
        try
        {
            using var input = typeof(StandaloneSettingsWindow).Assembly.GetManifestResourceStream("ImpactCue.MenuControls");
            using var data = new MemoryStream();
            input.CopyTo(data);
            var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, true)
            {
                hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp
            };
            if (ImageConversion.LoadImage(atlas, data.ToArray(), true)) _menuTexture = atlas;
            else UnityEngine.Object.Destroy(atlas);
        }
        catch (Exception ex) { Plugin.Log?.LogWarning("Menu icons: " + ex.Message); }
        return _menuTexture;
    }

    private static void MenuGlyph(MenuIcon icon, Rect rect, Color tint)
    {
        if (Event.current.type != EventType.Repaint) return;
        var atlas = MenuTexture();
        if (atlas == null) return;
        var idx = (int)icon;
        var uv = new Rect(idx % 8 / 8f, (4 - idx / 8) / 5f, 1f / 8f, 1f / 5f);
        var old = GUI.color;
        try { GUI.color = tint; GUI.DrawTextureWithTexCoords(rect, atlas, uv, true); }
        finally { GUI.color = old; }
    }

    private static void ApplyMenuAction()
    {
        var action = _nextMenuHit;
        _nextMenuHit = default;
        switch (action)
        {
            case MenuAction.Profiles: ToggleProfiles(); break;
            case MenuAction.Settings: ToggleInterfacePreferences(); break;
            case MenuAction.Close: Close(); break;
            case MenuAction.Preview:
                CommitActiveNumericEdit();
                GUI.FocusControl(null);
                Previewing = true;
                break;
            case MenuAction.HudEdit:
                if (Plugin.HudPositionEditMode == null) break;
                CommitActiveNumericEdit();
                Plugin.HudPositionEditMode.Value = !Plugin.HudPositionEditMode.Value;
                Plugin.SaveConfig();
                if (Plugin.HudPositionEditMode.Value) CloseForHudEdit();
                break;
        }
    }
}
