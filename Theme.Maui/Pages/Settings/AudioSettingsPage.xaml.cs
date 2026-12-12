using ColorAnalysisLib.Models;
using System.Diagnostics;
using Theme.Maui.Controls;
using Theme.Maui.Services;
using ThemeAudio.Maui.Models;
using ThemeAudio.Maui.Services;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;

namespace Theme.Maui.Pages.Settings;

/// <summary>
/// Provides audio settings page functionality.
/// </summary>
public partial class AudioSettingsPage : ThemePage
{
    /// <summary>
    /// Prevents an embedded audio editor from creating an unused page background player.
    /// </summary>
    protected override bool SuppressThemeMedia => true;

    /// <summary>
    /// Keeps audio playback owned by the shared theme shell when this editor is embedded.
    /// </summary>
    protected override bool SuppressBackgroundAudioPlayback => true;

    private static readonly ThemeVisualizerKind[] Visualizers = Enum.GetValues<ThemeVisualizerKind>();
    private AudioTrackMetadata? track;
    private string? sourcePath;
    private string? localSourcePath;
    private bool loading;
    private bool isEmbedded;
    private bool inlineYouTubeReady;
    private string? inlineExternalKind;
    private readonly MediaFormatSettingsView audioFormats;
    private readonly IconChoiceGroup audioSourceMode;
    private readonly IconChoiceGroup visualizerStyle;
    private readonly IconChoiceGroup artworkPlacement;
    private string? inlinePlayerSource;
    private CancellationTokenSource? inlineLoadCts;
    private long previewLoadVersion;
    private bool isPickingAudio;
    private Action<AudioTrackMetadata?, AudioSpectrumTrack?, TimeSpan, bool>? visualizerSink;

    /// <summary>
    /// Registers the callback used to publish the current audio visualization state.
    /// </summary>
    public void SetVisualizerSink(Action<AudioTrackMetadata?, AudioSpectrumTrack?, TimeSpan, bool>? sink)
    {
        visualizerSink = sink;

        PublishVisualizerState();
    }

    /// <summary>
    /// Sends the current track, spectrum, playback position, and playback state to the registered visualizer callback.
    /// </summary>
    public void PublishVisualizerState()
    {
        visualizerSink?.Invoke(
            InlineAudioPlayer.CurrentTrack,
            InlineAudioPlayer.SpectrumTrack,
            InlineAudioPlayer.PlaybackPosition,
            InlineAudioPlayer.IsPlaying);
    }

    private void UpdateSourceDependentVisibility()
    {
        bool hasSource = IsYouTubeSource(sourcePath) || !string.IsNullOrWhiteSpace(sourcePath) && File.Exists(sourcePath);
        VisualizerSettingsPanel.IsVisible = hasSource;
        SpectrumSettingsPanel.IsVisible = hasSource;
        InlineAudioPlayer.IsVisible = hasSource;
    }

    /// <summary>
    /// Prepares this page for embedding inside AppearanceSettingsPage.
    /// </summary>
    public void SetEmbeddedMode()
    {
        if (isEmbedded) return;

        isEmbedded = true;
        sourcePath = null;
        localSourcePath = null;
        inlinePlayerSource = null;
        inlineExternalKind = null;
        InlineAudioPlayer.IsVisible = false;
        Theme = ThemeProfile.Default;
    }

