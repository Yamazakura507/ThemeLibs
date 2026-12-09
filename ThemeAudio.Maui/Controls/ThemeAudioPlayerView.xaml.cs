using ColorAnalysisLib.Models;
using ColorAnalysisLib.Services;
using Plugin.Maui.Audio;
using ThemeAudio.Maui.Models;
using ThemeAudio.Maui.Services;
using System.Diagnostics;

namespace ThemeAudio.Maui.Controls;

/// <summary>
/// Reusable audio player with playlist, seek, volume, repeat, metadata and embedded album art.
/// </summary>
public partial class ThemeAudioPlayerView : ContentView
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private readonly List<string> playlist = [];
    private CancellationTokenSource? loadCts;
    private IAudioPlayer? player;
    private Stream? playerStream;
    private IDispatcherTimer? positionTimer;
    private bool updatingPosition;
    private bool repeatEnabled;
    private bool audioMode;
    private bool playerExpanded;
    private bool playerManuallyCollapsed;
    private bool isMuted;
    private double lastVolume = 0.8;
    private long loadVersion;
    private int currentIndex = -1;
    private string? cachedRemotePath;
    private bool externalPlayback;
    private bool externalPlaying;
    private double externalElapsed;

    public ThemeAudioPlayerView()
    {
        InitializeComponent();

        positionTimer = Dispatcher.CreateTimer();
        positionTimer.Interval = TimeSpan.FromMilliseconds(33);
        positionTimer.Tick += OnPositionTick;
        Unloaded += OnUnloaded;
    }

    public event EventHandler? PlaybackChanged;
    public event Action<bool>? PlaybackIntentChanged;
    public event Action<bool>? ExternalPlaybackRequested;
    public event Action<AudioTrackMetadata?>? TrackChanged;
    public event Action<AudioSpectrumTrack?>? SpectrumChanged;
    public event Action<float>? ExternalVolumeRequested;

    public AudioTrackMetadata? CurrentTrack { get; private set; }
    public AudioSpectrumTrack? SpectrumTrack { get; private set; }
    public TimeSpan PlaybackPosition => TimeSpan.FromSeconds(Math.Max(0, externalPlayback ? externalElapsed : player?.CurrentPosition ?? 0));
    public bool IsPlaying => externalPlayback ? externalPlaying : player?.IsPlaying == true;
    public float CurrentVolume => isMuted ? 0f : (float)VolumeSlider.Value;
    public bool HasArtwork => CurrentTrack?.HasArtwork == true;

    public void SetPageTitle(string? title) => PageTitleLabel.Text = string.IsNullOrWhiteSpace(title) ? "Приложение" : title;

    public void SetAudioMode(bool enabled)
    {
        audioMode = enabled;

        if (enabled)
        {
            playerManuallyCollapsed = false;
            playerExpanded = true;
        }
        else if (!playerManuallyCollapsed && (CurrentTrack is not null || externalPlayback))
        {
            playerExpanded = true;
        }

        AudioModeBadge.IsVisible = enabled;

        UpdatePlayerHeader();
    }

    private void UpdatePlayerHeader()
    {
        bool hasPlayer = audioMode || CurrentTrack is not null || externalPlayback;

        if (!hasPlayer)
        {
            playerExpanded = false;
            playerManuallyCollapsed = false;
        }
        else if (!playerManuallyCollapsed && (audioMode || CurrentTrack is not null || externalPlayback))
        {
            playerExpanded = true;
        }

        PlayerExpandButton.IsVisible = hasPlayer;
        PlayerExpandButton.Text = playerExpanded ? "−" : "+";
        AudioControlsPanel.IsVisible = hasPlayer && playerExpanded;
    }

    private void OnPlayerExpandClicked(object? sender, EventArgs e)
    {
        playerExpanded = !playerExpanded;
        playerManuallyCollapsed = !playerExpanded;

        UpdatePlayerHeader();
    }

    private void OnMuteClicked(object? sender, EventArgs e)
    {
        if (isMuted) VolumeSlider.Value = Math.Clamp(lastVolume > 0.01 ? lastVolume : 0.8, 0.01, 1);
        else
        {
            if (VolumeSlider.Value > 0.01) lastVolume = VolumeSlider.Value;

            VolumeSlider.Value = 0;
        }
    }

    private void UpdateMuteButton() => MuteButton.Text = isMuted ? "\U0001F507" : "\U0001F50A";

    public void SetExternalTrack(string title, string subtitle, AudioTrackMetadata? metadata = null, string? spectrumSourcePath = null)
    {
        PlaybackIntentChanged?.Invoke(false);
        loadCts?.Cancel();
        loadCts?.Dispose();

        loadCts = !string.IsNullOrWhiteSpace(spectrumSourcePath) && File.Exists(spectrumSourcePath) ? new CancellationTokenSource() : null;
        CancellationToken spectrumToken = loadCts?.Token ?? CancellationToken.None;
        long requestVersion = Interlocked.Increment(ref loadVersion);
        
        ReleasePlayer();

        externalPlayback = true;
        externalPlaying = false;
        externalElapsed = 0;
        CurrentTrack = metadata;
        SpectrumTrack = null;
        
        TrackChanged?.Invoke(metadata);
        SpectrumChanged?.Invoke(null);

        TrackTitleLabel.Text = string.IsNullOrWhiteSpace(title) ? "\u0412\u043D\u0435\u0448\u043D\u0438\u0439 \u0438\u0441\u0442\u043E\u0447\u043D\u0438\u043A" : title;
        TrackArtistLabel.Text = string.IsNullOrWhiteSpace(subtitle) ? "\u0412\u043E\u0441\u043F\u0440\u043E\u0438\u0437\u0432\u0435\u0434\u0435\u043D\u0438\u0435 \u0447\u0435\u0440\u0435\u0437 \u043C\u0435\u0434\u0438\u0430\u0434\u0432\u0438\u0436\u0435\u043D\u043A" : subtitle;
        
        SetArtwork(metadata?.ArtworkBytes);

        SeekSlider.IsEnabled = false;

        ExternalVolumeRequested?.Invoke(isMuted ? 0f : (float)VolumeSlider.Value);
        UpdatePlayerHeader();
        UpdateMuteButton();
        UpdatePositionUi(TimeSpan.Zero);
        PlaybackChanged?.Invoke(this, EventArgs.Empty);

        if (!string.IsNullOrWhiteSpace(spectrumSourcePath) && loadCts is not null)
            _ = AnalyzeSpectrumAsync(spectrumSourcePath, spectrumToken, requestVersion);
    }

    public void SetExternalPlaybackState(bool playing)
    {
        if (!externalPlayback) return;

        externalPlaying = playing;
        PlayPauseButton.Text = playing ? "Ⅱ" : "▶";

        if (playing && positionTimer is { IsRunning: false }) positionTimer.Start();
        else if (!playing && positionTimer?.IsRunning == true) positionTimer.Stop();

        PlaybackChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task SetTrackAsync(string? source, CancellationToken cancellationToken = default)
    {
        PlaybackIntentChanged?.Invoke(false);
        loadCts?.Cancel();
        loadCts?.Dispose();

        loadCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        CancellationToken token = loadCts.Token;
        long requestVersion = Interlocked.Increment(ref loadVersion);

        externalPlayback = false;
        externalPlaying = false;
        SeekSlider.IsEnabled = true;

        ReleasePlayer();

        CurrentTrack = null;
        SpectrumTrack = null;

        TrackChanged?.Invoke(null);
        SpectrumChanged?.Invoke(null);

        TrackTitleLabel.Text = "\u0422\u0440\u0435\u043A \u043D\u0435 \u0432\u044B\u0431\u0440\u0430\u043D";
        TrackArtistLabel.Text = "\u0412\u044B\u0431\u0435\u0440\u0438\u0442\u0435 \u0430\u0443\u0434\u0438\u043E\u0444\u0430\u0439\u043B";
        
        SetArtwork(null);
        UpdatePlayerHeader();

        if (string.IsNullOrWhiteSpace(source))
        {
            UpdateTimeLabel(TimeSpan.Zero);

            PlaybackChanged?.Invoke(this, EventArgs.Empty);

            return;
        }

        try
        {
            string localPath = await ResolveLocalPathAsync(source, token);

            token.ThrowIfCancellationRequested();

            AudioTrackMetadata metadata = await AudioMetadataReader.ReadAsync(localPath, token);

            token.ThrowIfCancellationRequested();

            AudioSpectrumTrack? precomputedSpectrum = null;

            #if WINDOWS
            try
            {
                (float[] Samples, int SampleRate) decoded = await DecodeSpectrumSamplesAsync(localPath, token).ConfigureAwait(false);

                token.ThrowIfCancellationRequested();

                precomputedSpectrum = 
                    await Task.Run(() => AudioSpectrumAnalyzer.Analyze(decoded.Samples, decoded.SampleRate, 64, 1024, 512), token).ConfigureAwait(false);
                
                token.ThrowIfCancellationRequested();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine($"Audio spectrum analysis: {exception}");
            }
            #endif

            FileStream newStream = new(localPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
            bool playerAttached = false;

            try
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    if (token.IsCancellationRequested || requestVersion != Volatile.Read(ref loadVersion)) return;

                    IAudioPlayer newPlayer = AudioManager.Current.CreatePlayer(newStream);
                    playerStream = newStream;
                    player = newPlayer;
                    playerAttached = true;

                    newPlayer.Volume = isMuted ? 0f : (float)VolumeSlider.Value;
                    newPlayer.Loop = repeatEnabled;
                    newPlayer.PlaybackEnded += OnPlaybackEnded;

                    CurrentTrack = metadata;
                    SpectrumTrack = precomputedSpectrum;

                    SpectrumChanged?.Invoke(precomputedSpectrum);

                    TrackTitleLabel.Text = string.IsNullOrWhiteSpace(metadata.Title) ? Path.GetFileNameWithoutExtension(localPath) : metadata.Title;
                    TrackArtistLabel.Text = string.IsNullOrWhiteSpace(metadata.Album) ? metadata.Artist : $"{metadata.Artist} · {metadata.Album}";
                    
                    SetArtwork(metadata.ArtworkBytes);
                    TrackChanged?.Invoke(metadata);
                    UpdatePlayerHeader();
                    UpdateMuteButton();
                    UpdatePositionUi(TimeSpan.Zero);
                    PlaybackChanged?.Invoke(this, EventArgs.Empty);
                });
            }
            catch
            {
                if (!playerAttached) await newStream.DisposeAsync();

                throw;
            }

            if (!playerAttached)
            {
                await newStream.DisposeAsync();

                return;
            }

            #if !WINDOWS
            _ = AnalyzeSpectrumAsync(localPath, token, requestVersion);
            #endif
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Expected when another source is selected or the application closes.
        }
    }

    private async Task AnalyzeSpectrumAsync(string path, CancellationToken token, long requestVersion)
    {
        try
        {
            (float[] Samples, int SampleRate) decoded = await DecodeSpectrumSamplesAsync(path, token).ConfigureAwait(false);

            token.ThrowIfCancellationRequested();

            AudioSpectrumTrack spectrum = 
                await Task.Run(() => AudioSpectrumAnalyzer.Analyze(decoded.Samples, decoded.SampleRate, 64, 1024, 512), token).ConfigureAwait(false);
           
            token.ThrowIfCancellationRequested();

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (token.IsCancellationRequested || requestVersion != Volatile.Read(ref loadVersion)) return;

                SpectrumTrack = spectrum;
                SpectrumChanged?.Invoke(spectrum);
                PlaybackChanged?.Invoke(this, EventArgs.Empty);
            });
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception exception)
        {
            Debug.WriteLine($"Audio spectrum analysis: {exception}");

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (requestVersion != Volatile.Read(ref loadVersion)) return;

                SpectrumTrack = null;
                SpectrumChanged?.Invoke(null);
            });
        }
    }

    private static async Task<(float[] Samples, int SampleRate)> DecodeSpectrumSamplesAsync(string path, CancellationToken cancellationToken)
    {
        #if WINDOWS
        return await Task.Run(() =>
        {
            using NAudio.Wave.AudioFileReader reader = new(path);
            int channels = Math.Max(1, reader.WaveFormat.Channels);
            int sourceRate = reader.WaveFormat.SampleRate;

            if (sourceRate <= 0) throw new InvalidDataException("Media Foundation returned an invalid audio sample rate.");

            int decimation = Math.Max(1, sourceRate / 11025);
            int analysisRate = sourceRate / decimation;
            int maximumSamples = checked(analysisRate * 600);
            List<float> samples = new(Math.Min(analysisRate * 60, 1_000_000));
            float[] buffer = new float[8192 * channels];
            double frameSum = 0;
            int framesInGroup = 0;

            while (samples.Count < maximumSamples)
            {
                cancellationToken.ThrowIfCancellationRequested();

                int read = reader.Read(buffer.AsSpan());

                if (read <= 0) break;

                int frameCount = read / channels;

                for (int frame = 0; frame < frameCount; frame++)
                {
                    double mono = 0;
                    int offset = frame * channels;

                    for (int channel = 0; channel < channels; channel++) mono += buffer[offset + channel];

                    frameSum += mono / channels;
                    framesInGroup++;

                    if (framesInGroup < decimation) continue;

                    samples.Add((float)(frameSum / framesInGroup));

                    frameSum = 0;
                    framesInGroup = 0;

                    if (samples.Count >= maximumSamples) break;
                }
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (samples.Count < 1024) throw new InvalidDataException("The selected media contains too little decodable audio for spectrum analysis.");

            return (samples.ToArray(), analysisRate);
        }, cancellationToken).ConfigureAwait(false);
        #else
        using ColorAnalyzer analyzer = new();
        float[] samples = await analyzer.MediaDecoder.DecodeAudioSamplesAsync(path, 11025, cancellationToken).ConfigureAwait(false);

        return (samples, 11025);
        #endif
    }

    public async Task SetPlaylistAsync(IEnumerable<string> tracks, int selectedIndex = 0, CancellationToken cancellationToken = default)
    {
        playlist.Clear();
        playlist.AddRange(tracks.Where(path => !string.IsNullOrWhiteSpace(path)));

        currentIndex = playlist.Count == 0 ? -1 : Math.Clamp(selectedIndex, 0, playlist.Count - 1);

        await SetTrackAsync(currentIndex < 0 ? null : playlist[currentIndex], cancellationToken);
    }

    public void Play()
    {
        if (externalPlayback)
        {
            externalPlaying = true;

            ExternalPlaybackRequested?.Invoke(true);
            PlaybackIntentChanged?.Invoke(true);

            PlayPauseButton.Text = "Ⅱ";

            if (positionTimer is { IsRunning: false }) positionTimer.Start();

            PlaybackChanged?.Invoke(this, EventArgs.Empty);

            return;
        }
        if (player is null) return;

        try 
        { 
            player.Play(); 
        }
        catch (Exception exception) 
        { 
            Debug.WriteLine($"Audio play: {exception.Message}"); 

            return; 
        }

        PlaybackIntentChanged?.Invoke(true);

        PlayPauseButton.Text = "Ⅱ";

        if (positionTimer is { IsRunning: false }) positionTimer.Start();

        PlaybackChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Pause() => PauseCore(publishIntent: true);

    private void PauseCore(bool publishIntent)
    {
        if (publishIntent) PlaybackIntentChanged?.Invoke(false);

        if (externalPlayback)
        {
            externalPlaying = false;

            ExternalPlaybackRequested?.Invoke(false);

            if (positionTimer?.IsRunning == true) positionTimer.Stop();

            PlayPauseButton.Text = "▶";

            PlaybackChanged?.Invoke(this, EventArgs.Empty);

            return;
        }

        IAudioPlayer? activePlayer = player;

        if (activePlayer?.IsPlaying == true)
        {
            try 
            { 
                activePlayer.Pause(); 
            }
            catch (Exception exception) 
            { 
                Debug.WriteLine($"Audio pause: {exception.Message}"); 
            }
        }
        if (positionTimer?.IsRunning == true) positionTimer.Stop();

        PlayPauseButton.Text = "▶";

        PlaybackChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Stop()
    {
        if (externalPlayback)
        {
            externalPlaying = false;
            externalElapsed = 0;

            ExternalPlaybackRequested?.Invoke(false);

            if (positionTimer?.IsRunning == true) positionTimer.Stop();

            PlayPauseButton.Text = "▶";

            UpdatePositionUi(TimeSpan.Zero);
            PlaybackChanged?.Invoke(this, EventArgs.Empty);

            return;
        }

        IAudioPlayer? activePlayer = player;

        if (activePlayer?.IsPlaying == true)
        {
            try 
            { 
                activePlayer.Stop(); 
            }
            catch (Exception exception) 
            { 
                Debug.WriteLine($"Audio stop: {exception.Message}"); 
            }
        }
        if (positionTimer?.IsRunning == true) positionTimer.Stop();

        PlayPauseButton.Text = "▶";

        UpdatePositionUi(TimeSpan.Zero);
        PlaybackChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task PlayNextAsync(CancellationToken cancellationToken = default)
    {
        if (playlist.Count == 0) return;

        currentIndex = (currentIndex + 1) % playlist.Count;

        await SetTrackAsync(playlist[currentIndex], cancellationToken);

        Play();
    }

    public async Task PlayPreviousAsync(CancellationToken cancellationToken = default)
    {
        if (playlist.Count == 0) return;

        currentIndex = (currentIndex - 1 + playlist.Count) % playlist.Count;

        await SetTrackAsync(playlist[currentIndex], cancellationToken);

        Play();
    }

    private async Task<string> ResolveLocalPathAsync(string source, CancellationToken token)
    {
        if (!Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) || uri.Scheme is not ("http" or "https"))
        {
            if (!File.Exists(source)) throw new FileNotFoundException("Аудиофайл не найден.", source);

            return source;
        }

        if (string.Equals(cachedRemotePath, source, StringComparison.Ordinal) && File.Exists(cachedRemotePath)) return cachedRemotePath;

        string extension = Path.GetExtension(uri.AbsolutePath);
        string destination = Path.Combine(FileSystem.CacheDirectory, $"theme-track-{Guid.NewGuid():N}{(string.IsNullOrWhiteSpace(extension) ? ".media" : extension)}");

        using HttpResponseMessage response = await Http.GetAsync(source, HttpCompletionOption.ResponseHeadersRead, token);

        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength is long length && length > 128L * 1024 * 1024) throw new InvalidDataException("Размер аудиофайла превышает 128 МБ.");

        await using Stream input = await response.Content.ReadAsStreamAsync(token);
        await using FileStream output = new(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        byte[] buffer = new byte[81920];
        int read;
        long total = 0;
        
        while ((read = await input.ReadAsync(buffer, token)) > 0)
        {
            total += read;

            if (total > 128L * 1024 * 1024) throw new InvalidDataException("Размер аудиофайла превышает 128 МБ.");

            await output.WriteAsync(buffer.AsMemory(0, read), token);
        }

        cachedRemotePath = destination;

        return destination;
    }

    private void ReleasePlayer()
    {
        try 
        { 
            if (positionTimer?.IsRunning == true) positionTimer.Stop(); 
        } catch { }

        IAudioPlayer? oldPlayer = player;
        player = null;

        if (oldPlayer is not null)
        {
            try 
            { 
                oldPlayer.PlaybackEnded -= OnPlaybackEnded; 
            } catch { }

            try 
            { 
                if (oldPlayer.IsPlaying) oldPlayer.Pause(); 
            }
            catch (Exception exception) 
            { 
                Debug.WriteLine($"Audio pause during release: {exception.Message}"); 
            }

            try 
            { 
                oldPlayer.Dispose(); 
            }
            catch (Exception exception) 
            { 
                Debug.WriteLine($"Audio dispose: {exception.Message}"); 
            }
        }

        Stream? oldStream = playerStream;
        playerStream = null;

        try 
        { 
            oldStream?.Dispose(); 
        }
        catch (Exception exception) 
        {
            Debug.WriteLine($"Audio stream dispose: {exception.Message}"); 
        }

        PlayPauseButton.Text = "▶";
        updatingPosition = true;

        try
        {
            SeekSlider.Value = 0;
            SeekSlider.Maximum = 1;
        }
        finally 
        { 
            updatingPosition = false; 
        }
    }

    public void Shutdown()
    {
        loadCts?.Cancel();
        loadCts?.Dispose();

        loadCts = null;

        Interlocked.Increment(ref loadVersion);

        try 
        { 
            if (positionTimer?.IsRunning == true) positionTimer.Stop(); 
        } catch { }

        if (externalPlayback)
        {
            try 
            {
                Pause(); 
            } catch { }
        }

        
        ReleasePlayer();

        externalPlayback = false;
        externalPlaying = false;

        try 
        { 
            positionTimer?.Tick -= OnPositionTick; 
        } catch { }

        try 
        { 
            positionTimer?.Stop(); 
        } catch { }
    }

    private void SetArtwork(byte[]? bytes)
    {
        TrackArtwork.Source = bytes is { Length: > 0 } ? ImageSource.FromStream(() => new MemoryStream(bytes, writable: false)) : null;
    }

    private void OnSeekValueChanged(object? sender, ValueChangedEventArgs e)
    {
        if (updatingPosition || externalPlayback || CurrentTrack is null || player is null || !player.CanSeek) return;

        player.Seek(Math.Clamp(e.NewValue, 0, SeekSlider.Maximum));
    }

    private void OnVolumeChanged(object? sender, ValueChangedEventArgs e)
    {
        if (e.NewValue > 0.01)
        {
            lastVolume = e.NewValue;
            isMuted = false;
        }
        else isMuted = true;

        UpdateMuteButton();

        try
        {
            if (player is not null) player.Volume = isMuted ? 0f : (float)e.NewValue;
            if (externalPlayback) ExternalVolumeRequested?.Invoke(isMuted ? 0f : (float)e.NewValue);
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Audio volume update: {exception.Message}");
        }
    }

    private void OnPositionTick(object? sender, EventArgs e)
    {
        try
        {
            if (externalPlayback)
            {
                if (!externalPlaying)
                {
                    if (positionTimer?.IsRunning == true) positionTimer.Stop();

                    return;
                }

                externalElapsed += positionTimer?.Interval.TotalSeconds ?? 0.033;

                UpdatePositionUi(TimeSpan.FromSeconds(externalElapsed));
                PlaybackChanged?.Invoke(this, EventArgs.Empty);

                return;
            }

            IAudioPlayer? activePlayer = player;

            if (activePlayer is null || !activePlayer.IsPlaying)
            {
                if (positionTimer?.IsRunning == true) positionTimer.Stop();

                return;
            }

            UpdatePositionUi(TimeSpan.FromSeconds(Math.Max(0, activePlayer.CurrentPosition)));
            PlaybackChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Audio position timer stopped safely: {exception.Message}");

            try 
            { 
                positionTimer?.Stop(); 
            } catch { }
        }
    }

    private void UpdatePositionUi(TimeSpan position)
    {
        double durationSeconds = externalPlayback ? 0 : player?.Duration ?? CurrentTrack?.Duration.TotalSeconds ?? 0;
        updatingPosition = true;

        try
        {
            SeekSlider.Maximum = Math.Max(1, durationSeconds);
            SeekSlider.Value = Math.Clamp(position.TotalSeconds, 0, SeekSlider.Maximum);

            UpdateTimeLabel(position);
        }
        finally 
        { 
            updatingPosition = false; 
        }
    }

    private void OnPlaybackEnded(object? sender, EventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (repeatEnabled && player is not null)
            {
                player.Seek(0);
                Play();
            }
            else if (playlist.Count > 1) await PlayNextAsync();
            else Stop();
        });
    }

    private void UpdateTimeLabel(TimeSpan position)
    {
        TimeSpan duration = TimeSpan.FromSeconds(Math.Max(0, externalPlayback ? 0 : player?.Duration ?? CurrentTrack?.Duration.TotalSeconds ?? 0));
        TimeLabel.Text = $"{FormatTime(position)} / {FormatTime(duration)}";
    }

    private static string FormatTime(TimeSpan value) => value.TotalHours >= 1 ? value.ToString(@"h\:mm\:ss") : value.ToString(@"mm\:ss");

    private void OnPlayPauseClicked(object? sender, EventArgs e)
    {
        if (IsPlaying) Pause();
        else Play();
    }

    private async void OnPreviousClicked(object? sender, EventArgs e) => await PlayPreviousAsync();

    private async void OnNextClicked(object? sender, EventArgs e) => await PlayNextAsync();

    private void OnStopClicked(object? sender, EventArgs e) => Stop();

    private void OnRepeatClicked(object? sender, EventArgs e)
    {
        repeatEnabled = !repeatEnabled;

        if (player is not null) player.Loop = repeatEnabled;

        RepeatButton.Text = repeatEnabled ? "Повтор: вкл." : "Повтор: выкл.";
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        try 
        { 
            PauseCore(publishIntent: false); 
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Audio pause during unload: {exception.Message}");

            try 
            { 
                if (positionTimer?.IsRunning == true) positionTimer.Stop(); 
            } catch { }
        }
    }
}