using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static Rect _hudEditorGuideBounds;
        private static bool _hudEditorGuideBoundsValid;

        private static void BeginHudEditorGuideFrame(bool editing)
        {
            _hudEditorGuideBoundsValid = false;
            if (!editing)
                _hudEditorGuideBounds = default(Rect);
        }

        private static void TrackHudEditorGuideBounds(DragTarget target, Rect bounds)
        {
            if (_dragTarget != target || bounds.width <= 0f || bounds.height <= 0f)
                return;

            _hudEditorGuideBounds = bounds;
            _hudEditorGuideBoundsValid = true;
        }

        private static void DrawHudEditorReferenceGuides()
        {
            var e = Event.current;
            if (e == null || e.type != EventType.Repaint)
                return;

            var scale = Mathf.Max(0.70f, GetScreenScale());

            if (Plugin.HudEditorGrid != null && Plugin.HudEditorGrid.Value)
                DrawHudEditorGrid(scale);

            if (Plugin.HudEditorCenterCrosshair != null && Plugin.HudEditorCenterCrosshair.Value)
                DrawHudEditorCenterCrosshair(scale);

            if (Plugin.HudEditorGuideLines != null && Plugin.HudEditorGuideLines.Value &&
                _dragTarget != DragTarget.None && _hudEditorGuideBoundsValid)
                DrawHudEditorActiveGuides(scale, _hudEditorGuideBounds);
        }

        private static void DrawHudEditorGrid(float scale)
        {
            var spacing = Plugin.HudEditorGridSpacing != null ? Plugin.HudEditorGridSpacing.Value : 64f;
            spacing = Mathf.Clamp(spacing, 24f, 256f) * scale;
            if (spacing < 1f)
                return;

            var centerX = Screen.width * 0.5f;
            var centerY = Screen.height * 0.5f;
            var thickness = Mathf.Max(1f, scale * 0.75f);
            var color = new Color(1f, 1f, 1f, 0.075f);

            for (var x = centerX + spacing; x < Screen.width; x += spacing)
                DrawSolid(new Rect(Mathf.Round(x), 0f, thickness, Screen.height), color);
            for (var x = centerX - spacing; x > 0f; x -= spacing)
                DrawSolid(new Rect(Mathf.Round(x), 0f, thickness, Screen.height), color);
            for (var y = centerY + spacing; y < Screen.height; y += spacing)
                DrawSolid(new Rect(0f, Mathf.Round(y), Screen.width, thickness), color);
            for (var y = centerY - spacing; y > 0f; y -= spacing)
                DrawSolid(new Rect(0f, Mathf.Round(y), Screen.width, thickness), color);
        }

        private static void DrawHudEditorCenterCrosshair(float scale)
        {
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var arm = 18f * scale;
            var gap = 4f * scale;
            var thickness = Mathf.Max(1f, scale);
            var color = new Color(1f, 0.48f, 0.12f, 0.78f);
            var half = thickness * 0.5f;

            DrawSolid(new Rect(center.x - arm, center.y - half, arm - gap, thickness), color);
            DrawSolid(new Rect(center.x + gap, center.y - half, arm - gap, thickness), color);
            DrawSolid(new Rect(center.x - half, center.y - arm, thickness, arm - gap), color);
            DrawSolid(new Rect(center.x - half, center.y + gap, thickness, arm - gap), color);
            DrawSolid(new Rect(center.x - half, center.y - half, thickness, thickness), color);
        }

        private static void DrawHudEditorActiveGuides(float scale, Rect bounds)
        {
            var edgeThickness = Mathf.Max(1f, scale * 0.70f);
            var centerThickness = Mathf.Max(1f, scale);
            var edgeColor = new Color(1f, 1f, 1f, 0.16f);
            var centerColor = new Color(1f, 0.48f, 0.12f, 0.44f);

            DrawHudEditorVerticalGuide(bounds.xMin, edgeThickness, edgeColor);
            DrawHudEditorVerticalGuide(bounds.center.x, centerThickness, centerColor);
            DrawHudEditorVerticalGuide(bounds.xMax, edgeThickness, edgeColor);
            DrawHudEditorHorizontalGuide(bounds.yMin, edgeThickness, edgeColor);
            DrawHudEditorHorizontalGuide(bounds.center.y, centerThickness, centerColor);
            DrawHudEditorHorizontalGuide(bounds.yMax, edgeThickness, edgeColor);

            var marker = 3f * scale;
            DrawSolid(new Rect(bounds.center.x - marker, bounds.center.y - centerThickness * 0.5f,
                marker * 2f, centerThickness), centerColor);
            DrawSolid(new Rect(bounds.center.x - centerThickness * 0.5f, bounds.center.y - marker,
                centerThickness, marker * 2f), centerColor);
        }

        private static void DrawHudEditorVerticalGuide(float x, float thickness, Color color)
        {
            x = Mathf.Clamp(x, 0f, Screen.width);
            DrawSolid(new Rect(Mathf.Round(x - thickness * 0.5f), 0f, thickness, Screen.height), color);
        }

        private static void DrawHudEditorHorizontalGuide(float y, float thickness, Color color)
        {
            y = Mathf.Clamp(y, 0f, Screen.height);
            DrawSolid(new Rect(0f, Mathf.Round(y - thickness * 0.5f), Screen.width, thickness), color);
        }
    }
}