    /// <summary>
    /// Executes the audio settings page operation.
    /// </summary>
    public AudioSettingsPage()
    {
        InitializeComponent();
        LoadSavedTheme();

        audioSourceMode = new IconChoiceGroup(
            ["Файл", "YouTube"],
            ["add-audio", "youtube"],
            columns: 2,
            compactHorizontal: true);
        visualizerStyle = new IconChoiceGroup(
            ["Столбцы", "Зеркало", "Волна", "Радиальный", "Точки", "Спектр", "Жидкость"],
            ["visualizer-bars", "visualizer-mirror", "visualizer-wave", "visualizer-radial",
             "visualizer-dots", "visualizer-spectrum", "visualizer-liquid"]);
        artworkPlacement = new IconChoiceGroup(
            ["Центр", "Слева", "Справа", "На весь фон"],
            ["artwork-center", "artwork-left", "artwork-right", "artwork-fill"], columns: 4);
        AudioSourceModeHost.Content = audioSourceMode;
        VisualizerStyleHost.Content = visualizerStyle;
        ArtworkPlacementHost.Content = artworkPlacement;

        InlineAudioPlayer.SetPageTitle("Аудиоплеер");
        InlineAudioPlayer.SetAudioMode(true);

        InlineAudioPlayer.IsVisible = false;

        SetVisualizerSink(SetAudioVisualization);

        InlineAudioPlayer.TrackChanged += _ => PublishVisualizerState();
        InlineAudioPlayer.SpectrumChanged += _ => PublishVisualizerState();
        InlineAudioPlayer.PlaybackChanged += (_, _) => PublishVisualizerState();
        InlineAudioPlayer.PlaybackIntentChanged += ThemeSettingsStore.Shared.SetAudioPlaybackRequested;
        InlineAudioPlayer.ExternalPlaybackRequested += OnInlineExternalPlaybackRequested;

        UpdateSourceDependentVisibility();

        InlineAudioPlayer.ExternalVolumeRequested += OnInlineExternalVolumeRequested;
        InlineYouTubeAudioSource.Navigated += OnInlineYouTubeAudioNavigated;
        audioFormats = new MediaFormatSettingsView("Поддерживаемые форматы аудио", "formats", Theme.AudioExtensions);
        AudioFormatsInlineHost.Content = audioFormats;
        audioFormats.EditRequested += async (_, _) => await EditAudioExtensionsAsync();
        AudioVisualizerSettings settings = Theme.AudioVisualizer.Normalize();
        ThemeProfile storedProfile = ThemeSettingsStore.Shared.CurrentTheme;
        string? savedAudioSource = storedProfile.BackgroundKind == ThemeBackgroundKind.Audio ? storedProfile.Source : storedProfile.BackgroundSources.Audio;
        localSourcePath = IsYouTubeSource(savedAudioSource) ? null : savedAudioSource;
        sourcePath = savedAudioSource;
        loading = true;
        audioSourceMode.SelectedIndex = IsYouTubeSource(savedAudioSource) ? 1 : 0;
        YouTubeSourceEntry.Text = IsYouTubeSource(savedAudioSource) ? savedAudioSource : null;
        YouTubeSourceEntry.IsVisible = audioSourceMode.SelectedIndex == 1;
        AudioFileSelector.IsVisible = audioSourceMode.SelectedIndex != 1;
        visualizerStyle.SelectedIndex = Array.IndexOf(Visualizers, settings.Kind);
        artworkPlacement.SelectedIndex = (int)settings.ArtworkPlacement;
        VisualizerEnabledSwitch.IsToggled = settings.IsEnabled;
        EmbedArtworkSwitch.IsToggled = settings.EmbedArtwork;
        ArtworkSizeSlider.Value = settings.ArtworkSize;
        ArtworkOpacitySlider.Value = settings.ArtworkOpacity;
        SensitivitySlider.Value = settings.Sensitivity;
        SmoothingSlider.Value = settings.Smoothing;
        HeightSlider.Value = settings.Height;
        BarWidthSlider.Value = settings.BarWidth;
        BandCountSlider.Value = settings.BandCount;
        loading = false;

        audioSourceMode.SelectionChanged += OnSourceModeChanged;
        YouTubeSourceEntry.TextChanged += OnYouTubeSourceChanged;
        visualizerStyle.SelectionChanged += _ => ApplySettings();
        artworkPlacement.SelectionChanged += _ => ApplySettings();
        VisualizerEnabledSwitch.Toggled += (_, _) => ApplySettings();
        EmbedArtworkSwitch.Toggled += (_, _) => ApplySettings();
        ArtworkSizeSlider.ValueChanged += (_, _) => ApplySettings();
        ArtworkOpacitySlider.ValueChanged += (_, _) => ApplySettings();
        SensitivitySlider.ValueChanged += (_, _) => ApplySettings();
        SmoothingSlider.ValueChanged += (_, _) => ApplySettings();
        HeightSlider.ValueChanged += (_, _) => ApplySettings();
        BarWidthSlider.ValueChanged += (_, _) => ApplySettings();
        BandCountSlider.ValueChanged += (_, _) => ApplySettings();

        if (!string.IsNullOrWhiteSpace(localSourcePath) && File.Exists(localSourcePath))
        {
            _ = LoadTrackPreviewAsync(localSourcePath);
            _ = SetInlineAudioPlayerSourceAsync(localSourcePath);
        }
        else if (IsYouTubeSource(savedAudioSource))
        {
            TrackTitleLabel.Text = "YouTube-аудио";
            TrackArtistLabel.Text = savedAudioSource;
            ArtworkStatusLabel.Text = "Воспроизведение через встроенный проигрыватель";

            _ = SetInlineAudioPlayerSourceAsync(savedAudioSource);
        }
    }

