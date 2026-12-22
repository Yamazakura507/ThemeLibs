using System.Text.RegularExpressions;
using System.Diagnostics;
using ColorAnalysisLib.Models;
using ColorCoreLib.Models;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;
using ThemeEffects.Maui.Services;
using ThemeAudio.Maui.Models;
using ThemeAudio.Maui.Services;
using Theme.Maui.Services;

namespace Theme.Maui.Controls;

/// <summary>
/// Composes a page's themed background, media playback, audio visualization, and content layers.
/// </summary>
public partial class ThemePageShell : ContentView
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private CancellationTokenSource? sourceCts;
    private bool sourceLoadPending;
    private long themeApplyGeneration;
    private ThemeProfile currentTheme = ThemeProfile.Default;
    private bool hasAppliedTheme;
    private string audioSourceKind = "none";
    private bool youtubeAudioReady;
    private bool pendingYoutubePlayback;
    private View? externalBackgroundLayer;

    /// <summary>
    /// Gets or sets the suppress background audio playback.
    /// </summary>
    public bool SuppressBackgroundAudioPlayback { get; set; }
    private AudioTrackMetadata? visualizationTrack;
    private AudioSpectrumTrack? visualizationSpectrum;
    private Window? hookedWindow;
    private IReadOnlyList<ColorRgba> activeMediaPalette = [];
    private IReadOnlyList<ColorRgba> baseMediaPalette = [];
    private IDispatcherTimer? livePaletteTimer;
    private readonly Stopwatch liveClock = Stopwatch.StartNew();
    private int liveRefreshMilliseconds;
    private int liveRefreshBusy;
    private bool headerVisible = true;

    /// <summary>
    /// Initializes the background, audio, video, and visualization layers and connects their lifecycle events.
    /// </summary>
    public ThemePageShell()
    {
        InitializeComponent();

        AudioPlayer.IsVisible = !SuppressBackgroundAudioPlayback;
        AudioPlayer.PlaybackChanged += OnPlaybackChanged;
        AudioPlayer.PlaybackIntentChanged += ThemeSettingsStore.Shared.SetAudioPlaybackRequested;
        AudioPlayer.ExternalPlaybackRequested += OnExternalPlaybackRequested;
        AudioPlayer.ExternalVolumeRequested += OnExternalVolumeRequested;
        YouTubeAudioSource.Navigated += OnYouTubeAudioNavigated;
        AudioPlayer.TrackChanged += track => SetAudioVisualization(
            track, AudioPlayer.SpectrumTrack, AudioPlayer.PlaybackPosition, AudioPlayer.IsPlaying);
        AudioPlayer.SpectrumChanged += spectrum => SetAudioVisualization(
            AudioPlayer.CurrentTrack, spectrum, AudioPlayer.PlaybackPosition, AudioPlayer.IsPlaying);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;

        AudioVisualizer.SetSettings(currentTheme.AudioVisualizer);

        AudioVisualizer.IsVisible = false;
        BackgroundImage.SizeChanged += (_, _) => ApplyMediaTransforms();
        BackgroundVideo.SizeChanged += (_, _) => ApplyMediaTransforms();
        YouTubeBackground.SizeChanged += (_, _) => ApplyMediaTransforms();
    }

    /// <summary>
    /// Gets or sets the content view displayed above the shared background and media layers.
    /// </summary>
    public View? Body
    {
        get => PageContent.Content;
        set => PageContent.Content = value;
    }

    /// <summary>
    /// Places an application-owned background directly inside the page's root visual tree.
    /// This keeps the background below every Theme.Maui layer and the page content.
    /// </summary>
    public void SetExternalBackground(View? background)
    {
        if (!ReferenceEquals(externalBackgroundLayer, background))
        {
            if (externalBackgroundLayer is not null)
                Root.Children.Remove(externalBackgroundLayer);

            externalBackgroundLayer = background;

            if (externalBackgroundLayer is not null)
            {
                externalBackgroundLayer.InputTransparent = true;
                Root.Children.Insert(0, externalBackgroundLayer);
            }
        }

        UseExternalBackground();
    }

    /// <summary>
    /// Clears theme-owned media layers and makes the hosting page's background transparent.
    /// </summary>
    public void UseExternalBackground()
    {
        BackgroundColor = Colors.Transparent;
        Root.BackgroundColor = Colors.Transparent;

        Interlocked.Increment(ref themeApplyGeneration);
        ThemeAppearanceResolver.CancelPending();
        EffectsLayer.CancelPendingProfile();

        try
        {
            sourceCts?.Cancel();
        }
        catch (ObjectDisposedException) { }

        sourceLoadPending = false;
        StopLivePaletteTimer();

        AudioPlayer.Stop();
        AudioPlayer.IsVisible = false;
        audioSourceKind = "none";
        pendingYoutubePlayback = false;
        youtubeAudioReady = false;

        AudioMediaSource.IsPlaying = false;
        AudioMediaSource.Source = null;
        AudioMediaSource.IsVisible = false;
        YouTubeAudioSource.Source = null;
        YouTubeAudioSource.IsVisible = false;

        BackgroundImage.Source = null;
        BackgroundImage.IsVisible = false;
        BackgroundVideo.IsPlaying = false;
        BackgroundVideo.Source = null;
        BackgroundVideo.IsVisible = false;
        YouTubeBackground.Source = null;
        YouTubeBackground.IsVisible = false;

        visualizationTrack = null;
        visualizationSpectrum = null;
        AudioVisualizer.SetTrack(null);
        AudioVisualizer.SetSpectrum(null);
        AudioVisualizer.IsVisible = false;

        EffectsLayer.SetProfile(ThemeProfile.Default);
        EffectsLayer.IsVisible = false;
        ThemeOverlay.Opacity = 0;
        currentTheme = ThemeProfile.Default;
        hasAppliedTheme = false;
    }

    /// <summary>
    /// Updates the title displayed by the shared page header and audio player.
    /// </summary>
    public void SetPageTitle(string? title) => AudioPlayer.SetPageTitle(title);

    private bool ShouldShowAudioPlayer => !SuppressBackgroundAudioPlayback &&
        (headerVisible || currentTheme.BackgroundKind == ThemeBackgroundKind.Audio || !string.IsNullOrWhiteSpace(currentTheme.BackgroundSources.Audio));

    /// <summary>
    /// Shows or hides the shared page header.
    /// </summary>
    public void SetHeaderVisible(bool visible)
    {
        headerVisible = visible;
        AudioPlayer.IsVisible = ShouldShowAudioPlayer;
    }

    /// <summary>
    /// Publishes the current track, spectrum, playback position, and playback state to the audio player.
    /// </summary>
    public void SetAudioVisualization(AudioTrackMetadata? track, AudioSpectrumTrack? spectrum, TimeSpan position, bool isPlaying)
    {
        if (!MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(() => SetAudioVisualization(track, spectrum, position, isPlaying));

            return;
        }
        if (!ReferenceEquals(visualizationTrack, track))
        {
            visualizationTrack = track;

            AudioVisualizer.SetTrack(track);
        }
        if (!ReferenceEquals(visualizationSpectrum, spectrum))
        {
            visualizationSpectrum = spectrum;

            AudioVisualizer.SetSpectrum(spectrum);
        }

        AudioVisualizer.SetPlayback(position, isPlaying);
    }

    /// <summary>
    /// Applies the supplied theme profile to the page background and media layer.
    /// </summary>
    public async Task ApplyThemeAsync(ThemeProfile profile, CancellationToken cancellationToken = default)
    {
        long requestGeneration = Interlocked.Increment(ref themeApplyGeneration);

        ThemeAppearanceResolver.CancelPending();
        EffectsLayer.CancelPendingProfile();

        bool interruptedSourceLoad = sourceLoadPending;

        if (interruptedSourceLoad)
        {
            try 
            { 
                sourceCts?.Cancel(); 
            }
            catch (ObjectDisposedException) { }
        }

        ThemeProfile nextTheme = await Task.Run(() => profile.Normalize(), cancellationToken);

        if (requestGeneration != Volatile.Read(ref themeApplyGeneration) || cancellationToken.IsCancellationRequested) return;

        bool isInteractiveGradientEdit =
            currentTheme.BackgroundKind == ThemeBackgroundKind.Gradient 
            && nextTheme.BackgroundKind == ThemeBackgroundKind.Gradient 
            && currentTheme.Gradient != nextTheme.Gradient;
        bool resumeRequestedPlayback = ThemeSettingsStore.Shared.AudioPlaybackRequested;
        bool reloadSource = interruptedSourceLoad
            || !hasAppliedTheme 
            || nextTheme.BackgroundKind != currentTheme.BackgroundKind 
            || !string.Equals(nextTheme.Source, currentTheme.Source, StringComparison.Ordinal) 
            || (nextTheme.BackgroundKind == ThemeBackgroundKind.Image 
                && (!Equals(nextTheme.ImageColorEffects, currentTheme.ImageColorEffects) 
                || nextTheme.ImageBlurRadius != currentTheme.ImageBlurRadius 
                || nextTheme.ImageFillMode != currentTheme.ImageFillMode 
                || nextTheme.ImageAutoAdaptEnabled != currentTheme.ImageAutoAdaptEnabled 
                || !nextTheme.Effects.Where(effect => effect.Kind == ThemeEffectKind.BackgroundBlur)
                        .SequenceEqual(currentTheme.Effects.Where(effect => effect.Kind == ThemeEffectKind.BackgroundBlur))));
        bool realLiveTurnedOff = currentTheme.RealLiveEnabled && !nextTheme.RealLiveEnabled;

        if (realLiveTurnedOff) activeMediaPalette = baseMediaPalette;

        currentTheme = nextTheme;
        ThemeProfile requestTheme = nextTheme;

        if (reloadSource)
        {
            activeMediaPalette = [];
            baseMediaPalette = [];

            StopLivePaletteTimer();
        }
        
        bool appearanceApplied = await ThemeAppearanceResolver.ApplyLatestAsync(
            currentTheme,
            activeMediaPalette,
            animationDuration: isInteractiveGradientEdit ? TimeSpan.Zero : null,
            cancellationToken: cancellationToken);

        if (!appearanceApplied 
            || requestGeneration != Volatile.Read(ref themeApplyGeneration) 
            || cancellationToken.IsCancellationRequested) return;

        ThemeOverlay.Opacity = currentTheme.OverlayOpacity;
        EffectsLayer.IsVisible = true;

        if (isInteractiveGradientEdit)
        {
            EffectsLayer.SetProfile(currentTheme);

            return;
        }

        ApplyMediaTransforms();
        EffectsLayer.SetProfile(currentTheme);
        AudioVisualizer.SetSettings(currentTheme.AudioVisualizer);

        AudioVisualizer.IsVisible = currentTheme.BackgroundKind == ThemeBackgroundKind.Audio && currentTheme.AudioVisualizer.IsEnabled;
        
        AudioPlayer.SetAudioMode(currentTheme.BackgroundKind == ThemeBackgroundKind.Audio);
        
        AudioPlayer.IsVisible = ShouldShowAudioPlayer;
        
        if (SuppressBackgroundAudioPlayback) AudioPlayer.IsVisible = false;
        if (!reloadSource)
        {
            if (requestTheme.BackgroundKind is ThemeBackgroundKind.Video or ThemeBackgroundKind.WallpaperEngine)
            {
                BackgroundVideo.IsMuted = requestTheme.MuteVideo;
                BackgroundVideo.StartTimeSeconds = requestTheme.VideoStartSeconds;
                BackgroundVideo.EndTimeSeconds = requestTheme.VideoEndSeconds;
            }

            ConfigureLivePaletteTimer();

            if (resumeRequestedPlayback && audioSourceKind != "none" && !AudioPlayer.IsPlaying) AudioPlayer.Play();

            AudioVisualizer.SetPlayback(AudioPlayer.PlaybackPosition, AudioPlayer.IsPlaying);

            return;
        }

        hasAppliedTheme = true;

        try 
        { 
            sourceCts?.Cancel(); 
        }
        catch (ObjectDisposedException) { }

        CancellationTokenSource requestSourceCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        sourceCts = requestSourceCts;
        sourceLoadPending = true;
        CancellationToken token = requestSourceCts.Token;

        try
        {
            AudioPlayer.Stop();
            await AudioPlayer.SetTrackAsync(null, token);

            audioSourceKind = "none";
            AudioMediaSource.IsPlaying = false;
            AudioMediaSource.Source = null;
            AudioMediaSource.IsVisible = false;
            YouTubeAudioSource.Source = null;
            YouTubeAudioSource.IsVisible = false;
            visualizationTrack = null;
            visualizationSpectrum = null;

            AudioVisualizer.SetTrack(null);
            AudioVisualizer.SetSpectrum(null);

            BackgroundImage.Source = null;
            BackgroundImage.IsVisible = false;
            BackgroundVideo.IsPlaying = false;
            BackgroundVideo.Source = null;
            BackgroundVideo.IsVisible = false;
            YouTubeBackground.Source = null;
            YouTubeBackground.IsVisible = false;

            try
            {
                switch (requestTheme.BackgroundKind)
                {
                    case ThemeBackgroundKind.Image:
                        await ApplyImageAsync(requestTheme, token);
                        break;
                    case ThemeBackgroundKind.WallpaperEngine:
                        if (IsVideoSource(requestTheme.Source)) ApplyVideo(requestTheme);
                        else await ApplyImageAsync(requestTheme, token);
                        break;
                    case ThemeBackgroundKind.Video:
                        ApplyVideo(requestTheme);
                        break;
                    case ThemeBackgroundKind.YouTube:
                        ApplyYouTube(requestTheme);
                        break;
                    case ThemeBackgroundKind.Audio:
                        AudioVisualizer.SetSettings(requestTheme.AudioVisualizer);

                        if (SuppressBackgroundAudioPlayback) break;
                        if (IsYouTubeSource(requestTheme.Source))
                        {
                            audioSourceKind = "youtube";

                            AudioPlayer.SetExternalTrack("YouTube-аудио", requestTheme.Source!);
                            ApplyYouTubeAudio(requestTheme.Source!);

                            pendingYoutubePlayback = false;

                            if (resumeRequestedPlayback) AudioPlayer.Play();
                        }
                        else if (IsVideoSource(requestTheme.Source))
                        {
                            audioSourceKind = "video";
                            AudioTrackMetadata? videoMetadata = null;

                            try 
                            { 
                                videoMetadata = await AudioMetadataReader.ReadAsync(requestTheme.Source!); 
                            }
                            catch (Exception exception) 
                            { 
                                Debug.WriteLine($"MP4 metadata: {exception.Message}"); 
                            }

                            AudioPlayer.SetExternalTrack(Path.GetFileName(requestTheme.Source) ?? "MP4", "MP4 · аудиодорожка", videoMetadata);
                        
                            AudioMediaSource.Source = requestTheme.Source;
                            AudioMediaSource.IsMuted = false;
                            AudioMediaSource.IsLooping = true;
                            AudioMediaSource.IsVisible = true;
                            AudioMediaSource.IsPlaying = false;

                            if (resumeRequestedPlayback) AudioPlayer.Play();
                        }
                        else if (!string.IsNullOrWhiteSpace(requestTheme.Source))
                        {
                            audioSourceKind = "file";

                            await AudioPlayer.SetTrackAsync(requestTheme.Source, token);

                            if (!token.IsCancellationRequested && resumeRequestedPlayback) AudioPlayer.Play();
                        }
                        break;
                }

                if (!SuppressBackgroundAudioPlayback &&
                    requestTheme.BackgroundKind != ThemeBackgroundKind.Audio &&
                    !string.IsNullOrWhiteSpace(requestTheme.BackgroundSources.Audio))
                {
                    string savedAudio = requestTheme.BackgroundSources.Audio;

                    if (IsYouTubeSource(savedAudio))
                    {
                        audioSourceKind = "youtube";

                        AudioPlayer.SetExternalTrack("YouTube-аудио", savedAudio);
                        ApplyYouTubeAudio(savedAudio);

                        pendingYoutubePlayback = false;

                        if (resumeRequestedPlayback) AudioPlayer.Play();
                    }
                    else if (IsVideoSource(savedAudio) && File.Exists(savedAudio))
                    {
                        audioSourceKind = "video";

                        AudioPlayer.SetExternalTrack(Path.GetFileName(savedAudio), "Видеофайл · аудиодорожка");

                        AudioMediaSource.Source = savedAudio;
                        AudioMediaSource.IsMuted = false;
                        AudioMediaSource.IsLooping = true;
                        AudioMediaSource.IsVisible = true;
                        AudioMediaSource.IsPlaying = false;

                        if (resumeRequestedPlayback) AudioPlayer.Play();
                    }
                    else if (File.Exists(savedAudio))
                    {
                        audioSourceKind = "file";

                        await AudioPlayer.SetTrackAsync(savedAudio, token);

                        if (!token.IsCancellationRequested && resumeRequestedPlayback) AudioPlayer.Play();
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception exception)
            {
                Debug.WriteLine($"Theme source error: {exception}");

                if (!token.IsCancellationRequested &&
                    requestGeneration == Volatile.Read(ref themeApplyGeneration))
                    await MainThread.InvokeOnMainThreadAsync(() => DisplayThemeError(exception.Message));
            }

            if (!token.IsCancellationRequested &&
                requestGeneration == Volatile.Read(ref themeApplyGeneration) &&
                (requestTheme.BackgroundKind is ThemeBackgroundKind.Image or ThemeBackgroundKind.Video or
                    ThemeBackgroundKind.YouTube or ThemeBackgroundKind.Audio or ThemeBackgroundKind.WallpaperEngine))
            {
                try
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        if (requestGeneration == Volatile.Read(ref themeApplyGeneration))
                        {
                            LoadingIndicator.IsVisible = true;
                            LoadingIndicator.IsRunning = true;
                        }
                    });

                    token.ThrowIfCancellationRequested();

                    baseMediaPalette = await ThemeBackgroundPaletteService.AnalyzeAsync(requestTheme, token);
                    activeMediaPalette = baseMediaPalette;

                    token.ThrowIfCancellationRequested();

                    await ThemeAppearanceResolver.ApplyLatestAsync(requestTheme, activeMediaPalette, cancellationToken: token);

                    if (requestGeneration != Volatile.Read(ref themeApplyGeneration)) return;
                }
                catch (OperationCanceledException) { }
                catch (Exception exception)
                {
                    activeMediaPalette = [];
                    baseMediaPalette = [];

                    Debug.WriteLine($"Background palette analysis: {exception.Message}");
                }
                finally
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        if (requestGeneration == Volatile.Read(ref themeApplyGeneration))
                        {
                            LoadingIndicator.IsVisible = false;
                            LoadingIndicator.IsRunning = false;
                        }
                    });
                }
            }
            if (!token.IsCancellationRequested 
                && requestGeneration == Volatile.Read(ref themeApplyGeneration) 
                && ThemeSettingsStore.Shared.AudioPlaybackRequested 
                && audioSourceKind != "none" 
                && !AudioPlayer.IsPlaying) AudioPlayer.Play();

            if (!token.IsCancellationRequested && requestGeneration == Volatile.Read(ref themeApplyGeneration)) ConfigureLivePaletteTimer();
        }
        finally
        {
            if (ReferenceEquals(sourceCts, requestSourceCts))
            {
                sourceCts = null;
                sourceLoadPending = false;
            }

            requestSourceCts.Dispose();
        }
    }

    private void ConfigureLivePaletteTimer()
    {
        bool movingGradient = currentTheme.BackgroundKind == ThemeBackgroundKind.Gradient 
            && currentTheme.Effects.Any(effect =>
                effect.IsEnabled 
                && effect.Target == ThemeEffectTarget.Gradient 
                && effect.Kind is 
                    ThemeEffectKind.GradientFlow or 
                    ThemeEffectKind.GradientHueCycle or
                    ThemeEffectKind.GradientPulse or 
                    ThemeEffectKind.GradientRipple);
        bool movingVideo = currentTheme.BackgroundKind == ThemeBackgroundKind.Video 
            || currentTheme.BackgroundKind == ThemeBackgroundKind.WallpaperEngine 
            && IsVideoSource(currentTheme.Source);
        bool shouldRun = currentTheme.RealLiveEnabled && (movingGradient || movingVideo);

        if (!shouldRun)
        {
            StopLivePaletteTimer();

            return;
        }

        int interval = movingGradient
            ? Math.Max(500, currentTheme.RealLiveRefreshMilliseconds)
            : currentTheme.RealLiveRefreshMilliseconds;

        if (livePaletteTimer is not null && liveRefreshMilliseconds == interval)
        {
            if (!livePaletteTimer.IsRunning) livePaletteTimer.Start();

            return;
        }

        StopLivePaletteTimer();

        liveRefreshMilliseconds = interval;
        livePaletteTimer = Dispatcher.CreateTimer();
        livePaletteTimer.Interval = TimeSpan.FromMilliseconds(interval);
        livePaletteTimer.IsRepeating = true;
        livePaletteTimer.Tick += async (_, _) => await RefreshLivePaletteAsync();

        livePaletteTimer.Start();
    }

    private void StopLivePaletteTimer()
    {
        livePaletteTimer?.Stop();

        livePaletteTimer = null;
        liveRefreshMilliseconds = 0;
    }

    private async Task RefreshLivePaletteAsync()
    {
        if (Interlocked.CompareExchange(ref liveRefreshBusy, 1, 0) != 0) return;

        long requestGeneration = Volatile.Read(ref themeApplyGeneration);

        try
        {
            ThemeProfile snapshot = currentTheme;
            IReadOnlyList<ColorRgba> palette = snapshot.BackgroundKind == ThemeBackgroundKind.Gradient
                ? ThemeBackgroundPaletteService.CreateGradientFramePalette(snapshot, liveClock.Elapsed.TotalSeconds)
                : await ThemeBackgroundPaletteService.AnalyzeVideoFrameAsync(
                    snapshot, BackgroundVideo.PositionSeconds, CancellationToken.None);

            if (palette.Count == 0 || requestGeneration != Volatile.Read(ref themeApplyGeneration)) return;

            bool accepted = false;

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (requestGeneration != Volatile.Read(ref themeApplyGeneration) ||
                    !currentTheme.RealLiveEnabled ||
                    currentTheme.BackgroundKind != snapshot.BackgroundKind ||
                    !string.Equals(currentTheme.Source, snapshot.Source, StringComparison.Ordinal)) return;

                activeMediaPalette = palette;
                accepted = true;
            });

            if (!accepted || requestGeneration != Volatile.Read(ref themeApplyGeneration)) return;

            await ThemeAppearanceResolver.ApplyLatestAsync(
                snapshot,
                palette,
                forcePalette: snapshot.BackgroundKind == ThemeBackgroundKind.Gradient,
                animationDuration: snapshot.BackgroundKind == ThemeBackgroundKind.Gradient
                    ? TimeSpan.Zero
                    : TimeSpan.FromMilliseconds(Math.Clamp(snapshot.RealLiveRefreshMilliseconds * 1.55, 520, 1050)));
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Real Live palette update: {exception.Message}");
        }
        finally
        {
            Volatile.Write(ref liveRefreshBusy, 0);
        }
    }

    private async Task ApplyImageAsync(ThemeProfile profile, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(profile.Source)) return;

        float effectBlur = profile.Effects
            .Where(effect => effect.IsEnabled && effect.Kind == ThemeEffectKind.BackgroundBlur)
            .Select(effect => effect.BlurRadius)
            .DefaultIfEmpty(0f)
            .Max();
        float blurRadius = Math.Max(profile.ImageBlurRadius, effectBlur);

        if (profile.ImageColorEffects is null && blurRadius <= 0.1f)
        {
            BackgroundImage.Source = CreateImageSource(profile.Source);
            BackgroundImage.IsVisible = true;

            return;
        }

        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            LoadingIndicator.IsVisible = true;
            LoadingIndicator.IsRunning = true;
        });

        try
        {
            byte[] bytes = await ReadSourceBytesAsync(profile.Source, 30 * 1024 * 1024, token);
            byte[] processed = await Task.Run(
                async () => await ThemeImageProcessor.ProcessAsync(bytes, profile.ImageColorEffects, blurRadius, 960, token), token);
            
            token.ThrowIfCancellationRequested();

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                BackgroundImage.Source = ImageSource.FromStream(() => new MemoryStream(processed, writable: false));
                BackgroundImage.IsVisible = true;
            });
        }
        finally
        {
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                LoadingIndicator.IsVisible = false;
                LoadingIndicator.IsRunning = false;
            });
        }
    }

    private void ApplyVideo(ThemeProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.Source)) return;

        BackgroundVideo.StartTimeSeconds = profile.VideoStartSeconds;
        BackgroundVideo.EndTimeSeconds = profile.VideoEndSeconds;
        BackgroundVideo.Source = profile.Source;
        BackgroundVideo.IsMuted = profile.MuteVideo;
        BackgroundVideo.IsLooping = true;
        BackgroundVideo.IsVisible = true;

        ApplyMediaTransforms();

        BackgroundVideo.IsPlaying = IsLoaded;
    }

    private void ApplyMediaTransforms()
    {
        float width = MathF.Max(1f, (float)Root.Width);
        float height = MathF.Max(1f, (float)Root.Height);
        BackgroundImage.Aspect = currentTheme.ImageFillMode switch
        {
            "Contain" => Aspect.AspectFit,
            "Stretch" => Aspect.Fill,
            _ => Aspect.AspectFill
        };
        BackgroundImage.Scale = currentTheme.ImageScale;
        BackgroundImage.TranslationX = currentTheme.ImageOffsetX * width;
        BackgroundImage.TranslationY = currentTheme.ImageOffsetY * height;
        BackgroundVideo.Scale = currentTheme.VideoScale;
        BackgroundVideo.TranslationX = currentTheme.VideoOffsetX * width;
        BackgroundVideo.TranslationY = currentTheme.VideoOffsetY * height;
        YouTubeBackground.Scale = currentTheme.VideoScale;
        YouTubeBackground.TranslationX = currentTheme.VideoOffsetX * width;
        YouTubeBackground.TranslationY = currentTheme.VideoOffsetY * height;
    }

    private void ApplyYouTube(ThemeProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.Source)) return;

        string id = GetYouTubeVideoId(profile.Source);
        string origin = Uri.EscapeDataString(YouTubeWebView.ClientOrigin);
        string html = $"""
            <!doctype html><html><head>
            <meta name="viewport" content="width=device-width,initial-scale=1,maximum-scale=1">
            <meta name="referrer" content="strict-origin-when-cross-origin">
            </head>
            <body style="margin:0;background:#000;overflow:hidden">
            <iframe style="position:fixed;inset:0;width:100%;height:100%;border:0"
              src="https://www.youtube-nocookie.com/embed/{id}?autoplay=1&mute=1&controls=0&loop=1&playlist={id}&playsinline=1&rel=0&enablejsapi=1&origin={origin}"
              referrerpolicy="strict-origin-when-cross-origin"
              allow="autoplay; encrypted-media; picture-in-picture" allowfullscreen></iframe>
            </body></html>
            """;
        YouTubeBackground.Source = YouTubeBackground.CreateHtmlSource(html);
        YouTubeBackground.IsVisible = true;
    }

    private static ImageSource CreateImageSource(string source) =>
        IsHttpSource(source) ? ImageSource.FromUri(new Uri(source)) : ImageSource.FromFile(source);

    private static bool IsHttpSource(string source) =>
        Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https";

    private static bool IsVideoSource(string? source) =>
        !string.IsNullOrWhiteSpace(source) 
        && new[] { ".mp4", ".m4v", ".mov", ".webm", ".mkv", ".avi", ".wmv", ".mpeg", ".mpg" }
            .Contains(Path.GetExtension(source).ToLowerInvariant(), StringComparer.OrdinalIgnoreCase);

    private static async Task<byte[]> ReadSourceBytesAsync(string source, int maximumBytes, CancellationToken token)
    {
        if (!IsHttpSource(source))
        {
            FileInfo info = new(source);

            if (!info.Exists) throw new FileNotFoundException("Файл фона не найден.", source);
            if (info.Length > maximumBytes) throw new InvalidDataException("Файл фона слишком большой.");

            return await File.ReadAllBytesAsync(source, token);
        }

        using HttpResponseMessage response = await Http.GetAsync(source, HttpCompletionOption.ResponseHeadersRead, token);

        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength is long length && length > maximumBytes) throw new InvalidDataException("Файл фона слишком большой.");

        await using Stream input = await response.Content.ReadAsStreamAsync(token);
        using MemoryStream output = new();
        byte[] buffer = new byte[81920];
        int read;

        while ((read = await input.ReadAsync(buffer, token)) > 0)
        {
            if (output.Length + read > maximumBytes) throw new InvalidDataException("Файл фона слишком большой.");

            await output.WriteAsync(buffer.AsMemory(0, read), token);
        }

        return output.ToArray();
    }

    private static string GetYouTubeVideoId(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) || uri.Scheme is not ("http" or "https"))
            throw new ArgumentException("Укажите корректную ссылку YouTube.");

        string host = uri.Host.ToLowerInvariant();

        if (host is not ("youtube.com" or "www.youtube.com" or "m.youtube.com" or "youtu.be" or "www.youtu.be"))
            throw new ArgumentException("Для этого режима требуется ссылка YouTube.");

        string id = host.Contains("youtu.be", StringComparison.Ordinal)
            ? uri.AbsolutePath.Trim('/')
            : Regex.Match(uri.Query, @"(?:^|[?&])v=([A-Za-z0-9_-]{11})(?:&|$)").Groups[1].Value;

        if (id.Length == 0) id = Regex.Match(uri.AbsolutePath, @"/(?:embed|shorts|live)/([A-Za-z0-9_-]{11})").Groups[1].Value;
        if (!Regex.IsMatch(id, @"^[A-Za-z0-9_-]{11}$")) throw new ArgumentException("Не удалось определить идентификатор ролика.");
        
        return id;
    }

    private async void OnExternalPlaybackRequested(bool playing)
    {
        if (audioSourceKind == "video")
        {
            AudioMediaSource.IsPlaying = playing;

            return;
        }
        if (audioSourceKind == "youtube")
        {
            pendingYoutubePlayback = playing;

            if (!youtubeAudioReady) return;

            try
            {
                await YouTubeAudioSource.EvaluateJavaScriptAsync(playing ? "themePlay();" : "themePause();");
            }
            catch (Exception exception)
            {
                Debug.WriteLine($"YouTube audio command: {exception.Message}");
            }
        }
    }

    private async void OnExternalVolumeRequested(float volume)
    {
        if (audioSourceKind == "video")
        {
            AudioMediaSource.IsMuted = volume <= 0.001f;

            return;
        }
        if (audioSourceKind != "youtube" || !youtubeAudioReady) return;
        try
        {
            await YouTubeAudioSource.EvaluateJavaScriptAsync($"themeVolume({Math.Clamp(volume, 0f, 1f) * 100:0});");
        }
        catch (Exception exception) 
        { 
            Debug.WriteLine($"YouTube volume command: {exception.Message}"); 
        }
    }

    private async void OnYouTubeAudioNavigated(object? sender, WebNavigatedEventArgs e)
    {
        youtubeAudioReady = e.Result == WebNavigationResult.Success;

        if (!youtubeAudioReady || audioSourceKind != "youtube") return;

        try
        {
            await YouTubeAudioSource.EvaluateJavaScriptAsync(pendingYoutubePlayback ? "themePlay();" : "themePause();");
        }
        catch (Exception exception)
        {
           Debug.WriteLine($"YouTube audio initialization: {exception.Message}");
        }
    }

    private void ApplyYouTubeAudio(string url)
    {
        string id = GetYouTubeVideoId(url);
        string origin = YouTubeWebView.ClientOrigin;
        youtubeAudioReady = false;
        pendingYoutubePlayback = false;
        string html = $$$"""
            <!doctype html><html><head>
            <meta name="viewport" content="width=device-width,initial-scale=1">
            <meta name="referrer" content="strict-origin-when-cross-origin">
            <style>html,body,#player{margin:0;width:210px;height:210px;overflow:hidden;background:#000}</style>
            </head>
            <body><div id="player"></div>
            <script>
              var player;
              function onYouTubeIframeAPIReady(){
                player = new YT.Player('player', {
                  width:'210',height:'210',videoId:'{{{id}}}',
                  playerVars:{autoplay:0,controls:0,loop:1,playlist:'{{{id}}}',playsinline:1,
                    enablejsapi:1,origin:'{{{origin}}}'},
                  events:{onReady:function(event){
                    event.target.setVolume(100);
                    if(window.themeShouldPlay) event.target.playVideo();
                  }}
                });
              }
              window.themeShouldPlay = false;
              function themePlay(){ window.themeShouldPlay = true; if(player) player.playVideo(); }
              function themePause(){ window.themeShouldPlay = false; if(player) player.pauseVideo(); }
              function themeVolume(value){ if(player){ player.setVolume(value); if(value<=0) player.mute(); else player.unMute(); } }
            </script>
            <script src="https://www.youtube.com/iframe_api"></script></body></html>
            """;
        YouTubeAudioSource.Source = YouTubeAudioSource.CreateHtmlSource(html);
        YouTubeAudioSource.IsVisible = true;
    }

    private static bool IsYouTubeSource(string? source) =>
        !string.IsNullOrWhiteSpace(source) 
        && Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) 
        && uri.Scheme is "http" or "https" 
        && (uri.Host.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) 
        || uri.Host.Contains("youtu.be", StringComparison.OrdinalIgnoreCase));

    private void OnPlaybackChanged(object? sender, EventArgs e) =>
        SetAudioVisualization(AudioPlayer.CurrentTrack, AudioPlayer.SpectrumTrack, AudioPlayer.PlaybackPosition, AudioPlayer.IsPlaying);

    private void HookWindowLifecycle()
    {
        Window? window = Application.Current?.Windows.FirstOrDefault();

        if (window is null || ReferenceEquals(window, hookedWindow)) return;
        if (hookedWindow is not null) hookedWindow.Destroying -= OnWindowDestroying;

        hookedWindow = window;
        window.Destroying += OnWindowDestroying;
    }

    private void OnWindowDestroying(object? sender, EventArgs e)
    {
        StopLivePaletteTimer();

        try 
        { 
            BackgroundVideo.IsPlaying = false; 
        } catch { }
        try 
        {
            AudioMediaSource.IsPlaying = false; 
        } catch { }
        try 
        { 
            AudioPlayer.Shutdown(); 
        }
        catch (Exception exception) 
        { 
            Debug.WriteLine($"Audio shutdown: {exception.Message}"); 
        }
    }

    /// <summary>
    /// Resumes background audio when playback was previously requested.
    /// </summary>
    public void ResumeAudioIfRequested()
    {
        AudioPlayer.IsVisible = ShouldShowAudioPlayer;

        if (ThemeSettingsStore.Shared.AudioPlaybackRequested && audioSourceKind != "none" && !AudioPlayer.IsPlaying) AudioPlayer.Play();
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        HookWindowLifecycle();

        if ((currentTheme.BackgroundKind is ThemeBackgroundKind.Video or ThemeBackgroundKind.WallpaperEngine) 
            && BackgroundVideo.Source is not null) BackgroundVideo.IsPlaying = true;
        else if (currentTheme.BackgroundKind == ThemeBackgroundKind.YouTube) ApplyYouTube(currentTheme);

        if (audioSourceKind == "video" && AudioMediaSource.Source is not null)
        {
            AudioMediaSource.IsPlaying = true;

            AudioPlayer.SetExternalPlaybackState(true);
        }

        ResumeAudioIfRequested();
        AudioVisualizer.SetPlayback(AudioPlayer.PlaybackPosition, AudioPlayer.IsPlaying);
        ConfigureLivePaletteTimer();
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        StopLivePaletteTimer();

        BackgroundVideo.IsPlaying = false;
        AudioMediaSource.IsPlaying = false;

        if (currentTheme.BackgroundKind == ThemeBackgroundKind.YouTube) YouTubeBackground.Source = null;
        if (audioSourceKind == "youtube") YouTubeAudioSource.Source = null;

        AudioVisualizer.SetPlayback(AudioPlayer.PlaybackPosition, false);
    }

    private async void DisplayThemeError(string message)
    {
        try
        {
            Page? page = Application.Current?.Windows.FirstOrDefault()?.Page;

            if (page is not null) await page.DisplayAlertAsync("Фон темы", message, "Закрыть");
        }
        catch { }
    }
}
