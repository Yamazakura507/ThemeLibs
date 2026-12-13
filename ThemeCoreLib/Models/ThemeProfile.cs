using ColorCoreLib.Models;
using ThemeCoreLib.Enums;

namespace ThemeCoreLib.Models;

/// <summary>
/// Complete immutable page theme and media framing configuration.
/// </summary>
public sealed record ThemeProfile
{
    /// <summary>
    /// The latest persisted theme-profile schema. Version 0 identifies profiles saved before explicit versioning.
    /// </summary>
    public const int CurrentSchemaVersion = 1;

    private static readonly ColorGradient DefaultGradient = new()
    {
        Stops = [new(0, ColorRgba.FromHex("#111827")), new(0.52f, ColorRgba.FromHex("#312E81")), new(1, ColorRgba.FromHex("#0F766E"))],
        AngleDegrees = 25,
        Repeat = true
    };

    private static readonly IReadOnlyList<ColorRgba> DefaultPalette = Array.AsReadOnly(new[]
    {
        ColorRgba.FromHex("#0F172A"),
        ColorRgba.FromHex("#4338CA"),
        ColorRgba.FromHex("#0F766E"),
        ColorRgba.FromHex("#A855F7")
    });

    private static readonly IReadOnlyList<string> DefaultImageExtensions = Array.AsReadOnly(new[] { ".png", ".jpg", ".jpeg", ".webp", ".gif", ".bmp" });
    private static readonly IReadOnlyList<string> DefaultVideoExtensions = Array.AsReadOnly(new[] { ".mp4", ".m4v", ".mov", ".webm", ".mkv" });
    private static readonly IReadOnlyList<string> DefaultAudioExtensions = Array.AsReadOnly(new[] { ".mp3", ".m4a", ".aac", ".wav", ".flac", ".ogg", ".mp4" });

    /// <summary>
    /// Schema version 0 is the legacy inline profile format and is migrated by Normalize().
    /// </summary>
    public int SchemaVersion { get; init; }

    /// <summary>
    /// Gets the name.
    /// </summary>
    public string Name { get; init; } = "Полночь";

    /// <summary>
    /// Gets the background kind.
    /// </summary>
    public ThemeBackgroundKind BackgroundKind { get; init; } = ThemeBackgroundKind.Gradient;

    /// <summary>
    /// Gets or sets the solid background color used when the profile uses a solid background.
    /// </summary>
    public ColorRgba BaseColor { get; init; } = ColorRgba.FromHex("#111827");

    /// <summary>
    /// Gets or sets the gradient definition used by gradient backgrounds.
    /// </summary>
    public ColorGradient Gradient { get; init; } = DefaultGradient;

    /// <summary>
    /// Gets the palette.
    /// </summary>
    public IReadOnlyList<ColorRgba> Palette { get; init; } = DefaultPalette;

    /// <summary>
    /// Gets the source.
    /// </summary>
    public string? Source { get; init; }

    /// <summary>
    /// Gets the last video kind.
    /// </summary>
    public ThemeBackgroundKind LastVideoKind { get; init; } = ThemeBackgroundKind.Video;

    /// <summary>
    /// Source paths currently referenced by the active theme. Inactive mode sources are cleared on mode changes.
    /// </summary>
    public ThemeBackgroundSources BackgroundSources { get; init; } = new();

    /// <summary>
    /// Gets the mute video.
    /// </summary>
    public bool MuteVideo { get; init; } = true;

    /// <summary>
    /// Gets the overlay opacity.
    /// </summary>
    public float OverlayOpacity { get; init; } = 0.12f;

    /// <summary>
    /// Gets the interface color mode.
    /// </summary>
    public ThemeInterfaceColorMode InterfaceColorMode { get; init; } = ThemeInterfaceColorMode.Solid;

    /// <summary>
    /// Gets the real live enabled.
    /// </summary>
    public bool RealLiveEnabled { get; init; }

    /// <summary>
    /// Gets the real live refresh milliseconds.
    /// </summary>
    public int RealLiveRefreshMilliseconds { get; init; } = 500;

    /// <summary>
    /// Gets the visualizer.
    /// </summary>
    public ThemeVisualizerKind Visualizer { get; init; } = ThemeVisualizerKind.Bars;

    /// <summary>
    /// Gets or sets the audio visualization style and rendering parameters.
    /// </summary>
    public AudioVisualizerSettings AudioVisualizer { get; init; } = new();

    /// <summary>
    /// Gets or sets the interface appearance options, including control variants and depth.
    /// </summary>
    public ThemeInterfaceSettings Interface { get; init; } = new();