    /// <summary>
    /// Reloads the page controls from the current persisted theme settings.
    /// </summary>
    public void RefreshFromStore()
    {
        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;

        if (!isEmbedded) Theme = current;
        
        string? savedAudioSource = current.BackgroundKind == ThemeBackgroundKind.Audio ? current.Source : current.BackgroundSources.Audio;
        localSourcePath = IsYouTubeSource(savedAudioSource) ? null : savedAudioSource;
        sourcePath = savedAudioSource;
        track = null;

        loading = true;

        try
        {
            audioSourceMode.SelectedIndex = IsYouTubeSource(savedAudioSource) ? 1 : 0;
            YouTubeSourceEntry.Text = IsYouTubeSource(savedAudioSource) ? savedAudioSource : null;
            YouTubeSourceEntry.IsVisible = audioSourceMode.SelectedIndex == 1;
            AudioFileSelector.IsVisible = audioSourceMode.SelectedIndex != 1;

            audioFormats.SetExtensions(current.AudioExtensions);

            AudioVisualizerSettings settings = current.AudioVisualizer.Normalize();
            visualizerStyle.SelectedIndex = Array.IndexOf(Visualizers, settings.Kind);
            artworkPlacement.SelectedIndex = (int)settings.ArtworkPlacement;
            VisualizerEnabledSwitch.IsToggled = settings.IsEnabled;
            EmbedArtworkSwitch.IsToggled = settings.EmbedArtwork;
            ArtworkSizeSlider.Value = settings.ArtworkSize;
            ArtworkOpacitySlider.Value = settings.ArtworkOpacity;
            SensitivitySlider.Value = settings.Sensitivity;
            SmoothingSlider.Value = settings.Smoothing;
            HeightSlider.Value = settings.Height;
            BarWidthSlider.Value = settings.BarWidth;
            BandCountSlider.Value = settings.BandCount;
        }
        finally 
        { 
            loading = false; 
        }

        if (!string.IsNullOrWhiteSpace(localSourcePath) && File.Exists(localSourcePath))
        {
            _ = LoadTrackPreviewAsync(localSourcePath);
            _ = SetInlineAudioPlayerSourceAsync(localSourcePath);
        }
        else if (IsYouTubeSource(savedAudioSource))
        {
            TrackTitleLabel.Text = "YouTube-аудио";
            TrackArtistLabel.Text = savedAudioSource;
            ArtworkPreview.Source = ImageSource.FromFile("add_audio.png");
            ArtworkStatusLabel.Text = "Воспроизведение через встроенный проигрыватель";
            _ = SetInlineAudioPlayerSourceAsync(savedAudioSource);
        }
        else
        {
            TrackTitleLabel.Text = "Нажмите, чтобы выбрать аудиофайл";
            TrackArtistLabel.Text = "MP3, FLAC, WAV, AAC, MP4 и другие форматы";
            ArtworkPreview.Source = ImageSource.FromFile("add_audio.png");
            ArtworkStatusLabel.Text = "Выбор файла откроется по нажатию на карточку";
        }

        UpdateSourceDependentVisibility();
    }

