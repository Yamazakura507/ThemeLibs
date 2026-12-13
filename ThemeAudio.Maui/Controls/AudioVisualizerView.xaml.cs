using ColorAnalysisLib.Models;
using Microsoft.Maui.Layouts;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;
using ThemeAudio.Maui.Models;

namespace ThemeAudio.Maui.Controls;

/// <summary>
/// Full-area audio spectrum view with independent artwork embedding and seven visualizer styles.
/// </summary>
public partial class AudioVisualizerView : ContentView
{
    private readonly AudioVisualizerDrawable drawable = new();
    private IDispatcherTimer? timer;
    private AudioSpectrumTrack? track;
    private readonly float[] spectrum = new float[64];
    private AudioTrackMetadata? metadata;
    private AudioVisualizerSettings settings = new();
    private bool isPlaying;
    private TimeSpan position;

    /// <summary>
    /// Initializes the audio visualizer and its drawing surface.
    /// </summary>
    public AudioVisualizerView()
    {
        InitializeComponent();

        Canvas.Drawable = drawable;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>
    /// Applies the supplied visualizer settings and refreshes the rendered visualization.
    /// </summary>
    public void SetSettings(AudioVisualizerSettings value)
    {
        settings = value.Normalize();
        drawable.Settings = settings;
        IsVisible = settings.IsEnabled;

        UpdateArtworkLayout();
        Canvas.Invalidate();
    }

    /// <summary>
    /// Sets the metadata for the track displayed by the audio visualizer.
    /// </summary>
    public void SetTrack(AudioTrackMetadata? value)
    {
        metadata = value;
        ImageSource? source = value?.ArtworkBytes is { Length: > 0 } bytes
            ? ImageSource.FromStream(() => new MemoryStream(bytes, writable: false)) : null;
        ArtworkImage.Source = source;
        ArtworkBadgeImage.Source = source;

        UpdateArtworkLayout();
    }

    /// <summary>
    /// Sets the spectrum data used to render the audio visualizer.
    /// </summary>
    public void SetSpectrum(AudioSpectrumTrack? value)
    {
        track = value;

        if (track is not null)
        {
            track.CopySpectrum(position, spectrum.AsSpan(0, track.BandCount));

            drawable.Spectrum = spectrum;
        }
        else
        {
            Array.Clear(spectrum);

            drawable.Spectrum = null;
        }

        Canvas.Invalidate();
    }

    /// <summary>
    /// Updates the audio visualizer playback position and playing state.
    /// </summary>
    public void SetPlayback(TimeSpan value, bool playing)
    {
        position = value;
        isPlaying = playing;

        if (track is not null)
        {
            track.CopySpectrum(position, spectrum.AsSpan(0, track.BandCount));

            drawable.Spectrum = spectrum;
        }

        UpdateTimer();
        Canvas.Invalidate();
    }

    private void UpdateArtworkLayout()
    {
        bool showArtwork = settings.IsEnabled && settings.EmbedArtwork && metadata?.HasArtwork == true;
        ArtworkImage.IsVisible = showArtwork && settings.ArtworkPlacement == AudioArtworkPlacement.Background;
        ArtworkImage.Opacity = settings.ArtworkOpacity;
        ArtworkBadge.IsVisible = showArtwork && settings.ArtworkPlacement != AudioArtworkPlacement.Background;

        if (settings.ArtworkPlacement == AudioArtworkPlacement.Background)
        {
            AbsoluteLayout.SetLayoutBounds(ArtworkImage, new Rect(0, 0, 1, 1));
            AbsoluteLayout.SetLayoutFlags(ArtworkImage, AbsoluteLayoutFlags.All);

            ArtworkImage.Opacity = settings.ArtworkOpacity * 0.6;
        }
        else
        {
            double size = 320 * settings.ArtworkSize;
            double x = settings.ArtworkPlacement switch
            {
                AudioArtworkPlacement.Left => 0.2,
                AudioArtworkPlacement.Right => 0.8,
                _ => 0.5
            };

            AbsoluteLayout.SetLayoutBounds(ArtworkBadge, new Rect(x, 0.5, size, size));
            AbsoluteLayout.SetLayoutFlags(ArtworkBadge, AbsoluteLayoutFlags.PositionProportional);

            ArtworkBadge.Opacity = Math.Clamp(settings.ArtworkOpacity + 0.5, 0.35, 1);
        }
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        timer ??= Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(isPlaying ? 33 : 50);
        timer.Tick -= OnTick;
        timer.Tick += OnTick;

        UpdateTimer();
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        if (timer?.IsRunning == true) timer.Stop();
    }

    private void UpdateTimer()
    {
        bool shouldRun = IsLoaded && settings.IsEnabled;

        if (timer is not null) timer.Interval = TimeSpan.FromMilliseconds(isPlaying ? 33 : 50);
        if (shouldRun && timer is { IsRunning: false }) timer.Start();
        else if (!shouldRun && timer?.IsRunning == true) timer.Stop();
        if (!shouldRun) Canvas.Invalidate();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (track is not null)
        {
            track.CopySpectrum(position, spectrum.AsSpan(0, track.BandCount));

            drawable.Spectrum = spectrum;
        }

        drawable.Advance(isPlaying ? 0.033f : 0.05f);
        Canvas.Invalidate();
    }
}
