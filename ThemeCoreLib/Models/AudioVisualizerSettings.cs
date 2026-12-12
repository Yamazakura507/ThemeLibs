using ThemeCoreLib.Enums;

namespace ThemeCoreLib.Models;

/// <summary>
/// Presentation settings for the independent audio visualizer control.
/// </summary>
public sealed record AudioVisualizerSettings
{
    /// <summary>
    /// Gets the is enabled.
    /// </summary>
    public bool IsEnabled { get; init; } = true;
    /// <summary>
    /// Gets the kind.
    /// </summary>
    public ThemeVisualizerKind Kind { get; init; } = ThemeVisualizerKind.Bars;
    /// <summary>
    /// Gets the embed artwork.
    /// </summary>
    public bool EmbedArtwork { get; init; }
    /// <summary>
    /// Gets the artwork placement.
    /// </summary>
    public AudioArtworkPlacement ArtworkPlacement { get; init; } = AudioArtworkPlacement.Center;
    /// <summary>
    /// Gets the artwork size.
    /// </summary>
    public float ArtworkSize { get; init; } = 0.28f;
    /// <summary>
    /// Gets the artwork opacity.
    /// </summary>
    public float ArtworkOpacity { get; init; } = 0.22f;
    /// <summary>
    /// Gets the bar width.
    /// </summary>
    public float BarWidth { get; init; } = 0.62f;
    /// <summary>
    /// Gets the sensitivity.
    /// </summary>
    public float Sensitivity { get; init; } = 1f;
    /// <summary>
    /// Gets the smoothing.
    /// </summary>
    public float Smoothing { get; init; } = 0.68f;
    /// <summary>
    /// Gets the height.
    /// </summary>
    public float Height { get; init; } = 0.44f;
    /// <summary>
    /// Gets the band count.
    /// </summary>
    public int BandCount { get; init; } = 32;

    /// <summary>
    /// Returns a normalized settings copy with values constrained to the supported ranges.
    /// </summary>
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