    /// <summary>
    /// Activates the audio source currently stored in the theme profile.
    /// </summary>
    public void ActivateStoredSource()
    {
        if (ThemeSettingsStore.Shared.CurrentTheme.BackgroundKind != ThemeBackgroundKind.Audio 
            && !string.IsNullOrWhiteSpace(sourcePath)) ApplySettings();
    }

    private void OnSourceModeChanged(int selectedIndex)
    {
        if (loading) return;

        bool youtube = selectedIndex == 1;
        YouTubeSourceEntry.IsVisible = youtube;
        AudioFileSelector.IsVisible = !youtube;

        if (youtube)
        {
            if (IsYouTubeSource(YouTubeSourceEntry.Text))
            {
                sourcePath = YouTubeSourceEntry.Text!.Trim();
                _ = SetInlineAudioPlayerSourceAsync(sourcePath);

                ApplySettings();
            }
            else
            {
                sourcePath = null;
                _ = SetInlineAudioPlayerSourceAsync(null);

                StatusLabel.Text = "Вставьте корректную ссылку YouTube.";
            }
        }
        else
        {
            sourcePath = localSourcePath;
            _ = SetInlineAudioPlayerSourceAsync(sourcePath);

            if (!string.IsNullOrWhiteSpace(sourcePath)) ApplySettings();
        }

        UpdateSourceDependentVisibility();
    }

    private void OnYouTubeSourceChanged(object? sender, TextChangedEventArgs e)
    {
        if (loading || audioSourceMode.SelectedIndex != 1) return;
        if (!IsYouTubeSource(e.NewTextValue))
        {
            sourcePath = null;
            inlineExternalKind = null;
            _ = SetInlineAudioPlayerSourceAsync(null);

            UpdateSourceDependentVisibility();

            return;
        }

        sourcePath = e.NewTextValue!.Trim();
        _ = SetInlineAudioPlayerSourceAsync(sourcePath);

        ApplySettings();

        TrackTitleLabel.Text = "YouTube-аудио";
        TrackArtistLabel.Text = sourcePath;
        ArtworkPreview.Source = ImageSource.FromFile("add_audio.png");
        ArtworkStatusLabel.Text = "Воспроизведение через встроенный проигрыватель";
        EmbedArtworkSwitch.IsEnabled = false;
        EmbedArtworkSwitch.IsToggled = false;

        UpdateSourceDependentVisibility();
    }

    /// <summary>
    /// Clears the selected audio source and removes it from the active theme profile.
    /// </summary>
    public void ClearSelectedSource()
    {
        sourcePath = null;
        localSourcePath = null;
        inlinePlayerSource = null;
        track = null;

        Interlocked.Increment(ref previewLoadVersion);
        inlineLoadCts?.Cancel();
        inlineLoadCts?.Dispose();

        inlineLoadCts = null;
        inlineExternalKind = null;
        inlineYouTubeReady = false;

        InlineAudioVideoSource.IsPlaying = false;
        InlineAudioVideoSource.Source = null;
        InlineAudioVideoSource.IsVisible = false;
        InlineYouTubeAudioSource.Source = null;
        InlineAudioPlayer.IsVisible = false;
        _ = InlineAudioPlayer.SetTrackAsync(null);

        UpdateSourceDependentVisibility();

        loading = true;

        try
        {
            audioSourceMode.SelectedIndex = 0;
            YouTubeSourceEntry.Text = null;
            YouTubeSourceEntry.IsVisible = false;
            AudioFileSelector.IsVisible = true;
            TrackTitleLabel.Text = "Нажмите, чтобы выбрать аудиофайл";
            TrackArtistLabel.Text = "MP3, FLAC, WAV, AAC, MP4 и другие форматы";
            ArtworkStatusLabel.Text = "Выбор файла откроется по нажатию на карточку";
            ArtworkPreview.Source = ImageSource.FromFile("add_audio.png");
            EmbedArtworkSwitch.IsEnabled = false;
            EmbedArtworkSwitch.IsToggled = false;
        }
        finally 
        { 
            loading = false; 
        }

        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;
        bool activeAudio = current.BackgroundKind == ThemeBackgroundKind.Audio;

        ThemeSettingsStore.Shared.Save(current with
        {
            BackgroundSources = current.BackgroundSources.Set(ThemeBackgroundKind.Audio, null),
            BackgroundKind = activeAudio ? ThemeBackgroundKind.Solid : current.BackgroundKind,
            Source = activeAudio ? null : current.Source
        }, restoreSourceForBackgroundSwitch: false);

        if (!isEmbedded) Theme = ThemeSettingsStore.Shared.CurrentTheme;

        StatusLabel.Text = string.Empty;

        PublishVisualizerState();
    }

