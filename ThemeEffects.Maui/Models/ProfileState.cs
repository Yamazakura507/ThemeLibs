using ColorCoreLib.Models;
using ThemeCoreLib.Models;

namespace ThemeEffects.Maui.Models
{
    internal sealed record ProfileState(
        ThemeProfile Profile,
        ColorGradient NormalizedGradient,
        ThemeEffectSettings? GradientFlow,
        ThemeEffectSettings? GradientHueCycle,
        ThemeEffectSettings? GradientPulse,
        ThemeEffectSettings? GradientRipple,
        ThemeEffectSettings[] BackgroundEffects,
        LinearGradientPaint[] SampledGradientRows);
}
