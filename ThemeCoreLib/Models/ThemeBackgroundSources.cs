using ThemeCoreLib.Enums;

namespace ThemeCoreLib.Models;

/// <summary>
/// Tracks source paths that are currently assigned to the active theme's media modes.
/// </summary>
public sealed record ThemeBackgroundSources
{
    /// <summary>
    /// Gets the image.
    /// </summary>
    public string? Image { get; init; }
    /// <summary>
    /// Gets the video.
    /// </summary>
    public string? Video { get; init; }
    /// <summary>
    /// Gets the you tube.
    /// </summary>
    public string? YouTube { get; init; }
    /// <summary>
    /// Gets the audio.
    /// </summary>
    public string? Audio { get; init; }
    /// <summary>
    /// Gets the wallpaper engine.
    /// </summary>
    public string? WallpaperEngine { get; init; }

    /// <summary>
    /// Returns the source configured for the specified background kind.
    /// </summary>
    public string? Get(ThemeBackgroundKind kind) => kind switch
    {
        ThemeBackgroundKind.Image => Image,
        ThemeBackgroundKind.Video => Video,
        ThemeBackgroundKind.YouTube => YouTube,
        ThemeBackgroundKind.Audio => Audio,
        ThemeBackgroundKind.WallpaperEngine => WallpaperEngine,
        _ => null
    };

    /// <summary>
    /// Returns a copy of the background source collection with the source for the specified background kind updated.
    /// </summary>
    public ThemeBackgroundSources Set(ThemeBackgroundKind kind, string? source) => kind switch
    {
        ThemeBackgroundKind.Image => this with { Image = source },
        ThemeBackgroundKind.Video => this with { Video = source },
        ThemeBackgroundKind.YouTube => this with { YouTube = source },
        ThemeBackgroundKind.Audio => this with { Audio = source },
        ThemeBackgroundKind.WallpaperEngine => this with { WallpaperEngine = source },
        _ => this
    };
}
