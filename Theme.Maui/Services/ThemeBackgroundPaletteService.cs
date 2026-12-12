using System.Collections.Concurrent;
#if ANDROID
using Android.Media;
using Bitmap = Android.Graphics.Bitmap;
#elif WINDOWS
using Windows.Media.Editing;
using Windows.Storage;
using Windows.Storage.Streams;
#endif
using ColorAnalysisLib.Models;
using ColorCoreLib.Models;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;

namespace Theme.Maui.Services;

/// <summary>
/// Extracts a compact background palette by reusing the existing ColorAnalyzer pipeline.
/// </summary>
public static class ThemeBackgroundPaletteService
{
    private const int CacheCapacity = 32;
    private static readonly ConcurrentDictionary<string, IReadOnlyList<ColorRgba>> Cache = new();
    private static readonly ConcurrentQueue<string> CacheOrder = new();
    #if WINDOWS
    private static readonly SemaphoreSlim WindowsCompositionGate = new(1, 1);
    private static MediaComposition? cachedWindowsComposition;
    private static string? cachedWindowsSource;
    #endif

    /// <summary>
    /// Analyzes the selected theme background and extracts a representative color palette.
    /// </summary>
    public static async Task<IReadOnlyList<ColorRgba>> AnalyzeAsync(this ThemeProfile profile, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        string? source = profile.Source?.Trim();

        if (string.IsNullOrWhiteSpace(source)) return [];

        string cacheKey = profile.BackgroundKind.CreateCacheKey(source);

        if (Cache.TryGetValue(cacheKey, out IReadOnlyList<ColorRgba>? cached)) return cached;
        if ((profile.BackgroundKind == ThemeBackgroundKind.Video && !source.IsYouTubeSource()) ||
            (profile.BackgroundKind == ThemeBackgroundKind.WallpaperEngine && source.IsVideoSource()))
        {
            IReadOnlyList<ColorRgba> initialFramePalette = await profile.AnalyzeVideoFrameAsync(0, cancellationToken);

            if (initialFramePalette.Count > 0) return cacheKey.CachePalette(initialFramePalette);
        }

        using ColorAnalyzer analyzer = new();
        ColorAnalysisResult result;

        switch (profile.BackgroundKind)
        {
            case ThemeBackgroundKind.Image:
                result = source.IsHttpSource()
                    ? await analyzer.AnalyzeUrlAsync(source, desiredColors: 8, cancellationToken: cancellationToken)
                    : await analyzer.AnalyzeImageAsync(source, desiredColors: 8, cancellationToken: cancellationToken);
                break;
            case ThemeBackgroundKind.Video:
                result = IsYouTubeSource(source)
                    ? await analyzer.AnalyzeYouTubeAsync(source, audioOnly: false, desiredColors: 8, cancellationToken: cancellationToken)
                    : await analyzer.AnalyzeVideoAsync(source, desiredColors: 8, maximumFrames: 6, cancellationToken: cancellationToken);
                break;
            case ThemeBackgroundKind.YouTube:
                result = await analyzer.AnalyzeYouTubeAsync(source, audioOnly: false, desiredColors: 8, cancellationToken: cancellationToken);
                break;
            case ThemeBackgroundKind.Audio:
                result = source.IsYouTubeSource()
                    ? await analyzer.AnalyzeYouTubeAsync(source, audioOnly: true, desiredColors: 8, cancellationToken: cancellationToken)
                    : source.IsHttpSource()
                        ? await analyzer.AnalyzeUrlAsync(source, treatAsAudio: true, desiredColors: 8, cancellationToken: cancellationToken)
                        : await analyzer.AnalyzeAudioAsync(source, desiredColors: 8, cancellationToken: cancellationToken);
                break;
            case ThemeBackgroundKind.WallpaperEngine:
                if (Path.GetExtension(source).Equals(".mpkg", StringComparison.OrdinalIgnoreCase) ||
                    Path.GetExtension(source).Equals(".pkg", StringComparison.OrdinalIgnoreCase)) return [];
                result = await analyzer.AnalyzeWallpaperEngineAsync(source, desiredColors: 8, cancellationToken: cancellationToken);
                break;
            default: return [];
        }

        cancellationToken.ThrowIfCancellationRequested();

        IReadOnlyList<ColorRgba> palette = result.Palette.Take(8).ToArray();

        if (palette.Count == 0) return [];

        return cacheKey.CachePalette(palette);
    }

    private static IReadOnlyList<ColorRgba> CachePalette(this string cacheKey, IReadOnlyList<ColorRgba> palette)
    {
        if (palette.Count == 0) return [];

        Cache[cacheKey] = palette;

        CacheOrder.Enqueue(cacheKey);

        while (Cache.Count > CacheCapacity && CacheOrder.TryDequeue(out string? oldKey)) Cache.TryRemove(oldKey, out _);

        return palette;
    }

    private static bool IsVideoSource(this string source) =>
        Path.GetExtension(source).ToLowerInvariant() is ".mp4" or ".m4v" or ".mov" or ".webm" or ".mkv" or ".avi" or ".wmv";

