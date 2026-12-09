namespace ThemeCoreLib.Models;

public sealed record ThemeInterfaceSettings
{
    public bool CandyEnabled { get; init; }
    public bool GlassEnabled { get; init; }
    public bool DepthEnabled { get; init; }
    public float CandyStrength { get; init; } = 0.45f;
    public float GlassOpacity { get; init; } = 0.72f;
    public float DepthStrength { get; init; } = 0.5f;
    public float CornerRadius { get; init; } = 16f;
    public int ControlVariant { get; init; } = 1;

    public ThemeInterfaceSettings Normalize() => this with
    {
        CandyStrength = Math.Clamp(float.IsFinite(CandyStrength) ? CandyStrength : 0.45f, 0f, 1f),
        GlassOpacity = Math.Clamp(float.IsFinite(GlassOpacity) ? GlassOpacity : 0.72f, 0.2f, 1f),
        DepthStrength = Math.Clamp(float.IsFinite(DepthStrength) ? DepthStrength : 0.5f, 0f, 1f),
        CornerRadius = Math.Clamp(float.IsFinite(CornerRadius) ? CornerRadius : 16f, 6f, 32f),
        ControlVariant = Math.Clamp(ControlVariant, 0, 3)
    };
}
