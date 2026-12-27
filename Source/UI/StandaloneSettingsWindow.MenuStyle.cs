using System;
using UnityEngine;

namespace Dizzlow.ImpactCue;

internal static partial class StandaloneSettingsWindow
{
    private static GUISkin _menuSkin;
    private static Texture2D _scrollTrack, _scrollThumb, _scrollHover, _scrollPressed;

    private static void PrepareMenuSkin()
    {
        if (_menuSkin != null) return;
        GUISkin skin = null;
        try
        {
            skin = UnityEngine.Object.Instantiate(GUI.skin);
            skin.hideFlags = HideFlags.HideAndDontSave;
            _scrollTrack = MakeRoundedTex(new Color(.07f, .085f, .11f, .65f), 4);
            _scrollThumb = MakeRoundedTex(new Color(.32f, .37f, .44f, .93f), 4);
            _scrollHover = MakeRoundedTex(new Color(.52f, .62f, .74f, 1f), 4);
            _scrollPressed = MakeRoundedTex(GetInterfaceAccentColor(), 4);
            skin.verticalScrollbar = new GUIStyle
            {
                name = "verticalscrollbar", fixedWidth = 14f, stretchHeight = true,
                border = new RectOffset(5, 5, 6, 6), padding = new RectOffset(2, 2, 2, 2),
                margin = new RectOffset(5, 1, 0, 0),
                normal = { background = _scrollTrack },
                hover = { background = _scrollTrack },
                active = { background = _scrollTrack }
            };
            skin.verticalScrollbarThumb = new GUIStyle
            {
                name = "verticalscrollbarthumb", fixedWidth = 10f, fixedHeight = 0,
                border = new RectOffset(5, 5, 6, 6), padding = new RectOffset(0, 0, 12, 12),
                normal = { background = _scrollThumb },
                hover = { background = _scrollHover },
                active = { background = _scrollPressed }
            };
            skin.verticalScrollbarUpButton = new GUIStyle { name = "verticalscrollbarupbutton" };
            skin.verticalScrollbarDownButton = new GUIStyle { name = "verticalscrollbardownbutton" };
            _menuSkin = skin;
        }
        catch (Exception ex)
        {
            if (skin != null) UnityEngine.Object.Destroy(skin);
            Plugin.Log?.LogWarning("ImpactCue scrollbar fallback: " + ex.Message);
        }
    }

    private static void DrawFittedMenuLabel(Rect area, string label, GUIStyle style)
    {
        if (area.width <= 0 || string.IsNullOrEmpty(label)) return;
        var size = style.fontSize;
        var maximum = Mathf.Max(11, Mathf.FloorToInt((area.height - style.padding.vertical) * .78f));
        var desired = MeasureGuiTextWidth(style, label);
        if (desired <= area.width && size <= maximum)
        {
            GUI.Label(area, label, style);
            return;
        }
        try
        {
            style.fontSize = Mathf.Clamp(Mathf.FloorToInt(size * area.width / Mathf.Max(1f, desired)), 11, Mathf.Min(size, maximum));
            GUI.Label(area, label, style);
        }
        finally { style.fontSize = size; }
    }

    private static void DrawMenuScrollbar(Rect track, float limit)
    {
        _selectionPopupScroll.y = GUI.VerticalScrollbar(track, _selectionPopupScroll.y,
            track.height, 0, limit + track.height, GUI.skin.verticalScrollbar);
    }

    private static void DrawMenuChevron(Rect rect, bool expanded, Color tint)
    {
        var center = rect.center;
        var matrix = GUI.matrix;
        try
        {
            if (expanded) GUIUtility.RotateAroundPivot(180f, center);
            MenuGlyph(MenuIcon.ChevronDown, new Rect(center.x - 8, center.y - 8, 16, 16), tint);
        }
        finally { GUI.matrix = matrix; }
    }
}
