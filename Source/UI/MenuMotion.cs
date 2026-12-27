using System;

namespace Dizzlow.ImpactCue;

internal static class MenuMotion
{
    internal static float Ease(float t)
    {
        float s = 1 - Math.Clamp(t, 0, 1);
        return 1 - s * s * s;
    }
}
