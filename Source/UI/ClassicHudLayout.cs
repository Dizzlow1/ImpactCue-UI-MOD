using System;
using UnityEngine;

namespace Dizzlow.ImpactCue;

internal readonly struct ClassicHudLayout
{
    internal readonly Rect Settings, Preview, Elements;
    internal readonly int Columns;
    internal readonly float Height, Row, Heading;
    internal const float Gap = 14f;
    internal const float Inset = 17f;
    internal const float PickerHeight = 36f;
    internal const float PartHeight = 32f;
    internal const float PartStride = PartHeight + 6f;

    internal ClassicHudLayout(float width, float font, int count, float labelWidth)
    {
        width = Math.Max(200f, width);
        Heading = MathF.Ceiling(40f + Math.Max(0f, font - 1f) * 14f);
        Row = MathF.Ceiling(34f + Math.Max(0f, font - 1f) * 16f);
        float left = Math.Max(296f * Math.Max(1f, font), (float)Math.Floor(width * .41f));
        bool stack = width - left - Gap < Math.Max(367f, 335f * font);
        float right = stack ? width : width - left - Gap;
        float x = stack ? 0 : left + Gap;
        float settingsHeight = Heading + PickerHeight + 3 * Row + 2 * (Row + 31f) + 34f;
        Settings = new Rect(0, 0, stack ? width : left, settingsHeight);
        float previewHeight = Heading + MathF.Round(Math.Clamp(right * .31f, 145f, 192f)) + 15f;
        Preview = new Rect(x, stack ? settingsHeight + Gap : 0f, right, previewHeight);
        Columns = right >= 2f * (labelWidth + 51f) + 2f * Inset + 22f ? 2 : 1;
        int rows = (count + Columns - 1) / Columns;
        Elements = new Rect(x, Preview.yMax + Gap, right, Heading + rows * Row + 12f);
        Height = Math.Max(Settings.yMax, Elements.yMax);
    }

    internal Rect Element(int index)
    {
        float w = (Elements.width - Inset * 2f - (Columns - 1) * 22f) / Columns;
        return new Rect(Elements.x + Inset + index % Columns * (w + 22f),
            Elements.y + Heading + index / Columns * Row, w, Row);
    }

    internal static int PartColumns(float width, float labelWidth, float font) =>
        Math.Clamp((int)((width + 6f) / Math.Max(142f * font, labelWidth + 60f)), 1, 4);

    internal static Rect Part(Rect area, int index, int columns)
    {
        var unit = (area.width + 6f) / columns;
        return new Rect(area.x + index % columns * unit, area.y + index / columns * PartStride, unit - 6f, PartHeight);
    }

    private const float TileHeight = 188f;
    private const float GalleryContentHeight = TileHeight * 3 + Gap * 2;

    internal static Rect Gallery(Rect host, float screenWidth, float screenHeight)
    {
        float width = Math.Min(1130f, Math.Min(screenWidth - 24f, Math.Max(790f, host.width - 62f)));
        float height = Math.Min(screenHeight - 24f, width < 760f ? GalleryContentHeight + 84f : Math.Clamp(width * .29f + 28f, 286f, 362f));
        float x = Math.Clamp(host.center.x - width / 2f, 8f, Math.Max(8f, screenWidth - width - 8f));
        float y = Math.Clamp(host.center.y - height / 2f, 8f, Math.Max(8f, screenHeight - height - 8f));
        return new Rect(x, y, width, height);
    }

    internal static float GalleryScrollLimit(Rect box) => box.width < 760f ? Math.Max(0f, GalleryContentHeight - (box.height - 80f)) : 0f;

    internal static Rect Option(Rect box, int i)
    {
        if (box.width < 760f) return new Rect(0f, i * (TileHeight + Gap), box.width - 36f, TileHeight);
        float w = (box.width - 64f) / 3f;
        return new Rect(i * (w + Gap), 0f, w, box.height - 84f);
    }
}
