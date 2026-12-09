using ColorCoreLib.Models;
using ThemeCoreLib.Enums;

namespace ThemeCoreLib.Models;

/// <summary>
/// Immutable configuration for one independently configurable visual effect.
/// </summary>
public sealed record ThemeEffectSettings
{
    public ThemeEffectKind Kind { get; init; }
    public ThemeEffectTarget Target { get; init; } = ThemeEffectTarget.Background;
    public bool IsEnabled { get; init; }
    public float Density { get; init; } = 1f;
    public float Speed { get; init; } = 1f;
    public float Opacity { get; init; } = 0.35f;
    public float Scale { get; init; } = 1f;
    public float Intensity { get; init; } = 1f;
    public float Softness { get; init; } = 0.5f;
    public float BlurRadius { get; init; }
    public int Seed { get; init; } = 17;
    public ColorRgba? Color { get; init; }
    public ColorRgba? SecondaryColor { get; init; }
    public string DisplayName => $"{Kind} · {Target}";

    public ThemeEffectSettings Normalize() => this with
    {
        Density = Math.Clamp(float.IsFinite(Density) ? Density : 1f, 0.05f, 4f),
        Speed = Math.Clamp(float.IsFinite(Speed) ? Speed : 1f, 0f, 4f),
        Opacity = Math.Clamp(float.IsFinite(Opacity) ? Opacity : 0.35f, 0f, 1f),
        Scale = Math.Clamp(float.IsFinite(Scale) ? Scale : 1f, 0.1f, 8f),
        Intensity = Math.Clamp(float.IsFinite(Intensity) ? Intensity : 1f, 0f, 2f),
        Softness = Math.Clamp(float.IsFinite(Softness) ? Softness : 0.5f, 0f, 1f),
        BlurRadius = Math.Clamp(float.IsFinite(BlurRadius) ? BlurRadius : 0f, 0f, 24f)
    };
}