    /// <summary>
    /// Analyzes one frame at the current native playback position.
    /// </summary>
    public static async Task<IReadOnlyList<ColorRgba>> AnalyzeVideoFrameAsync(this ThemeProfile profile, float positionSeconds, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(profile);

        string? source = profile.Source;

        if (string.IsNullOrWhiteSpace(source) || !File.Exists(source)) return [];

        using ColorAnalyzer analyzer = new();
        byte[] frame;

        #if ANDROID
        frame = await Task.Run(() =>
        {
            using MediaMetadataRetriever retriever = new();

            retriever.SetDataSource(source);

            using Bitmap bitmap = retriever.GetFrameAtTime((long)(Math.Max(0, positionSeconds) * 1_000_000d), Option.ClosestSync)
                ?? throw new InvalidDataException("Не удалось получить кадр Android-видеоплеера.");
            using MemoryStream stream = new();

            bitmap.Compress(Bitmap.CompressFormat.Png!, 90, stream);

            return stream.ToArray();
        }, cancellationToken);
        #elif WINDOWS
        MediaComposition composition = await source.GetWindowsCompositionAsync(cancellationToken);
        using var imageStream = await composition.GetThumbnailAsync(
            TimeSpan.FromSeconds(Math.Max(0, positionSeconds)),
            480, 0, VideoFramePrecision.NearestFrame);
        using DataReader reader = new(imageStream.GetInputStreamAt(0));
        uint byteCount = checked((uint)imageStream.Size);

        await reader.LoadAsync(byteCount);

        frame = new byte[byteCount];

        reader.ReadBytes(frame);
        #else
        frame = await analyzer.MediaDecoder.ExtractVideoFrameAtAsync(
            source, TimeSpan.FromSeconds(Math.Max(0, positionSeconds)), cancellationToken);
        #endif

        cancellationToken.ThrowIfCancellationRequested();

        ColorAnalysisResult result = 
            await analyzer.AnalyzeImageAsync(frame, desiredColors: 8, source: Path.GetFileName(source), cancellationToken);

        return result.Palette.Take(8).ToArray();
    }

    #if WINDOWS
    private static async Task<MediaComposition> GetWindowsCompositionAsync(this string source, CancellationToken cancellationToken)
    {
        await WindowsCompositionGate.WaitAsync(cancellationToken);

        try
        {
            if (cachedWindowsComposition is not null &&
                string.Equals(cachedWindowsSource, source, StringComparison.OrdinalIgnoreCase)) return cachedWindowsComposition;

            StorageFile file = await StorageFile.GetFileFromPathAsync(source);
            MediaClip clip = await MediaClip.CreateFromFileAsync(file);
            MediaComposition composition = new();

            composition.Clips.Add(clip);

            cachedWindowsSource = source;
            cachedWindowsComposition = composition;

            return composition;
        }
        finally
        {
            WindowsCompositionGate.Release();
        }
    }
    #endif

    /// <summary>
    /// Returns the two colors visible in a moving gradient at the current animation time.
    /// </summary>
    public static IReadOnlyList<ColorRgba> CreateGradientFramePalette(this ThemeProfile profile, double elapsedSeconds)
    {
        ColorGradient gradient = profile.Gradient.Normalize();
        ThemeEffectSettings? flow = profile.FindGradientEffect(ThemeEffectKind.GradientFlow);
        ThemeEffectSettings? hueCycle = profile.FindGradientEffect(ThemeEffectKind.GradientHueCycle);
        ThemeEffectSettings? pulse = profile.FindGradientEffect(ThemeEffectKind.GradientPulse);

        double phase = flow is null ? 0d : elapsedSeconds * 0.035d * flow.Speed * flow.Intensity * Math.Tau;
        float offset = flow is null ? 0.5f : (float)((1d - Math.Cos(phase)) * 0.5d);
        float hueShift = hueCycle is null ? 0f : (float)(elapsedSeconds * 18d * hueCycle.Speed * hueCycle.Intensity % 360d);
        float brightness = pulse is null ? 1f : 1f + 0.12f * pulse.Intensity * MathF.Sin((float)(elapsedSeconds * 0.7d * pulse.Speed));

        ColorRgba first = gradient.SampleAt(offset, 0.5f).ApplyMotionColor(hueShift, brightness);
        ColorRgba second = gradient.SampleAt(1f - offset, 0.5f).ApplyMotionColor(hueShift, brightness);

        return new[] { first, second };
    }

    private static ThemeEffectSettings? FindGradientEffect(this ThemeProfile profile, ThemeEffectKind kind) =>
        profile.Effects.FirstOrDefault(effect => effect.IsEnabled && effect.Target == ThemeEffectTarget.Gradient && effect.Kind == kind);

    private static ColorRgba ApplyMotionColor(this ColorRgba color, float hueShift, float brightness)
    {
        if (Math.Abs(hueShift) > 0.001f)
        {
            (float Hue, float Saturation, float Value) hsv = color.ToHsv();
            color = ColorRgba.FromHsv(hsv.Hue + hueShift, hsv.Saturation, hsv.Value, color.A);
        }
        if (Math.Abs(brightness - 1f) > 0.0001f)
        {
            color = new ColorRgba(
                Math.Clamp(color.R * brightness, 0f, 1f),
                Math.Clamp(color.G * brightness, 0f, 1f),
                Math.Clamp(color.B * brightness, 0f, 1f),
                color.A);
        }

        return color;
    }

    private static string CreateCacheKey(this ThemeBackgroundKind kind, string source)
    {
        if (File.Exists(source))
        {
            FileInfo file = new(source);

            return $"{kind}:{file.FullName}:{file.Length}:{file.LastWriteTimeUtc.Ticks}";
        }
        if (Directory.Exists(source)) return $"{kind}:{Path.GetFullPath(source)}:{Directory.GetLastWriteTimeUtc(source).Ticks}";

        return $"{kind}:{source}";
    }

    private static bool IsHttpSource(this string source) => Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https";

    private static bool IsYouTubeSource(this string source) =>
        Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) 
        && uri.Scheme is "http" or "https" 
        && (uri.Host.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) 
            || uri.Host.Contains("youtu.be", StringComparison.OrdinalIgnoreCase));
}
