using Android.Media;
using Android.OS;
using Android.Widget;
using Microsoft.Maui.Handlers;
using Theme.Maui.Platforms.Android.Models;
using Java.Lang;
using AndroidUri = Android.Net.Uri;
using JavaFile = Java.IO.File;
using Math = System.Math;

namespace Theme.Maui.Controls;

/// <summary>
/// Connects the cross-platform theme video view to its native platform media player.
/// </summary>
public partial class ThemeVideoViewHandler : ViewHandler<ThemeVideoView, VideoView>
{
    private MediaPlayer? currentPlayer;
    private PreparedListener? preparedListener;
    private SeekCompleteListener? seekCompleteListener;
    private Handler? trimHandler;
    private Runnable? trimRunnable;
    private bool isSeeking;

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

    public ThemeVideoViewHandler() : base(Mapper) { }
    protected override VideoView CreatePlatformView() => new(Context);

    protected override void ConnectHandler(VideoView platformView)
    {
        base.ConnectHandler(platformView);

        preparedListener = new PreparedListener(this);
        seekCompleteListener = new SeekCompleteListener(this);

        platformView.SetOnPreparedListener(preparedListener);

        trimHandler = new Handler(Looper.MainLooper!);
        trimRunnable = new Runnable(CheckTrimRange);
    }

    protected override void DisconnectHandler(VideoView platformView)
    {
        if (trimRunnable is not null) trimHandler?.RemoveCallbacks(trimRunnable);

        trimRunnable?.Dispose();

        trimRunnable = null;

        trimHandler?.Dispose();

        trimHandler = null;

        currentPlayer?.SetOnSeekCompleteListener(null);
        platformView.SetOnPreparedListener(null);
        platformView.StopPlayback();

        currentPlayer = null;

        preparedListener?.Dispose();

        preparedListener = null;

        seekCompleteListener?.Dispose();

        seekCompleteListener = null;

        base.DisconnectHandler(platformView);
    }

    internal void OnPrepared(MediaPlayer? mediaPlayer)
    {
        currentPlayer = mediaPlayer;

        if (mediaPlayer is null || VirtualView is null) return;

        mediaPlayer.SetOnSeekCompleteListener(seekCompleteListener);

        mediaPlayer.Looping = VirtualView.IsLooping;

        float volume = VirtualView.IsMuted ? 0f : 1f;

        mediaPlayer.SetVolume(volume, volume);

        if (VirtualView.StartTimeSeconds > 0.05f) SeekToTrimStart();
        else if (VirtualView.IsPlaying) PlatformView.Start();

        if (VirtualView.IsPlaying && trimRunnable is not null) trimHandler?.PostDelayed(trimRunnable, 180);
    }

    private void SeekToTrimStart()
    {
        if (VirtualView is not { } view || currentPlayer is not { } player || isSeeking) return;

        isSeeking = true;

        if (PlatformView.IsPlaying) PlatformView.Pause();

        view.PositionSeconds = view.StartTimeSeconds;

        player.SeekTo((int)(Math.Max(0f, view.StartTimeSeconds) * 1000));
    }

    internal void OnSeekComplete(MediaPlayer? player)
    {
        isSeeking = false;

        if (VirtualView is not { IsPlaying: true } || player is null) return;
        if (!PlatformView.IsPlaying) PlatformView.Start();
        if (trimRunnable is not null)
        {
            trimHandler?.RemoveCallbacks(trimRunnable);
            trimHandler?.PostDelayed(trimRunnable, 180);
        }
    }

    private void CheckTrimRange()
    {
        if (isSeeking || VirtualView is not { } view || currentPlayer is not { } player) return;

        int positionMs = player.CurrentPosition;
        view.PositionSeconds = positionMs / 1000f;

        if (view.EndTimeSeconds > 0 && positionMs >= (view.EndTimeSeconds - 0.08f) * 1000)
        {
            SeekToTrimStart();

            return;
        }
        if (view.IsPlaying && trimRunnable is not null) trimHandler?.PostDelayed(trimRunnable, 180);
    }

    private static void MapSource(ThemeVideoViewHandler handler, ThemeVideoView view)
    {
        handler.currentPlayer?.SetOnSeekCompleteListener(null);

        handler.currentPlayer = null;
        handler.isSeeking = false;

        handler.PlatformView.StopPlayback();

        if (string.IsNullOrWhiteSpace(view.Source)) return;

        Uri? parsed = null;

        if (Uri.TryCreate(view.Source, UriKind.Absolute, out Uri? absolute) && (absolute.Scheme is "http" or "https" or "file")) parsed = absolute;

        AndroidUri androidUri = parsed is null ? AndroidUri.FromFile(new JavaFile(Path.GetFullPath(view.Source)))! : AndroidUri.Parse(parsed.AbsoluteUri)!;

        handler.PlatformView.SetVideoURI(androidUri);
    }

    private static void MapMuted(ThemeVideoViewHandler handler, ThemeVideoView view)
    {
        if (handler.currentPlayer is not { } player) return;

        float volume = view.IsMuted ? 0f : 1f;

        player.SetVolume(volume, volume);
    }

    private static void MapLooping(ThemeVideoViewHandler handler, ThemeVideoView view)
    {
        if (handler.currentPlayer is { } player) player.Looping = view.IsLooping;
    }

    private static void MapPlaying(ThemeVideoViewHandler handler, ThemeVideoView view)
    {
        if (string.IsNullOrWhiteSpace(view.Source)) return;
        if (!view.IsPlaying)
        {
            if (handler.PlatformView.IsPlaying) handler.PlatformView.Pause();
            if (handler.trimRunnable is not null) handler.trimHandler?.RemoveCallbacks(handler.trimRunnable);

            return;
        }
        if (handler.currentPlayer is not null) handler.SeekToTrimStart();
        else handler.PlatformView.Start();
    }

    private static void MapTrim(ThemeVideoViewHandler handler, ThemeVideoView view) => handler.SeekToTrimStart();
}
