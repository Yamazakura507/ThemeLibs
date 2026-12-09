using ColorCoreLib.Models;
using ThemeCoreLib.Enums;

namespace ThemeCoreLib.Models;

/// <summary>
/// Complete immutable page theme and media framing configuration.
/// </summary>
public sealed record ThemeProfile
{
    public string Name { get; init; } = "Полночь";
    public ThemeBackgroundKind BackgroundKind { get; init; } = ThemeBackgroundKind.Gradient;
    public ColorRgba BaseColor { get; init; } = ColorRgba.FromHex("#111827");
    public ColorGradient Gradient { get; init; } = new()
    {
        Stops = [new(0, ColorRgba.FromHex("#111827")), new(0.52f, ColorRgba.FromHex("#312E81")), new(1, ColorRgba.FromHex("#0F766E"))],
        AngleDegrees = 25,
        Repeat = true
    };
    public IReadOnlyList<ColorRgba> Palette { get; init; } =
    [
        ColorRgba.FromHex("#0F172A"),
        ColorRgba.FromHex("#4338CA"),
        ColorRgba.FromHex("#0F766E"),
        ColorRgba.FromHex("#A855F7")
    ];
    public string? Source { get; init; }
    public ThemeBackgroundKind LastVideoKind { get; init; } = ThemeBackgroundKind.Video;
    /// <summary>
    /// Last source selected for each file-backed background kind.
    /// </summary>
    public ThemeBackgroundSources BackgroundSources { get; init; } = new();
    public bool MuteVideo { get; init; } = true;
    public float OverlayOpacity { get; init; } = 0.12f;
    public ThemeInterfaceColorMode InterfaceColorMode { get; init; } = ThemeInterfaceColorMode.Solid;
    public bool RealLiveEnabled { get; init; }
    public int RealLiveRefreshMilliseconds { get; init; } = 500;
    public ThemeVisualizerKind Visualizer { get; init; } = ThemeVisualizerKind.Bars;
    public AudioVisualizerSettings AudioVisualizer { get; init; } = new();
    public ThemeInterfaceSettings Interface { get; init; } = new();
    public ThemeTextSettings Text { get; init; } = new();
    public IReadOnlyList<string> ImageExtensions { get; init; } = [".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp"];
    public IReadOnlyList<string> VideoExtensions { get; init; } = [".mp4", ".m4v", ".mov", ".webm", ".mkv"];
    public IReadOnlyList<string> AudioExtensions { get; init; } = [".mp3", ".m4a", ".aac", ".wav", ".flac", ".ogg", ".mp4"];
    public IReadOnlyList<ThemeEffectSettings> Effects { get; init; } = [];
    public ColorEffectSettings? ImageColorEffects { get; init; }
    public float ImageBlurRadius { get; init; }
    public string ImageFillMode { get; init; } = "Cover";
    public bool ImageAutoAdaptEnabled { get; init; } = true;
    public float ImageOverlayOpacity { get; init; }

    public float ImageScale { get; init; } = 1f;
    public float ImageOffsetX { get; init; }
    public float ImageOffsetY { get; init; }
    public float VideoScale { get; init; } = 1f;
    public float VideoOffsetX { get; init; }
    public float VideoOffsetY { get; init; }
    public float VideoStartSeconds { get; init; }
    public float VideoEndSeconds { get; init; }

    public ThemeProfile Normalize()
    {
        ColorGradient gradient = Gradient.Normalize();
        IReadOnlyList<ColorRgba> palette = Palette.Count == 0 ? [BaseColor] : Palette.Take(16).ToArray();

        return this with
        {
            OverlayOpacity = Math.Clamp(OverlayOpacity, 0f, 0.8f),
            BackgroundSources = BackgroundSources ?? new ThemeBackgroundSources(),
            RealLiveRefreshMilliseconds = Math.Clamp(RealLiveRefreshMilliseconds, 100, 3000),
            ImageBlurRadius = Math.Clamp(float.IsFinite(ImageBlurRadius) ? ImageBlurRadius : 0f, 0f, 24f),
            ImageFillMode = ImageFillMode is "Cover" or "Contain" or "Stretch" ? ImageFillMode : "Cover",
            ImageOverlayOpacity = Math.Clamp(float.IsFinite(ImageOverlayOpacity) ? ImageOverlayOpacity : 0f, 0f, 0.8f),
            ImageAutoAdaptEnabled = true,
            ImageScale = Math.Clamp(float.IsFinite(ImageScale) ? ImageScale : 1f, 1f, 4f),
            ImageOffsetX = Math.Clamp(float.IsFinite(ImageOffsetX) ? ImageOffsetX : 0f, -1f, 1f),
            ImageOffsetY = Math.Clamp(float.IsFinite(ImageOffsetY) ? ImageOffsetY : 0f, -1f, 1f),
            VideoScale = Math.Clamp(float.IsFinite(VideoScale) ? VideoScale : 1f, 1f, 4f),
            VideoOffsetX = Math.Clamp(float.IsFinite(VideoOffsetX) ? VideoOffsetX : 0f, -1f, 1f),
            VideoOffsetY = Math.Clamp(float.IsFinite(VideoOffsetY) ? VideoOffsetY : 0f, -1f, 1f),
            VideoStartSeconds = Math.Clamp(float.IsFinite(VideoStartSeconds) ? VideoStartSeconds : 0f, 0f, 3600f),
            VideoEndSeconds = Math.Clamp(float.IsFinite(VideoEndSeconds) ? VideoEndSeconds : 0f, 0f, 3600f),
            AudioVisualizer = (AudioVisualizer ?? new AudioVisualizerSettings()).Normalize(),
            Interface = (Interface ?? new ThemeInterfaceSettings()).Normalize(),
            Text = (Text ?? new ThemeTextSettings()).Normalize(),
            ImageExtensions = NormalizeExtensions(ImageExtensions, [".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp"]),
            VideoExtensions = NormalizeExtensions(VideoExtensions, [".mp4", ".m4v", ".mov", ".webm", ".mkv"]),
            AudioExtensions = NormalizeExtensions(AudioExtensions, [".mp3", ".m4a", ".aac", ".wav", ".flac", ".ogg", ".mp4"]),
            Gradient = gradient,
            Palette = palette,
            Effects = Effects.Take(24).Select(effect => effect.Normalize()).ToArray()
        };
    }

    private static IReadOnlyList<string> NormalizeExtensions(IReadOnlyList<string>? values, IReadOnlyList<string> defaults)
    {
        string[] normalized = (values ?? defaults)
            .Select(value => value?.Trim().ToLowerInvariant() ?? string.Empty)
            .Select(value => value.StartsWith('.') ? value : "." + value)
            .Where(value => value.Length is > 1 and <= 12 && value.Skip(1).All(char.IsLetterOrDigit))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(40)
            .ToArray();

        return normalized.Length == 0 ? defaults : normalized;
    }

    public static ThemeProfile Default => new();
}