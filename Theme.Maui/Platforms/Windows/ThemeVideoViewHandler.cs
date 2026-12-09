using Microsoft.Maui.Handlers;
using Microsoft.UI.Xaml.Controls;
using Windows.Media.Core;
using Windows.Media.Playback;
using Stretch = Microsoft.UI.Xaml.Media.Stretch;

namespace Theme.Maui.Controls;

public partial class ThemeVideoViewHandler : ViewHandler<ThemeVideoView, MediaPlayerElement>
{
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

    public ThemeVideoViewHandler() : base(Mapper) { }

    protected override MediaPlayerElement CreatePlatformView()
    {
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

    protected override void DisconnectHandler(MediaPlayerElement platformView)
    {
        if (platformView.MediaPlayer is { } player)
        {
            player.PlaybackSession.PositionChanged -= OnPositionChanged;
            player.MediaOpened -= OnMediaOpened;

            player.Pause();
            player.Dispose();
        }

        platformView.Source = null;

        base.DisconnectHandler(platformView);
    }

    private void OnMediaOpened(MediaPlayer sender, object args) => PlatformView.DispatcherQueue.TryEnqueue(SeekToTrimStart);

    private void OnPositionChanged(MediaPlaybackSession sender, object args)
    {
        if (VirtualView is not { } view) return;

        double currentSeconds = sender.Position.TotalSeconds;

        PlatformView.DispatcherQueue.TryEnqueue(() =>
        {
            if (VirtualView is { } currentView) currentView.PositionSeconds = (float)currentSeconds;
            if (isSeeking 
                || VirtualView is not { } activeView 
                || activeView.EndTimeSeconds <= 0 
                || currentSeconds < activeView.EndTimeSeconds - 0.08) return;

            SeekToTrimStart();
        });
    }

    private void SeekToTrimStart()
    {
        if (VirtualView is not { } view || PlatformView.MediaPlayer is not { } player) return;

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
        MediaPlayer? player = handler.PlatformView.MediaPlayer;

        player?.Pause();

        if (string.IsNullOrWhiteSpace(view.Source))
        {
            handler.PlatformView.Source = null;

            return;
        }

        Uri uri = Uri.TryCreate(view.Source, UriKind.Absolute, out Uri? parsed) && (parsed.Scheme is "http" or "https" or "file")
            ? parsed 
            : new Uri(Path.GetFullPath(view.Source));
        handler.PlatformView.Source = MediaSource.CreateFromUri(uri);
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

        if (position + 0.08 < view.StartTimeSeconds ||
            (view.EndTimeSeconds > 0 && position >= view.EndTimeSeconds)) handler.SeekToTrimStart();
        else player.Play();
    }

    private static void MapTrim(ThemeVideoViewHandler handler, ThemeVideoView view) => handler.SeekToTrimStart();
}