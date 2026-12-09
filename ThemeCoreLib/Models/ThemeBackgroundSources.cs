using ThemeCoreLib.Enums;

namespace ThemeCoreLib.Models;

/// <summary>
/// Remembers the last selected source for each file-backed background mode.
/// </summary>
public sealed record ThemeBackgroundSources
{
    public string? Image { get; init; }
    public string? Video { get; init; }
    public string? YouTube { get; init; }
    public string? Audio { get; init; }
    public string? WallpaperEngine { get; init; }

    public string? Get(ThemeBackgroundKind kind) => kind switch
    {
        ThemeBackgroundKind.Image => Image,
        ThemeBackgroundKind.Video => Video,
        ThemeBackgroundKind.YouTube => YouTube,
        ThemeBackgroundKind.Audio => Audio,
        ThemeBackgroundKind.WallpaperEngine => WallpaperEngine,
        _ => null
    };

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
