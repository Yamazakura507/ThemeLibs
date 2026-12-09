using ThemeCoreLib.Enums;

namespace ThemeCoreLib.Models;

/// <summary>
/// Presentation settings for the independent audio visualizer control.
/// </summary>
public sealed record AudioVisualizerSettings
{
    public bool IsEnabled { get; init; } = true;
    public ThemeVisualizerKind Kind { get; init; } = ThemeVisualizerKind.Bars;
    public bool EmbedArtwork { get; init; }
    public AudioArtworkPlacement ArtworkPlacement { get; init; } = AudioArtworkPlacement.Center;
    public float ArtworkSize { get; init; } = 0.28f;
    public float ArtworkOpacity { get; init; } = 0.22f;
    public float BarWidth { get; init; } = 0.62f;
    public float Sensitivity { get; init; } = 1f;
    public float Smoothing { get; init; } = 0.68f;
    public float Height { get; init; } = 0.44f;
    public int BandCount { get; init; } = 32;

    public AudioVisualizerSettings Normalize() => this with
    {
        ArtworkSize = Math.Clamp(float.IsFinite(ArtworkSize) ? ArtworkSize : 0.28f, 0.1f, 0.8f),
        ArtworkOpacity = Math.Clamp(float.IsFinite(ArtworkOpacity) ? ArtworkOpacity : 0.22f, 0f, 0.8f),
        BarWidth = Math.Clamp(float.IsFinite(BarWidth) ? BarWidth : 0.62f, 0.15f, 0.95f),
        Sensitivity = Math.Clamp(float.IsFinite(Sensitivity) ? Sensitivity : 1f, 0.1f, 3f),
        Smoothing = Math.Clamp(float.IsFinite(Smoothing) ? Smoothing : 0.68f, 0f, 0.95f),
        Height = Math.Clamp(float.IsFinite(Height) ? Height : 0.44f, 0.05f, 0.9f),
        BandCount = Math.Clamp(BandCount, 8, 64)
    };
}