using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml.Controls;
using System.Diagnostics;
using Windows.Media.Core;
using Windows.Media.Playback;
using Stretch = Microsoft.UI.Xaml.Media.Stretch;

namespace Theme.Maui.Controls;

/// <summary>
/// Maps the cross-platform video view to a Windows MediaPlayerElement and synchronizes its playback state.
/// </summary>
public partial class ThemeVideoViewHandler : ViewHandler<ThemeVideoView, MediaPlayerElement>
{
    /// <summary>
    /// Identifies the mapper value.
    /// </summary>
    public static readonly IPropertyMapper<ThemeVideoView, ThemeVideoViewHandler> Mapper =
        new PropertyMapper<ThemeVideoView, ThemeVideoViewHandler>(ViewHandler.ViewMapper)
        {
            [nameof(ThemeVideoView.Source)] = MapSource,
            [nameof(ThemeVideoView.IsMuted)] = MapMuted,
            [nameof(ThemeVideoView.IsLooping)] = MapLooping,
            [nameof(ThemeVideoView.IsPlaying)] = MapPlaying,
            [nameof(ThemeVideoView.StartTimeSeconds)] = MapTrim,
            [nameof(ThemeVideoView.EndTimeSeconds)] = MapTrim
        };

    private bool isSeeking;
    private bool isDisconnected;

    /// <summary>
    /// Initializes the Windows media handler with the property mapper used by ThemeVideoView.
    /// </summary>
    public ThemeVideoViewHandler() : base(Mapper) { }

    /// <summary>
    /// Creates the native Windows media player element used to render the video view.
    /// </summary>
    protected override MediaPlayerElement CreatePlatformView()
    {
        isDisconnected = false;

        MediaPlayer player = new() 
        { 
            AutoPlay = false, 
            IsLoopingEnabled = true, 
            IsMuted = true 
        };

        player.PlaybackSession.PositionChanged += OnPositionChanged;
        player.MediaOpened += OnMediaOpened;

        MediaPlayerElement element = new()
        {
            AutoPlay = false,
            AreTransportControlsEnabled = false,
            Stretch = Stretch.UniformToFill
        };

        element.SetMediaPlayer(player);

        return element;
    }

    /// <summary>
    /// Stops native media playback and releases the Windows media player resources.
    /// </summary>
    protected override void DisconnectHandler(MediaPlayerElement platformView)
    {
        isDisconnected = true;
        isSeeking = false;

        MediaPlayer? player = platformView.MediaPlayer;
        MediaSource? source = platformView.Source as MediaSource;

        if (player is not null)
        {
            player.PlaybackSession.PositionChanged -= OnPositionChanged;
            player.MediaOpened -= OnMediaOpened;

            try
            {
                if (player.PlaybackSession.CanPause) player.Pause();
            }
            catch (Exception exception)
            {
                Debug.WriteLine($"Video pause during disconnect: {exception.Message}");
            }
        }

        try
        {
            platformView.Source = null;
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Video source detach: {exception.Message}");
        }

        try
        {
            platformView.SetMediaPlayer(null!);
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Video player detach: {exception.Message}");
        }

        try
        {
            source?.Dispose();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Video source dispose: {exception.Message}");
        }

        try
        {
            player?.Dispose();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Video player dispose: {exception.Message}");
        }

        base.DisconnectHandler(platformView);
    }

    private void OnMediaOpened(MediaPlayer sender, object args)
    {
        if (isDisconnected)
            return;

        PlatformView.DispatcherQueue.TryEnqueue(() =>
        {
            if (!isDisconnected)
                SeekToTrimStart();
        });
    }

    private void OnPositionChanged(MediaPlaybackSession sender, object args)
    {
        if (isDisconnected || VirtualView is null) return;

        double currentSeconds = sender.Position.TotalSeconds;

        PlatformView.DispatcherQueue.TryEnqueue(() =>
        {
            if (isDisconnected || VirtualView is not { } currentView) return;

            currentView.PositionSeconds = (float)currentSeconds;

            if (isSeeking 
                || VirtualView is not { } activeView 
                || activeView.EndTimeSeconds <= 0 
                || currentSeconds < activeView.EndTimeSeconds - 0.08) return;

            SeekToTrimStart();
        });
    }

    private void SeekToTrimStart()
    {
        if (isDisconnected || VirtualView is not { } view || PlatformView.MediaPlayer is not { } player) return;

        MediaPlaybackSession session = player.PlaybackSession;

        if (session.NaturalDuration <= TimeSpan.Zero || isSeeking) return;

        double duration = session.NaturalDuration.TotalSeconds;
        double start = Math.Clamp(view.StartTimeSeconds, 0d, Math.Max(0d, duration - 0.05d));
        isSeeking = true;

        try
        {
            player.Pause();

            session.Position = TimeSpan.FromSeconds(start);
            view.PositionSeconds = (float)start;

            if (view.IsPlaying) player.Play();
        }
        finally
        {
            isSeeking = false;
        }
    }

    private static void MapSource(ThemeVideoViewHandler handler, ThemeVideoView view)
    {
        MediaPlayerElement element = handler.PlatformView;
        MediaPlayer? player = element.MediaPlayer;
        MediaSource? previousSource = element.Source as MediaSource;

        try
        {
            if (player?.PlaybackSession.CanPause == true) player.Pause();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Video pause before source change: {exception.Message}");
        }

        element.Source = null;
        previousSource?.Dispose();

        if (string.IsNullOrWhiteSpace(view.Source)) return;

        Uri uri = Uri.TryCreate(view.Source, UriKind.Absolute, out Uri? parsed) && (parsed.Scheme is "http" or "https" or "file")
            ? parsed
            : new Uri(Path.GetFullPath(view.Source));
        element.Source = MediaSource.CreateFromUri(uri);
    }

    private static void MapMuted(ThemeVideoViewHandler handler, ThemeVideoView view)
    {
        if (handler.PlatformView.MediaPlayer is { } player) player.IsMuted = view.IsMuted;
    }

    private static void MapLooping(ThemeVideoViewHandler handler, ThemeVideoView view)
    {
        if (handler.PlatformView.MediaPlayer is { } player) player.IsLoopingEnabled = view.IsLooping;
    }

    private static void MapPlaying(ThemeVideoViewHandler handler, ThemeVideoView view)
    {
        if (handler.PlatformView.MediaPlayer is not { } player) return;
        if (!view.IsPlaying)
        {
            player.Pause();

            return;
        }

        double position = player.PlaybackSession.Position.TotalSeconds;

        if (position + 0.08 < view.StartTimeSeconds || (view.EndTimeSeconds > 0 && position >= view.EndTimeSeconds)) handler.SeekToTrimStart();
        else player.Play();
    }

    private static void MapTrim(ThemeVideoViewHandler handler, ThemeVideoView view) => handler.SeekToTrimStart();
}