    private async void OnChooseAudioClicked(object? sender, EventArgs e)
    {
        if (isPickingAudio) return;

        isPickingAudio = true;

        try
        {
            ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;
            FileResult? file = await FilePicker.Default.PickAsync(MediaFilePickerOptions.Create("Выберите аудиофайл или MP4", current.AudioExtensions));

            if (file is null) return;

            string extension = Path.GetExtension(file.FileName);

            if (!current.AudioExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            {
                await DisplayAlertAsync("Формат файла", $"Разрешённые форматы: {string.Join(", ", current.AudioExtensions)}", "Закрыть");
               
                return;
            }

            string imported = await ThemeStorageService.Shared.ImportFileAsync(file);
            localSourcePath = imported;
            sourcePath = imported;
            inlinePlayerSource = null;

            UpdateSourceDependentVisibility();
            await LoadTrackPreviewAsync(imported);
            await SetInlineAudioPlayerSourceAsync(imported);

            ApplySettings();
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync("Аудиофайл", exception.Message, "Закрыть");
        }
        finally
        {
            isPickingAudio = false;
        }
    }

    private async Task LoadTrackPreviewAsync(string path)
    {
        long version = Interlocked.Increment(ref previewLoadVersion);
        track = null;

        try
        {
            AudioTrackMetadata metadata = await AudioMetadataReader.ReadAsync(path);

            if (version != Volatile.Read(ref previewLoadVersion)) return;

            track = metadata;
            TrackTitleLabel.Text = string.IsNullOrWhiteSpace(metadata.Title) ? Path.GetFileNameWithoutExtension(path) : metadata.Title;
            TrackArtistLabel.Text = string.IsNullOrWhiteSpace(metadata.Album) ? metadata.Artist : $"{metadata.Artist} · {metadata.Album}";

            if (metadata.HasArtwork)
            {
                byte[] artwork = metadata.ArtworkBytes!;
                ArtworkPreview.Source = ImageSource.FromStream(() => new MemoryStream(artwork, writable: false));
                ArtworkStatusLabel.Text = "Встроенная обложка найдена";
                EmbedArtworkSwitch.IsEnabled = true;
            }
            else
            {
                ArtworkPreview.Source = ImageSource.FromFile("add_audio.png");
                ArtworkStatusLabel.Text = "В этом файле нет встроенной обложки";
                EmbedArtworkSwitch.IsEnabled = false;
                EmbedArtworkSwitch.IsToggled = false;
            }
        }
        catch (Exception exception)
        {
            if (version != Volatile.Read(ref previewLoadVersion)) return;

            TrackTitleLabel.Text = Path.GetFileNameWithoutExtension(path);
            TrackArtistLabel.Text = "Локальный медиофайл";
            ArtworkPreview.Source = ImageSource.FromFile("add_audio.png");
            ArtworkStatusLabel.Text = "Метаданные недоступны для этого контейнера";
            EmbedArtworkSwitch.IsEnabled = false;
            EmbedArtworkSwitch.IsToggled = false;
            
            Debug.WriteLine($"Audio metadata: {exception.Message}");
        }
    }

    private async Task SetInlineAudioPlayerSourceAsync(string? source)
    {
        inlineLoadCts?.Cancel();
        inlineLoadCts?.Dispose();

        inlineLoadCts = new CancellationTokenSource();
        CancellationToken token = inlineLoadCts.Token;
        inlinePlayerSource = source;

        try
        {
            InlineAudioPlayer.SetAudioMode(true);
            UpdateSourceDependentVisibility();

            if (IsYouTubeSource(source))
            {
                string videoId = GetYouTubeVideoId(source!);
                inlineExternalKind = "youtube";

                InlineAudioPlayer.SetExternalTrack("YouTube-аудио", source!);

                InlineAudioVideoSource.IsPlaying = false;
                InlineAudioVideoSource.Source = null;
                InlineAudioVideoSource.IsVisible = false;
                inlineYouTubeReady = false;
                InlineYouTubeAudioSource.Source = InlineYouTubeAudioSource.CreateHtmlSource(BuildYouTubeAudioHtml(videoId));

                return;
            }

            inlineYouTubeReady = false;
            InlineYouTubeAudioSource.Source = null;

            if (!string.IsNullOrWhiteSpace(source) && File.Exists(source) && IsAudioVideoSource(source))
            {
                inlineExternalKind = "video";
                InlineAudioVideoSource.IsPlaying = false;
                InlineAudioVideoSource.Source = source;
                InlineAudioVideoSource.IsVisible = true;

                InlineAudioPlayer.SetExternalTrack(Path.GetFileName(source), Path.GetFileName(source), spectrumSourcePath: source);
            }
            else
            {
                inlineExternalKind = null;
                InlineAudioVideoSource.IsPlaying = false;
                InlineAudioVideoSource.Source = null;
                InlineAudioVideoSource.IsVisible = false;

                await InlineAudioPlayer.SetTrackAsync(!string.IsNullOrWhiteSpace(source) && File.Exists(source) ? source : null, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Expected when a newer file selection supersedes this one.
        }
        catch (Exception exception)
        {
            if (!token.IsCancellationRequested)
            {
                StatusLabel.Text = $"Не удалось загрузить аудио: {exception.Message}";

                Debug.WriteLine($"Inline audio source: {exception}");
            }
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                UpdateSourceDependentVisibility();
                PublishVisualizerState();
            }
        }
    }

    private async void OnInlineExternalPlaybackRequested(bool playing)
    {
        if (inlineExternalKind == "video")
        {
            InlineAudioVideoSource.IsPlaying = playing;

            return;
        }

        if (inlineExternalKind != "youtube" || !inlineYouTubeReady) return;

        try
        {
            await InlineYouTubeAudioSource.EvaluateJavaScriptAsync(playing ? "themePlay();" : "themePause();");
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Inline YouTube audio: {exception.Message}");
        }
    }

    private async void OnInlineExternalVolumeRequested(float volume)
    {
        if (inlineExternalKind == "video")
        {
            InlineAudioVideoSource.IsMuted = volume <= 0.001f;

            return;
        }

        if (inlineExternalKind != "youtube" || !inlineYouTubeReady) return;

        try
        {
            await InlineYouTubeAudioSource.EvaluateJavaScriptAsync($"themeVolume({Math.Clamp(volume, 0f, 1f) * 100:0});");
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Inline YouTube volume: {exception.Message}");
        }
    }

    private async void OnInlineYouTubeAudioNavigated(object? sender, WebNavigatedEventArgs e)
    {
        inlineYouTubeReady = e.Result == WebNavigationResult.Success;

        if (!inlineYouTubeReady) return;

        try
        {
            await InlineYouTubeAudioSource.EvaluateJavaScriptAsync($"themeVolume({InlineAudioPlayer.CurrentVolume * 100:0});");

            if (InlineAudioPlayer.IsPlaying) await InlineYouTubeAudioSource.EvaluateJavaScriptAsync("themePlay();");
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Inline YouTube ready: {exception.Message}");
        }
    }

    /// <summary>
    /// Stops and releases audio resources owned by the embedded audio settings page.
    /// </summary>
    public void ShutdownAudio()
    {
        inlineLoadCts?.Cancel();
        Interlocked.Increment(ref previewLoadVersion);

        try 
        { 
            InlineAudioPlayer.Shutdown(); 
        } catch { }
        try 
        { 
            InlineAudioVideoSource.IsPlaying = false; 
        } catch { }
        try 
        { 
            InlineAudioVideoSource.Source = null; 
        } catch { }
        try 
        { 
            InlineYouTubeAudioSource.Source = null; 
        } catch { }

        inlineYouTubeReady = false;
        inlineExternalKind = null;
    }

    private static bool IsAudioVideoSource(string source) =>
        Path.GetExtension(source).ToLowerInvariant() is ".mp4" or ".m4v" or ".mov" or ".webm" or ".mkv" or ".avi" or ".wmv";

    private static string GetYouTubeVideoId(string source)
    {
        if (!Uri.TryCreate(source, UriKind.Absolute, out Uri? uri)) throw new ArgumentException("Укажите корректную ссылку YouTube.");

        string host = uri.Host.ToLowerInvariant();
        string id = host.Contains("youtu.be", StringComparison.Ordinal)
            ? uri.AbsolutePath.Trim('/')
            : uri.Query.TrimStart('?').Split('&')
                .Select(part => part.Split('=', 2))
                .Where(part => part.Length == 2 && part[0] == "v")
                .Select(part => Uri.UnescapeDataString(part[1]))
                .FirstOrDefault() ?? string.Empty;

        if (id.Length == 0)
        {
            string[] segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            int index = Array.FindIndex(segments, segment => segment is "embed" or "shorts" or "live");

            if (index >= 0 && index + 1 < segments.Length) id = segments[index + 1];
        }

        if (id.Length != 11 || !id.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-'))
            throw new ArgumentException("Не удалось определить идентификатор ролика YouTube.");

        return id;
    }

    private static string BuildYouTubeAudioHtml(string videoId)
    {
        const string template = """
            <!doctype html><html><head>
            <meta name="viewport" content="width=device-width,initial-scale=1">
            <meta name="referrer" content="strict-origin-when-cross-origin">
            <style>html,body,#player{margin:0;width:2px;height:2px;overflow:hidden;background:transparent}</style>
            </head>
            <body><div id="player"></div><script>
              var player;
              window.themeShouldPlay=false;
              function onYouTubeIframeAPIReady(){
                player=new YT.Player('player',{width:'2',height:'2',videoId:'__VIDEO_ID__',
                  playerVars:{autoplay:0,controls:0,loop:1,playlist:'__VIDEO_ID__',playsinline:1,
                    enablejsapi:1,origin:'__CLIENT_ORIGIN__'},
                  events:{onReady:function(e){if(window.themeShouldPlay)e.target.playVideo();}}});
              }
              function themePlay(){window.themeShouldPlay=true;if(player)player.playVideo();}
              function themePause(){window.themeShouldPlay=false;if(player)player.pauseVideo();}
              function themeVolume(value){if(player){player.setVolume(value);if(value<=0)player.mute();else player.unMute();}}
            </script><script src="https://www.youtube.com/iframe_api"></script></body></html>
            """;

        return template
            .Replace("__VIDEO_ID__", videoId, StringComparison.Ordinal)
            .Replace("__CLIENT_ORIGIN__", YouTubeWebView.ClientOrigin, StringComparison.Ordinal);
    }

    private AudioVisualizerSettings BuildSettings() => new AudioVisualizerSettings()
    {
        IsEnabled = VisualizerEnabledSwitch.IsToggled,
        Kind = visualizerStyle.SelectedIndex >= 0 ? Visualizers[visualizerStyle.SelectedIndex] : ThemeVisualizerKind.Bars,
        EmbedArtwork = EmbedArtworkSwitch.IsEnabled && EmbedArtworkSwitch.IsToggled,
        ArtworkPlacement = artworkPlacement.SelectedIndex >= 0
            ? (AudioArtworkPlacement)artworkPlacement.SelectedIndex 
            : AudioArtworkPlacement.Center,
        ArtworkSize = (float)ArtworkSizeSlider.Value,
        ArtworkOpacity = (float)ArtworkOpacitySlider.Value,
        Sensitivity = (float)SensitivitySlider.Value,
        Smoothing = (float)SmoothingSlider.Value,
        Height = (float)HeightSlider.Value,
        BarWidth = (float)BarWidthSlider.Value,
        BandCount = (int)Math.Round(BandCountSlider.Value)
    }.Normalize();

    private void ApplySettings()
    {
        if (loading) return;
        if (audioSourceMode.SelectedIndex == 1)
        {
            if (!IsYouTubeSource(YouTubeSourceEntry.Text)) return;

            sourcePath = YouTubeSourceEntry.Text!.Trim();
        }
        else sourcePath = localSourcePath;

        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;

        if (string.IsNullOrWhiteSpace(sourcePath) && current.BackgroundKind != ThemeBackgroundKind.Audio)
        {
            StatusLabel.Text = "Выберите локальный файл или вставьте ссылку YouTube.";

            return;
        }

        AudioVisualizerSettings settings = BuildSettings();
        ThemeProfile updated = current with
        {
            Name = "Аудиотема",
            BackgroundKind = ThemeBackgroundKind.Audio,
            Source = sourcePath,
            AudioVisualizer = settings,
            Visualizer = settings.Kind
        };

        ThemeSettingsStore.Shared.Save(updated, restoreSourceForBackgroundSwitch: false);

        if (!isEmbedded) Theme = ThemeSettingsStore.Shared.CurrentTheme;

        StatusLabel.Text = "Аудионастройки применены автоматически.";
    }

    private async Task EditAudioExtensionsAsync()
    {
        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;
        string? value = await DisplayPromptAsync(
            "Форматы аудио",
            "Введите расширения через запятую. MP4 можно использовать как источник аудиодорожки.",
            initialValue: string.Join(", ", current.AudioExtensions),
            maxLength: 300);

        if (value is null) return;

        string[] extensions = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(item => item.StartsWith('.') ? item.ToLowerInvariant() : "." + item.ToLowerInvariant())
            .Where(item => item.Length is > 1 and <= 12 && item.Skip(1).All(char.IsLetterOrDigit))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(40)
            .ToArray();

        if (extensions.Length == 0)
        {
            await DisplayAlertAsync("Форматы аудио", "Добавьте хотя бы одно корректное расширение.", "Закрыть");

            return;
        }

        ThemeSettingsStore.Shared.Save(current with { AudioExtensions = extensions });

        if (!isEmbedded) Theme = ThemeSettingsStore.Shared.CurrentTheme;

        audioFormats.SetExtensions(extensions);

        StatusLabel.Text = "Список форматов обновлён.";
    }

    private static bool IsYouTubeSource(string? source) => !string.IsNullOrWhiteSpace(source) 
        && Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) 
        && uri.Scheme is "http" or "https" 
        && (uri.Host.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) 
            || uri.Host.Contains("youtu.be", StringComparison.OrdinalIgnoreCase));

    private void OnArtworkSizeChanged(object? sender, ValueChangedEventArgs e)
    {
        ArtworkSizeValue.Text = $"{e.NewValue:P0}";

        ApplySettings();
    }

    private void OnArtworkOpacityChanged(object? sender, ValueChangedEventArgs e)
    {
        ArtworkOpacityValue.Text = $"{e.NewValue:P0}";

        ApplySettings();
    }

    private void OnSensitivityChanged(object? sender, ValueChangedEventArgs e)
    {
        SensitivityValue.Text = $"{e.NewValue:0.0}×";

        ApplySettings();
    }

    private void OnSmoothingChanged(object? sender, ValueChangedEventArgs e)
    {
        SmoothingValue.Text = $"{e.NewValue:P0}";

        ApplySettings();
    }

    private void OnHeightChanged(object? sender, ValueChangedEventArgs e)
    {
        HeightValue.Text = $"{e.NewValue:P0}";

        ApplySettings();
    }

    private void OnBarWidthChanged(object? sender, ValueChangedEventArgs e)
    {
        BarWidthValue.Text = $"{e.NewValue:P0}";

        ApplySettings();
    }

    private void OnBandCountChanged(object? sender, ValueChangedEventArgs e)
    {
        BandCountValue.Text = $"{(int)Math.Round(e.NewValue)}";

        ApplySettings();
    }
}
