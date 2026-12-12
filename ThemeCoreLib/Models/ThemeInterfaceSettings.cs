namespace ThemeCoreLib.Models;

/// <summary>
/// Represents theme interface settings data used by the library.
/// </summary>
public sealed record ThemeInterfaceSettings
{
    /// <summary>
    /// Gets the candy enabled.
    /// </summary>
    public bool CandyEnabled { get; init; }
    /// <summary>
    /// Gets the glass enabled.
    /// </summary>
    public bool GlassEnabled { get; init; }
    /// <summary>
    /// Gets the depth enabled.
    /// </summary>
    public bool DepthEnabled { get; init; }
    /// <summary>
    /// Gets the candy strength.
    /// </summary>
    public float CandyStrength { get; init; } = 0.45f;
    /// <summary>
    /// Gets the glass opacity.
    /// </summary>
    public float GlassOpacity { get; init; } = 0.72f;
    /// <summary>
    /// Gets the depth strength.
    /// </summary>
    public float DepthStrength { get; init; } = 0.5f;
    /// <summary>
    /// Gets the corner radius.
    /// </summary>
    public float CornerRadius { get; init; } = 16f;
    /// <summary>
    /// Gets the control variant.
    /// </summary>
    public int ControlVariant { get; init; } = 1;

    /// <summary>
    /// Returns a normalized settings copy with values constrained to the supported ranges.
    /// </summary>
    public ThemeInterfaceSettings Normalize() => this with
    {
        CandyStrength = Math.Clamp(float.IsFinite(CandyStrength) ? CandyStrength : 0.45f, 0f, 1f),
        GlassOpacity = Math.Clamp(float.IsFinite(GlassOpacity) ? GlassOpacity : 0.72f, 0.2f, 1f),
        DepthStrength = Math.Clamp(float.IsFinite(DepthStrength) ? DepthStrength : 0.5f, 0f, 1f),
        CornerRadius = Math.Clamp(float.IsFinite(CornerRadius) ? CornerRadius : 16f, 6f, 32f),
        ControlVariant = Math.Clamp(ControlVariant, 0, 3)
    };
}