    /// <summary>
    /// Gets or sets the typography options applied to interface text.
    /// </summary>
    public ThemeTextSettings Text { get; init; } = new();

    /// <summary>
    /// Gets the image extensions.
    /// </summary>
    public IReadOnlyList<string> ImageExtensions { get; init; } = DefaultImageExtensions;

    /// <summary>
    /// Gets the video extensions.
    /// </summary>
    public IReadOnlyList<string> VideoExtensions { get; init; } = DefaultVideoExtensions;

    /// <summary>
    /// Gets the audio extensions.
    /// </summary>
    public IReadOnlyList<string> AudioExtensions { get; init; } = DefaultAudioExtensions;

    /// <summary>
    /// Gets the effects.
    /// </summary>
    public IReadOnlyList<ThemeEffectSettings> Effects { get; init; } = [];

    /// <summary>
    /// Gets the image color effects.
    /// </summary>
    public ColorEffectSettings? ImageColorEffects { get; init; }

    /// <summary>
    /// Gets the image blur radius.
    /// </summary>
    public float ImageBlurRadius { get; init; }

    /// <summary>
    /// Gets the image fill mode.
    /// </summary>
    public string ImageFillMode { get; init; } = "Cover";

    /// <summary>
    /// Gets the image auto adapt enabled.
    /// </summary>
    public bool ImageAutoAdaptEnabled { get; init; } = true;

    /// <summary>
    /// Gets the image overlay opacity.
    /// </summary>
    public float ImageOverlayOpacity { get; init; }

    /// <summary>
    /// Gets the image scale.
    /// </summary>
    public float ImageScale { get; init; } = 1f;

    /// <summary>
    /// Gets the image offset x.
    /// </summary>
    public float ImageOffsetX { get; init; }

    /// <summary>
    /// Gets the image offset y.
    /// </summary>
    public float ImageOffsetY { get; init; }

    /// <summary>
    /// Gets the video scale.
    /// </summary>
    public float VideoScale { get; init; } = 1f;

    /// <summary>
    /// Gets the video offset x.
    /// </summary>
    public float VideoOffsetX { get; init; }

    /// <summary>
    /// Gets the video offset y.
    /// </summary>
    public float VideoOffsetY { get; init; }

    /// <summary>
    /// Gets the video start seconds.
    /// </summary>
    public float VideoStartSeconds { get; init; }

    /// <summary>
    /// Gets the video end seconds.
    /// </summary>
    public float VideoEndSeconds { get; init; }

    /// <summary>
    /// Returns a normalized settings copy with values constrained to the supported ranges.
    /// </summary>
    public ThemeProfile Normalize()
    {
        if (SchemaVersion < 0 || SchemaVersion > CurrentSchemaVersion)
            throw new NotSupportedException($"Theme profile schema {SchemaVersion} is not supported. Current schema: {CurrentSchemaVersion}.");

        ColorGradient gradient = (Gradient ?? DefaultGradient).Normalize();
        IReadOnlyList<ColorRgba> palette = (Palette ?? Array.Empty<ColorRgba>()).Take(16).ToArray();

        if (palette.Count == 0) palette = [BaseColor];

        ThemeEffectSettings[] effects = (Effects ?? Array.Empty<ThemeEffectSettings>())
            .OfType<ThemeEffectSettings>()
            .Take(24)
            .Select(effect => effect.Normalize())
            .ToArray();

        return this with
        {
            SchemaVersion = CurrentSchemaVersion,
            OverlayOpacity = Math.Clamp(OverlayOpacity, 0f, 0.8f),
            BackgroundSources = BackgroundSources ?? new ThemeBackgroundSources(),
            RealLiveRefreshMilliseconds = Math.Clamp(RealLiveRefreshMilliseconds, 100, 3000),
            ImageBlurRadius = Math.Clamp(float.IsFinite(ImageBlurRadius) ? ImageBlurRadius : 0f, 0f, 24f),
            ImageFillMode = ImageFillMode is "Cover" or "Contain" or "Stretch" ? ImageFillMode : "Cover",
            ImageOverlayOpacity = Math.Clamp(float.IsFinite(ImageOverlayOpacity) ? ImageOverlayOpacity : 0f, 0f, 0.8f),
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
            ImageExtensions = NormalizeExtensions(ImageExtensions, DefaultImageExtensions),
            VideoExtensions = NormalizeExtensions(VideoExtensions, DefaultVideoExtensions),
            AudioExtensions = NormalizeExtensions(AudioExtensions, DefaultAudioExtensions),
            Gradient = gradient,
            Palette = palette,
            Effects = effects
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

    /// <summary>
    /// Gets a new theme profile populated with the library's default settings.
    /// </summary>
    public static ThemeProfile Default => new();
}
