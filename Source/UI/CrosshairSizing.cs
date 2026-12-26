using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class CrosshairSizing
    {
        internal const float MinScale = 0.20f;
        internal const float MaxScale = 4.00f;
        internal const float BaseTextureSize1080 = 64f;

        internal static float GetScale()
        {
            return Plugin.CrosshairScale != null
                ? Mathf.Clamp(Plugin.CrosshairScale.Value, MinScale, MaxScale)
                : 1f;
        }

        internal static float GetResolutionScale()
        {
            return Mathf.Clamp(Screen.height / 1080f, 0.50f, 3.00f);
        }

        internal static float GetTextureBoxSize(float resolutionScale, float scale)
        {
            return BaseTextureSize1080 * resolutionScale * scale;
        }

        internal static float GetOutlineOffset(float resolutionScale, float scale)
        {
            return Mathf.Max(1f, 1.35f * resolutionScale * Mathf.Max(0.75f, scale));
        }
    }
}
