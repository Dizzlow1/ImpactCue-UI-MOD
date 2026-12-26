using UnityEngine;

namespace Dizzlow.ImpactCue
{
    internal static class SettingsUiTheme
    {
        internal static class Metrics
        {
            internal const float RadiusSmall = 6f;
            internal const float RadiusMedium = 8f;
            internal const float RadiusLarge = 10f;
            internal const float RadiusControl = 8f;
            internal const float RadiusCard = 10f;

            internal const float SubcategoryTabHeight = 36f;
            internal const float SubcategoryGap = 8f;
            internal const float SubcategoryArrowWidth = 28f;
            internal const float SubcategoryScrollStep = 220f;

            internal const float ToggleWidth = 38f;
            internal const float ToggleHeight = 20f;
            internal const float ToggleKnobSize = 16f;

            internal const float SliderHeight = 34f;
            internal const float NumericFieldHeight = 30f;
            internal const float ControlHeight = 34f;
            internal const float SettingRowGap = 6f;
        }

        internal static class Motion
        {
            internal const float Hover = 9f;
            internal const float HoverFast = 10f;
            internal const float Selection = 7f;
            internal const float NavigationSelection = 6.5f;
            internal const float Press = 8.5f;
            internal const float Toggle = 14f;
            internal const float InlinePreview = 9f;
            internal const float SubcategoryScroll = 1200f;
        }

        internal static class Colors
        {
            internal static readonly Color Surface = new Color(0.058f, 0.072f, 0.094f, 0.975f);
            internal static readonly Color SurfaceHover = new Color(0.095f, 0.118f, 0.147f, 0.99f);
            internal static readonly Color SurfacePressed = new Color(0.031f, 0.040f, 0.055f, 1f);
            internal static readonly Color SurfaceTexture = new Color(0.082f, 0.101f, 0.129f, 0.985f);
            internal static readonly Color SurfaceHoverTexture = new Color(0.108f, 0.133f, 0.169f, 0.99f);
            internal static readonly Color SurfaceActiveTexture = new Color(0.141f, 0.118f, 0.091f, 1f);
            internal static readonly Color TextFieldSurface = new Color(0.070f, 0.090f, 0.116f, 0.995f);
            internal static readonly Color WindowSurface = new Color(0.034f, 0.038f, 0.045f, 0.985f);
            internal static readonly Color SidebarSurface = new Color(0.040f, 0.045f, 0.053f, 0.985f);
            internal static readonly Color ContentSurface = new Color(0.037f, 0.041f, 0.049f, 0.82f);
            internal static readonly Color CardSurface = new Color(0.052f, 0.058f, 0.068f, 0.96f);
            internal static readonly Color CardSurfaceHover = new Color(0.060f, 0.067f, 0.079f, 0.98f);
            internal static readonly Color ControlSurface = new Color(0.097f, 0.118f, 0.147f, 0.995f);
            internal static readonly Color ControlSurfaceHover = new Color(0.124f, 0.149f, 0.184f, 1f);
            internal static readonly Color ControlFocusTint = new Color(0.83f, 0.60f, 0.33f, 0.88f);
            internal static readonly Color ControlTopHighlight = new Color(0.87f, 0.91f, 0.96f, 0.12f);
            internal static readonly Color PopupSelectedSurface = new Color(0.19f, 0.145f, 0.089f, 0.67f);
            internal static readonly Color PopupHoverSurface = new Color(0.18f, 0.215f, 0.245f, 0.40f);
            internal static readonly Color SelectedSurface = new Color(0.126f, 0.109f, 0.086f, 0.99f);
            internal static readonly Color BorderSubtle = new Color(0.67f, 0.74f, 0.81f, 0.105f);
            internal static readonly Color BorderHover = new Color(0.74f, 0.82f, 0.90f, 0.215f);
            internal static readonly Color PopupSurface = new Color(0.032f, 0.042f, 0.057f, 0.995f);
            internal static readonly Color SearchSurface = new Color(0.076f, 0.092f, 0.118f, 0.99f);

            internal static readonly Color PrimarySurface = new Color(0.047f, 0.054f, 0.065f, 0.965f);
            internal static readonly Color PrimarySurfaceHover = new Color(0.060f, 0.069f, 0.082f, 0.99f);
            internal static readonly Color PreviewSurface = new Color(0.047f, 0.057f, 0.070f, 0.965f);
            internal static readonly Color PreviewSurfaceHover = new Color(0.058f, 0.070f, 0.085f, 0.99f);
            internal static readonly Color StopSurface = new Color(0.12f, 0.095f, 0.085f, 0.96f);
            internal static readonly Color StopSurfaceHover = new Color(0.20f, 0.115f, 0.09f, 0.99f);
            internal static readonly Color StopAccent = new Color(1f, 0.43f, 0.22f, 1f);
            internal static readonly Color DangerSurface = new Color(0.14f, 0.07f, 0.075f, 0.96f);
            internal static readonly Color DangerSurfaceHover = new Color(0.25f, 0.085f, 0.085f, 0.99f);
            internal static readonly Color DangerAccent = new Color(0.96f, 0.28f, 0.24f, 1f);
            internal static readonly Color ActiveSurface = new Color(0.044f, 0.051f, 0.062f, 0.99f);
            internal static readonly Color ActiveSurfaceHover = new Color(0.058f, 0.066f, 0.078f, 1f);

            internal static readonly Color InlinePreviewSurface = new Color(0.051f, 0.062f, 0.077f, 0.965f);
            internal static readonly Color InlinePreviewSurfaceHover = new Color(0.079f, 0.105f, 0.132f, 0.99f);
            internal static readonly Color InlinePreviewActive = new Color(0.20f, 0.125f, 0.045f, 0.98f);
            internal static readonly Color InlinePreviewActiveHover = new Color(0.31f, 0.18f, 0.045f, 1f);

            internal static readonly Color TabSelected = new Color(0.029f, 0.028f, 0.027f, 0.965f);
            internal static readonly Color TabSelectedHover = new Color(0.043f, 0.040f, 0.036f, 0.99f);
            internal static readonly Color TabTextIdle = new Color(0.63f, 0.68f, 0.74f, 0.96f);
            internal static readonly Color TabTextHover = new Color(0.85f, 0.88f, 0.91f, 1f);
            internal static readonly Color TabTextSelected = new Color(0.94f, 0.93f, 0.91f, 1f);

            internal static readonly Color TextPrimary = new Color(0.926f, 0.941f, 0.949f, 1f);
            internal static readonly Color TextSecondary = new Color(0.69f, 0.74f, 0.80f, 0.97f);

            internal static readonly Color ToggleOff = new Color(0.115f, 0.137f, 0.165f, 1f);
            internal static readonly Color ToggleKnobOff = new Color(0.76f, 0.78f, 0.82f, 1f);
            internal static readonly Color ToggleKnobOn = new Color(1f, 0.98f, 0.94f, 1f);

            internal static readonly Color SliderTrack = new Color(0.152f, 0.181f, 0.217f, 1f);
            internal static readonly Color SliderThumb = new Color(0.98f, 0.985f, 1f, 1f);

            internal static readonly Color Separator = new Color(0.66f, 0.75f, 0.84f, 0.050f);
            internal static readonly Color HoverSurface = new Color(0.77f, 0.83f, 0.91f, 0.050f);
        }
    }
}
