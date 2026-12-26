using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static partial class ImpactGui
    {
        private static readonly GUIContent TextOutlineContent = new GUIContent();

        private static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, color.a * alpha * _frameGlobalOpacity);
        }

        private static void DrawHeadshotMarker(Vector2 center, float size, Color color)
        {
            var thin = Mathf.Max(1f, size * 0.23f);
            DrawSolid(new Rect(center.x - thin * 0.5f, center.y - thin * 0.5f, thin, thin), color);
            DrawSolid(new Rect(center.x - thin * 0.5f, center.y - size, thin, size * 0.52f), color);
            DrawSolid(new Rect(center.x - thin * 0.5f, center.y + size * 0.48f, thin, size * 0.52f), color);
            DrawSolid(new Rect(center.x - size, center.y - thin * 0.5f, size * 0.52f, thin), color);
            DrawSolid(new Rect(center.x + size * 0.48f, center.y - thin * 0.5f, size * 0.52f, thin), color);
        }

        private static bool IsHudTextOutlineEnabled()
        {
            return Plugin.HudTextOutlineEnabled != null && Plugin.HudTextOutlineEnabled.Value;
        }

        private static float GetHudTextOutlineThickness()
        {
            var configured = Plugin.HudTextOutlineThickness != null
                ? Plugin.HudTextOutlineThickness.Value
                : 1f;
            return Mathf.Clamp(configured, 0.5f, 3f) * Mathf.Max(0.72f, GetScreenScale());
        }

        private static Color GetHudTextOutlineColor(float effectiveTextAlpha)
        {
            var configured = Plugin.HudTextOutlineColor != null
                ? Plugin.HudTextOutlineColor.Value
                : new Color(0f, 0f, 0f, 0.90f);
            return new Color(
                configured.r,
                configured.g,
                configured.b,
                Mathf.Clamp01(configured.a * Mathf.Clamp01(effectiveTextAlpha)));
        }

        private static void DrawTextOutline(Rect rect, GUIContent content, GUIStyle style, float effectiveTextAlpha)
        {
            if (!IsHudTextOutlineEnabled() || style == null || content == null || string.IsNullOrEmpty(content.text))
                return;

            var t = GetHudTextOutlineThickness();
            var outlineColor = GetHudTextOutlineColor(effectiveTextAlpha);
            if (outlineColor.a <= 0.001f)
                return;

            var previousTextColor = style.normal.textColor;
            try
            {
                style.normal.textColor = outlineColor;
                GUI.Label(new Rect(rect.x - t, rect.y, rect.width, rect.height), content, style);
                GUI.Label(new Rect(rect.x + t, rect.y, rect.width, rect.height), content, style);
                GUI.Label(new Rect(rect.x, rect.y - t, rect.width, rect.height), content, style);
                GUI.Label(new Rect(rect.x, rect.y + t, rect.width, rect.height), content, style);
                GUI.Label(new Rect(rect.x - t, rect.y - t, rect.width, rect.height), content, style);
                GUI.Label(new Rect(rect.x + t, rect.y - t, rect.width, rect.height), content, style);
                GUI.Label(new Rect(rect.x - t, rect.y + t, rect.width, rect.height), content, style);
                GUI.Label(new Rect(rect.x + t, rect.y + t, rect.width, rect.height), content, style);
            }
            finally
            {
                style.normal.textColor = previousTextColor;
            }
        }

        private static void DrawTextOutline(Rect rect, string text, GUIStyle style, float effectiveTextAlpha)
        {
            if (string.IsNullOrEmpty(text))
                return;
            TextOutlineContent.text = text;
            DrawTextOutline(rect, TextOutlineContent, style, effectiveTextAlpha);
        }

        internal static bool IsHudImageOutlineEnabled()
        {
            return Plugin.HudImageOutlineEnabled != null && Plugin.HudImageOutlineEnabled.Value;
        }

        internal static float GetHudImageOutlineThickness()
        {
            var configured = Plugin.HudImageOutlineThickness != null
                ? Plugin.HudImageOutlineThickness.Value
                : 1f;
            return Mathf.Clamp(configured, 0.5f, 3f) * Mathf.Max(0.72f, GetScreenScale());
        }

        internal static Color GetHudImageOutlineColor(float effectiveImageAlpha)
        {
            var configured = Plugin.HudImageOutlineColor != null
                ? Plugin.HudImageOutlineColor.Value
                : new Color(0f, 0f, 0f, 0.90f);
            return new Color(
                configured.r,
                configured.g,
                configured.b,
                Mathf.Clamp01(configured.a * Mathf.Clamp01(effectiveImageAlpha)));
        }

        private static void DrawHudImageOutlineOffsets(Rect rect, Texture texture, ScaleMode scaleMode, bool alphaBlend, Color outlineColor)
        {
            if (texture == null || outlineColor.a <= 0.001f)
                return;

            var t = GetHudImageOutlineThickness();
            GUI.color = outlineColor;
            GUI.DrawTexture(new Rect(rect.x - t, rect.y, rect.width, rect.height), texture, scaleMode, alphaBlend);
            GUI.DrawTexture(new Rect(rect.x + t, rect.y, rect.width, rect.height), texture, scaleMode, alphaBlend);
            GUI.DrawTexture(new Rect(rect.x, rect.y - t, rect.width, rect.height), texture, scaleMode, alphaBlend);
            GUI.DrawTexture(new Rect(rect.x, rect.y + t, rect.width, rect.height), texture, scaleMode, alphaBlend);
            GUI.DrawTexture(new Rect(rect.x - t, rect.y - t, rect.width, rect.height), texture, scaleMode, alphaBlend);
            GUI.DrawTexture(new Rect(rect.x + t, rect.y - t, rect.width, rect.height), texture, scaleMode, alphaBlend);
            GUI.DrawTexture(new Rect(rect.x - t, rect.y + t, rect.width, rect.height), texture, scaleMode, alphaBlend);
            GUI.DrawTexture(new Rect(rect.x + t, rect.y + t, rect.width, rect.height), texture, scaleMode, alphaBlend);
        }

        private static void DrawHudImageOutlineOffsets(Rect rect, Texture texture, Rect uv, bool alphaBlend, Color outlineColor)
        {
            if (texture == null || outlineColor.a <= 0.001f)
                return;

            var t = GetHudImageOutlineThickness();
            GUI.color = outlineColor;
            GUI.DrawTextureWithTexCoords(new Rect(rect.x - t, rect.y, rect.width, rect.height), texture, uv, alphaBlend);
            GUI.DrawTextureWithTexCoords(new Rect(rect.x + t, rect.y, rect.width, rect.height), texture, uv, alphaBlend);
            GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y - t, rect.width, rect.height), texture, uv, alphaBlend);
            GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y + t, rect.width, rect.height), texture, uv, alphaBlend);
            GUI.DrawTextureWithTexCoords(new Rect(rect.x - t, rect.y - t, rect.width, rect.height), texture, uv, alphaBlend);
            GUI.DrawTextureWithTexCoords(new Rect(rect.x + t, rect.y - t, rect.width, rect.height), texture, uv, alphaBlend);
            GUI.DrawTextureWithTexCoords(new Rect(rect.x - t, rect.y + t, rect.width, rect.height), texture, uv, alphaBlend);
            GUI.DrawTextureWithTexCoords(new Rect(rect.x + t, rect.y + t, rect.width, rect.height), texture, uv, alphaBlend);
        }

        internal static void DrawHudImageWithOutline(Rect rect, Texture texture, ScaleMode scaleMode, bool alphaBlend, Color color, bool applyOutline = true)
        {
            if (texture == null)
                return;

            var previous = GUI.color;
            try
            {
                if (applyOutline && IsHudImageOutlineEnabled())
                    DrawHudImageOutlineOffsets(rect, texture, scaleMode, alphaBlend, GetHudImageOutlineColor(color.a));

                GUI.color = color;
                GUI.DrawTexture(rect, texture, scaleMode, alphaBlend);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        internal static void DrawHudImageWithOutline(Rect rect, Texture texture, Rect uv, bool alphaBlend, Color color, bool applyOutline = true)
        {
            if (texture == null)
                return;

            var previous = GUI.color;
            try
            {
                if (applyOutline && IsHudImageOutlineEnabled())
                    DrawHudImageOutlineOffsets(rect, texture, uv, alphaBlend, GetHudImageOutlineColor(color.a));

                GUI.color = color;
                GUI.DrawTextureWithTexCoords(rect, texture, uv, alphaBlend);
            }
            finally
            {
                GUI.color = previous;
            }
        }

        internal static void DrawHudImageOutlineOnly(Rect rect, Texture texture, ScaleMode scaleMode, bool alphaBlend, float effectiveImageAlpha)
        {
            if (texture == null || !IsHudImageOutlineEnabled())
                return;

            var previous = GUI.color;
            try
            {
                DrawHudImageOutlineOffsets(rect, texture, scaleMode, alphaBlend, GetHudImageOutlineColor(effectiveImageAlpha));
            }
            finally
            {
                GUI.color = previous;
            }
        }

        internal static void DrawLabelWithOutlineOnly(Rect rect, string text, GUIStyle style)
        {
            if (style == null)
            {
                GUI.Label(rect, text ?? string.Empty);
                return;
            }

            var effectiveAlpha = style.normal.textColor.a;
            DrawTextOutline(rect, text ?? string.Empty, style, effectiveAlpha);
            GUI.Label(rect, text ?? string.Empty, style);
        }

        internal static void DrawLabelWithOutlineOnly(Rect rect, GUIContent content, GUIStyle style)
        {
            if (style == null)
            {
                GUI.Label(rect, content ?? GUIContent.none);
                return;
            }

            var effectiveAlpha = style.normal.textColor.a;
            DrawTextOutline(rect, content ?? GUIContent.none, style, effectiveAlpha);
            GUI.Label(rect, content ?? GUIContent.none, style);
        }

        private static void DrawLabelWithShadow(Rect rect, string text, GUIStyle style, Color color, float alpha, float shadowOffset)
        {
            if (style == null)
                return;

            var previousTextColor = style.normal.textColor;
            try
            {
                style.normal.textColor = new Color(0f, 0f, 0f, 0.72f * alpha * _frameGlobalOpacity);
                GUI.Label(new Rect(rect.x + shadowOffset, rect.y + shadowOffset, rect.width, rect.height), text, style);

                DrawTextOutline(rect, text, style, color.a);

                style.normal.textColor = color;
                GUI.Label(rect, text, style);
            }
            finally
            {
                style.normal.textColor = previousTextColor;
            }
        }

        private static void DrawRotatedBar(Vector2 center, float length, float thickness, float angle, Color color)
        {
            var oldMatrix = GUI.matrix;
            try
            {
                GUIUtility.RotateAroundPivot(angle, center);
                DrawSolid(new Rect(center.x - length * 0.5f, center.y - thickness * 0.5f, length, thickness), color);
            }
            finally
            {
                GUI.matrix = oldMatrix;
            }
        }

        private static void DrawOutlineRect(Rect rect, float thickness, Color color)
        {
            var t = Mathf.Max(1f, thickness);
            DrawSolid(new Rect(rect.x, rect.y, rect.width, t), color);
            DrawSolid(new Rect(rect.x, rect.yMax - t, rect.width, t), color);
            DrawSolid(new Rect(rect.x, rect.y, t, rect.height), color);
            DrawSolid(new Rect(rect.xMax - t, rect.y, t, rect.height), color);
        }

        private static void DrawSolid(Rect rect, Color color)
        {
            var previous = GUI.color;
            try
            {
                GUI.color = color;
                GUI.DrawTexture(rect, Texture2D.whiteTexture);
            }
            finally
            {
                GUI.color = previous;
            }
        }
    }
}
