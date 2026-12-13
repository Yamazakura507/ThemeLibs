using ColorCoreLib.Models;
using ThemeCoreLib.Enums;

namespace ThemeCoreLib.Models;

/// <summary>
/// Immutable configuration for one independently configurable visual effect.
/// </summary>
public sealed record ThemeEffectSettings
{
    /// <summary>
    /// Gets the kind.
    /// </summary>
    public ThemeEffectKind Kind { get; init; }
    /// <summary>
    /// Gets the target.
    /// </summary>
    public ThemeEffectTarget Target { get; init; } = ThemeEffectTarget.Background;
    /// <summary>
    /// Gets the is enabled.
    /// </summary>
    public bool IsEnabled { get; init; }
    /// <summary>
    /// Gets the density.
    /// </summary>
    public float Density { get; init; } = 1f;
    /// <summary>
    /// Gets the speed.
    /// </summary>
    public float Speed { get; init; } = 1f;
    /// <summary>
    /// Gets the opacity.
    /// </summary>
    public float Opacity { get; init; } = 0.35f;
    /// <summary>
    /// Gets the scale.
    /// </summary>
    public float Scale { get; init; } = 1f;
    /// <summary>
    /// Gets the intensity.
    /// </summary>
    public float Intensity { get; init; } = 1f;
    /// <summary>
    /// Gets the softness.
    /// </summary>
    public float Softness { get; init; } = 0.5f;
    /// <summary>
    /// Gets the blur radius.
    /// </summary>
    public float BlurRadius { get; init; }
    /// <summary>
    /// Gets the seed.
    /// </summary>
    public int Seed { get; init; } = 17;
    /// <summary>
    /// Gets the number of points on a star particle.
    /// </summary>
    public int StarPoints { get; init; } = 5;
    /// <summary>
    /// Gets the inner-to-outer radius ratio of a star particle.
    /// </summary>
    public float StarInnerRadius { get; init; } = 0.42f;
    /// <summary>
    /// Gets the glyph style used by the digital rain effect.
    /// </summary>
    public MatrixRainGlyphMode MatrixRainGlyphMode { get; init; } = MatrixRainGlyphMode.Blocks;
    /// <summary>
    /// Gets the color.
    /// </summary>
    public ColorRgba? Color { get; init; }
    /// <summary>
    /// Gets the secondary color.
    /// </summary>
    public ColorRgba? SecondaryColor { get; init; }
    /// <summary>
    /// Gets a display label combining the effect kind and its target layer.
    /// </summary>
    public string DisplayName => $"{Kind} · {Target}";

    /// <summary>
    /// Returns a normalized settings copy with values constrained to the supported ranges.
    /// </summary>
    public ThemeEffectSettings Normalize() => this with
    {
        Density = Math.Clamp(float.IsFinite(Density) ? Density : 1f, 0.05f, 4f),
        Speed = Math.Clamp(float.IsFinite(Speed) ? Speed : 1f, 0f, 4f),
        Opacity = Math.Clamp(float.IsFinite(Opacity) ? Opacity : 0.35f, 0f, 1f),
        Scale = Math.Clamp(float.IsFinite(Scale) ? Scale : 1f, 0.1f, 8f),
        Intensity = Math.Clamp(float.IsFinite(Intensity) ? Intensity : 1f, 0f, 2f),
        Softness = Math.Clamp(float.IsFinite(Softness) ? Softness : 0.5f, 0f, 1f),
        BlurRadius = Math.Clamp(float.IsFinite(BlurRadius) ? BlurRadius : 0f, 0f, 24f),
        StarPoints = Math.Clamp(StarPoints, 3, 16),
        StarInnerRadius = Math.Clamp(float.IsFinite(StarInnerRadius) ? StarInnerRadius : 0.42f, 0.15f, 0.85f)
    };
}
