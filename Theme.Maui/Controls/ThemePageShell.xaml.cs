using System.Text.RegularExpressions;
using System.Diagnostics;
using ColorAnalysisLib.Models;
using ColorCoreLib.Models;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;
using ThemeEffects.Maui.Services;
using ThemeAudio.Maui.Controls;
using ThemeAudio.Maui.Models;
using ThemeAudio.Maui.Services;
using Theme.Maui.Services;

namespace Theme.Maui.Controls;

public partial class ThemePageShell : ContentView
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private CancellationTokenSource? sourceCts;
    private ThemeProfile currentTheme = ThemeProfile.Default;
    private bool hasAppliedTheme;
    private string audioSourceKind = "none";
    private bool youtubeAudioReady;
    private bool pendingYoutubePlayback;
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

    public View? Body
    {
        get => PageContent.Content;
        set => PageContent.Content = value;
    }

    public void SetPageTitle(string? title) => AudioPlayer.SetPageTitle(title);

    private bool ShouldShowAudioPlayer =>
        !SuppressBackgroundAudioPlayback &&
        (headerVisible ||
         currentTheme.BackgroundKind == ThemeBackgroundKind.Audio ||
         !string.IsNullOrWhiteSpace(currentTheme.BackgroundSources.Audio));

    public void SetHeaderVisible(bool visible)
    {
        headerVisible = visible;
        AudioPlayer.IsVisible = ShouldShowAudioPlayer;
    }

    public void SetAudioVisualization(
        AudioTrackMetadata? track, AudioSpectrumTrack? spectrum, TimeSpan position, bool isPlaying)
    {
        if (!Microsoft.Maui.ApplicationModel.MainThread.IsMainThread)
        {
            Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(
                () => SetAudioVisualization(track, spectrum, position, isPlaying));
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

    public async Task ApplyThemeAsync(ThemeProfile profile, CancellationToken cancellationToken = default)
    {
        ThemeProfile nextTheme = profile.Normalize();
        bool resumeRequestedPlayback = ThemeSettingsStore.Shared.AudioPlaybackRequested;
        bool reloadSource = !hasAppliedTheme ||
            nextTheme.BackgroundKind != currentTheme.BackgroundKind ||
            !string.Equals(nextTheme.Source, currentTheme.Source, StringComparison.Ordinal) ||
            (nextTheme.BackgroundKind == ThemeBackgroundKind.Image &&
             (!Equals(nextTheme.ImageColorEffects, currentTheme.ImageColorEffects) ||
              nextTheme.ImageBlurRadius != currentTheme.ImageBlurRadius ||
            nextTheme.ImageFillMode != currentTheme.ImageFillMode ||
            nextTheme.ImageAutoAdaptEnabled != currentTheme.ImageAutoAdaptEnabled ||
              !nextTheme.Effects.Where(effect => effect.Kind == ThemeEffectKind.BackgroundBlur)
                  .SequenceEqual(currentTheme.Effects.Where(effect => effect.Kind == ThemeEffectKind.BackgroundBlur))));

        bool realLiveTurnedOff = currentTheme.RealLiveEnabled && !nextTheme.RealLiveEnabled;
        if (realLiveTurnedOff)
            activeMediaPalette = baseMediaPalette;

        currentTheme = nextTheme;
        if (reloadSource)
        {
            activeMediaPalette = [];
            baseMediaPalette = [];
            StopLivePaletteTimer();
        }
        ThemeAppearanceResolver.Apply(currentTheme, activeMediaPalette);
        ApplyMediaTransforms();
        EffectsLayer.SetProfile(currentTheme);
        ThemeOverlay.Opacity = currentTheme.BackgroundKind == ThemeBackgroundKind.Image
            ? currentTheme.ImageOverlayOpacity
            : currentTheme.OverlayOpacity;
        AudioVisualizer.SetSettings(currentTheme.AudioVisualizer);
        AudioVisualizer.IsVisible = currentTheme.BackgroundKind == ThemeBackgroundKind.Audio &&
                                    currentTheme.AudioVisualizer.IsEnabled;
        AudioPlayer.SetAudioMode(currentTheme.BackgroundKind == ThemeBackgroundKind.Audio);
        AudioPlayer.IsVisible = ShouldShowAudioPlayer;
        if (SuppressBackgroundAudioPlayback)
            AudioPlayer.IsVisible = false;

        if (!reloadSource)
        {
            if (currentTheme.BackgroundKind is ThemeBackgroundKind.Video or ThemeBackgroundKind.WallpaperEngine)
            {
                BackgroundVideo.IsMuted = currentTheme.MuteVideo;
                BackgroundVideo.StartTimeSeconds = currentTheme.VideoStartSeconds;
                BackgroundVideo.EndTimeSeconds = currentTheme.VideoEndSeconds;
            }
            ConfigureLivePaletteTimer();
            if (resumeRequestedPlayback && audioSourceKind != "none" && !AudioPlayer.IsPlaying)
                AudioPlayer.Play();
            AudioVisualizer.SetPlayback(AudioPlayer.PlaybackPosition, AudioPlayer.IsPlaying);
            return;
        }

        hasAppliedTheme = true;
        sourceCts?.Cancel();
        sourceCts?.Dispose();
        sourceCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        CancellationToken token = sourceCts.Token;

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
            switch (currentTheme.BackgroundKind)
            {
                case ThemeBackgroundKind.Image:
                    await ApplyImageAsync(currentTheme, token);
                    break;
                case ThemeBackgroundKind.WallpaperEngine:
                    if (IsVideoSource(currentTheme.Source))
                        ApplyVideo(currentTheme);
                    else
                        await ApplyImageAsync(currentTheme, token);
                    break;
                case ThemeBackgroundKind.Video:
                    ApplyVideo(currentTheme);
                    break;
                case ThemeBackgroundKind.YouTube:
                    ApplyYouTube(currentTheme);
                    break;
                case ThemeBackgroundKind.Audio:
                    AudioVisualizer.SetSettings(currentTheme.AudioVisualizer);
                    if (SuppressBackgroundAudioPlayback) break;
                    if (IsYouTubeSource(currentTheme.Source))
                    {
                        audioSourceKind = "youtube";
                        AudioPlayer.SetExternalTrack("YouTube-аудио", currentTheme.Source!);
                        ApplyYouTubeAudio(currentTheme.Source!);
                        pendingYoutubePlayback = false;
                        if (resumeRequestedPlayback) AudioPlayer.Play();
                    }
                    else if (IsVideoSource(currentTheme.Source))
                    {
                        audioSourceKind = "video";
                        AudioTrackMetadata? videoMetadata = null;
                        try { videoMetadata = await AudioMetadataReader.ReadAsync(currentTheme.Source!); }
                        catch (Exception exception) { System.Diagnostics.Debug.WriteLine($"MP4 metadata: {exception.Message}"); }
                        AudioPlayer.SetExternalTrack(
                            Path.GetFileName(currentTheme.Source) ?? "MP4",
                            "MP4 · аудиодорожка",
                            videoMetadata);
                        AudioMediaSource.Source = currentTheme.Source;
                        AudioMediaSource.IsMuted = false;
                        AudioMediaSource.IsLooping = true;
                        AudioMediaSource.IsVisible = true;
                        AudioMediaSource.IsPlaying = false;
                        if (resumeRequestedPlayback) AudioPlayer.Play();
                    }
                    else if (!string.IsNullOrWhiteSpace(currentTheme.Source))
                    {
                        audioSourceKind = "file";
                        await AudioPlayer.SetTrackAsync(currentTheme.Source, token);
                        if (!token.IsCancellationRequested && resumeRequestedPlayback) AudioPlayer.Play();
                    }
                    break;
            }

            // In non-audio background modes keep the previously selected local audio available
            // in the collapsible header player, but never start playback automatically.
            if (!SuppressBackgroundAudioPlayback &&
                currentTheme.BackgroundKind != ThemeBackgroundKind.Audio &&
                !string.IsNullOrWhiteSpace(currentTheme.BackgroundSources.Audio))
            {
                string savedAudio = currentTheme.BackgroundSources.Audio;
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
            System.Diagnostics.Debug.WriteLine($"Theme source error: {exception}");
            await MainThread.InvokeOnMainThreadAsync(() => DisplayThemeError(exception.Message));
        }

        if (!token.IsCancellationRequested &&
(currentTheme.BackgroundKind is ThemeBackgroundKind.Image or ThemeBackgroundKind.Video or
                ThemeBackgroundKind.YouTube or ThemeBackgroundKind.Audio or ThemeBackgroundKind.WallpaperEngine))
        {
            try
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    LoadingIndicator.IsVisible = true;
                    LoadingIndicator.IsRunning = true;
                });
                baseMediaPalette = await ThemeBackgroundPaletteService.AnalyzeAsync(currentTheme, token);
                activeMediaPalette = baseMediaPalette;
                token.ThrowIfCancellationRequested();
                await MainThread.InvokeOnMainThreadAsync(() =>
                    ThemeAppearanceResolver.Apply(currentTheme, activeMediaPalette));
            }
            catch (OperationCanceledException) { }
            catch (Exception exception)
            {
                activeMediaPalette = [];
                baseMediaPalette = [];
                System.Diagnostics.Debug.WriteLine($"Background palette analysis: {exception.Message}");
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
        if (ThemeSettingsStore.Shared.AudioPlaybackRequested &&
            audioSourceKind != "none" &&
            !AudioPlayer.IsPlaying)
            AudioPlayer.Play();
        ConfigureLivePaletteTimer();
    }

    private void ConfigureLivePaletteTimer()
    {
        bool movingGradient = currentTheme.BackgroundKind == ThemeBackgroundKind.Gradient &&
            currentTheme.Effects.Any(effect =>
                effect.IsEnabled &&
                effect.Target == ThemeEffectTarget.Gradient &&
                effect.Kind is ThemeEffectKind.GradientFlow or ThemeEffectKind.GradientHueCycle or
                    ThemeEffectKind.GradientPulse or ThemeEffectKind.GradientRipple);
        bool movingVideo = currentTheme.BackgroundKind == ThemeBackgroundKind.Video ||
            currentTheme.BackgroundKind == ThemeBackgroundKind.WallpaperEngine &&
            IsVideoSource(currentTheme.Source);
        bool shouldRun = currentTheme.RealLiveEnabled && (movingGradient || movingVideo);

        if (!shouldRun)
        {
            StopLivePaletteTimer();
            return;
        }

        int interval = currentTheme.RealLiveRefreshMilliseconds;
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
        if (Interlocked.CompareExchange(ref liveRefreshBusy, 1, 0) != 0)
            return;

        try
        {
            ThemeProfile snapshot = currentTheme;
            IReadOnlyList<ColorRgba> palette = snapshot.BackgroundKind == ThemeBackgroundKind.Gradient
                ? ThemeBackgroundPaletteService.CreateGradientFramePalette(snapshot, liveClock.Elapsed.TotalSeconds)
                : await ThemeBackgroundPaletteService.AnalyzeVideoFrameAsync(
                    snapshot, BackgroundVideo.PositionSeconds, CancellationToken.None);

            if (palette.Count == 0) return;
            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (!currentTheme.RealLiveEnabled ||
                    currentTheme.BackgroundKind != snapshot.BackgroundKind ||
                    !string.Equals(currentTheme.Source, snapshot.Source, StringComparison.Ordinal))
                    return;

                activeMediaPalette = palette;
                ThemeAppearanceResolver.Apply(
                    currentTheme,
                    activeMediaPalette,
                    forcePalette: snapshot.BackgroundKind == ThemeBackgroundKind.Gradient,
                    animationDuration: TimeSpan.FromMilliseconds(
                        Math.Clamp(snapshot.RealLiveRefreshMilliseconds * 1.55, 520, 1050)));
            });
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"Real Live palette update: {exception.Message}");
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
                async () => await ThemeImageProcessor.ProcessAsync(
                    bytes, profile.ImageColorEffects, blurRadius, 960, token), token);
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
        string html = $"""
            <!doctype html><html><head><meta name="viewport" content="width=device-width,initial-scale=1,maximum-scale=1"></head>
            <body style="margin:0;background:#000;overflow:hidden">
            <iframe style="position:fixed;inset:0;width:100%;height:100%;border:0"
              src="https://www.youtube-nocookie.com/embed/{id}?autoplay=1&mute=1&controls=0&loop=1&playlist={id}&playsinline=1&rel=0"
              allow="autoplay; encrypted-media; picture-in-picture" allowfullscreen></iframe>
            </body></html>
            """;
        YouTubeBackground.Source = new HtmlWebViewSource { Html = html };
        YouTubeBackground.IsVisible = true;
    }

    private static ImageSource CreateImageSource(string source) =>
        IsHttpSource(source) ? ImageSource.FromUri(new Uri(source)) : ImageSource.FromFile(source);

    private static bool IsHttpSource(string source) =>
        Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https";

    private static bool IsVideoSource(string? source) =>
        !string.IsNullOrWhiteSpace(source) &&
        new[] { ".mp4", ".m4v", ".mov", ".webm", ".mkv", ".avi", ".wmv", ".mpeg", ".mpg" }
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
        if (response.Content.Headers.ContentLength is long length && length > maximumBytes)
            throw new InvalidDataException("Файл фона слишком большой.");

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
        if (id.Length == 0)
            id = Regex.Match(uri.AbsolutePath, @"/(?:embed|shorts|live)/([A-Za-z0-9_-]{11})").Groups[1].Value;
        if (!Regex.IsMatch(id, @"^[A-Za-z0-9_-]{11}$"))
            throw new ArgumentException("Не удалось определить идентификатор ролика.");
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
                System.Diagnostics.Debug.WriteLine($"YouTube audio command: {exception.Message}");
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
        catch (Exception exception) { System.Diagnostics.Debug.WriteLine($"YouTube volume command: {exception.Message}"); }
    }

    private async void OnYouTubeAudioNavigated(object? sender, WebNavigatedEventArgs e)
    {
        youtubeAudioReady = e.Result == WebNavigationResult.Success;
        if (!youtubeAudioReady || audioSourceKind != "youtube") return;
        try
        {
            await YouTubeAudioSource.EvaluateJavaScriptAsync(
                pendingYoutubePlayback ? "themePlay();" : "themePause();");
        }
        catch (Exception exception)
        {
            System.Diagnostics.Debug.WriteLine($"YouTube audio initialization: {exception.Message}");
        }
    }

    private void ApplyYouTubeAudio(string url)
    {
        string id = GetYouTubeVideoId(url);
        youtubeAudioReady = false;
        pendingYoutubePlayback = false;
        string html = $$$"""
            <!doctype html><html><head><meta name="viewport" content="width=device-width,initial-scale=1">
            <style>html,body,#player{margin:0;width:210px;height:210px;overflow:hidden;background:#000}</style></head>
            <body><div id="player"></div>
            <script>
              var player;
              function onYouTubeIframeAPIReady(){
                player = new YT.Player('player', {
                  width:'210',height:'210',videoId:'{{{id}}}',
                  playerVars:{autoplay:0,controls:0,loop:1,playlist:'{{{id}}}',playsinline:1},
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
        YouTubeAudioSource.Source = new HtmlWebViewSource { Html = html };
        YouTubeAudioSource.IsVisible = true;
    }

    private static bool IsYouTubeSource(string? source) =>
        !string.IsNullOrWhiteSpace(source) &&
        Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) &&
        uri.Scheme is "http" or "https" &&
        (uri.Host.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) ||
         uri.Host.Contains("youtu.be", StringComparison.OrdinalIgnoreCase));

    private void OnPlaybackChanged(object? sender, EventArgs e) =>
        SetAudioVisualization(AudioPlayer.CurrentTrack, AudioPlayer.SpectrumTrack,
            AudioPlayer.PlaybackPosition, AudioPlayer.IsPlaying);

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
        try { BackgroundVideo.IsPlaying = false; } catch { }
        try { AudioMediaSource.IsPlaying = false; } catch { }
        try { AudioPlayer.Shutdown(); }
        catch (Exception exception) { System.Diagnostics.Debug.WriteLine($"Audio shutdown: {exception.Message}"); }
    }

    public void ResumeAudioIfRequested()
    {
        AudioPlayer.IsVisible = ShouldShowAudioPlayer;
        if (ThemeSettingsStore.Shared.AudioPlaybackRequested &&
            audioSourceKind != "none" &&
            !AudioPlayer.IsPlaying)
            AudioPlayer.Play();
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        HookWindowLifecycle();
        if ((currentTheme.BackgroundKind is ThemeBackgroundKind.Video or ThemeBackgroundKind.WallpaperEngine) &&
            BackgroundVideo.Source is not null)
            BackgroundVideo.IsPlaying = true;
        else if (currentTheme.BackgroundKind == ThemeBackgroundKind.YouTube)
            ApplyYouTube(currentTheme);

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
        if (currentTheme.BackgroundKind == ThemeBackgroundKind.YouTube)
            YouTubeBackground.Source = null;
        if (audioSourceKind == "youtube")
            YouTubeAudioSource.Source = null;
        // ThemeAudioPlayerView handles its own unload and pauses only an active native player.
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