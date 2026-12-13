using System.Diagnostics;
using ThemeCoreLib.Models;
using ThemeEffects.Maui.Models;

namespace ThemeEffects.Maui.Views;

/// <summary>
/// Animated non-audio background and composable visual effect layer.
/// </summary>
public partial class ThemeEffectsView : ContentView
{
    private readonly ThemeEffectsDrawable drawable = new();
    private IDispatcherTimer? timer;
    private CancellationTokenSource? profileRequest;
    private CancellationTokenSource? animatedFrameRequest;
    private long profileRequestGeneration;
    private int animatedFrameBusy;
    private long lastFrameTimestamp;
    private long lastAnimatedGradientSampleTimestamp;
    private ThemeProfile requestedProfile = ThemeProfile.Default;

    /// <summary>
    /// Initializes the effect drawable and connects its loaded and unloaded lifecycle.
    /// </summary>
    public ThemeEffectsView()
    {
        InitializeComponent();

        Canvas.Drawable = drawable;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>
    /// Schedules effect-profile preparation off-thread; only the newest prepared state is published.
    /// </summary>
    public void SetProfile(ThemeProfile profile)
    {
        if (!MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(() => SetProfile(profile));

            return;
        }

        requestedProfile = profile ?? ThemeProfile.Default;
        lastAnimatedGradientSampleTimestamp = 0;

        CancelAnimatedFrame();
        UpdateTimer();

        long generation = Interlocked.Increment(ref profileRequestGeneration);
        CancellationTokenSource request = new();
        CancellationTokenSource? previous = Interlocked.Exchange(ref profileRequest, request);

        CancelSafely(previous);

        _ = PrepareAndPublishProfileAsync(requestedProfile, request, generation);
    }

    /// <summary>
    /// Cancels a render-state build as soon as newer theme input is received.
    /// </summary>
    public void CancelPendingProfile()
    {
        lastAnimatedGradientSampleTimestamp = 0;

        Interlocked.Increment(ref profileRequestGeneration);
        CancelSafely(Interlocked.Exchange(ref profileRequest, null));
        CancelAnimatedFrame();
    }

    private static void CancelSafely(CancellationTokenSource? source)
    {
        try 
        { 
            source?.Cancel();
        }
        catch (ObjectDisposedException) { }
    }

    private void CancelAnimatedFrame()
    {
        CancelSafely(Interlocked.Exchange(ref animatedFrameRequest, null));
    }

    private async Task PrepareAndPublishProfileAsync(ThemeProfile profile, CancellationTokenSource request, long generation)
    {
        CancellationToken token = request.Token;

        try
        {
            ProfileState state = await Task.Run(() => ThemeEffectsDrawable.PrepareProfile(profile, token), token).ConfigureAwait(false);

            token.ThrowIfCancellationRequested();

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (token.IsCancellationRequested || generation != Volatile.Read(ref profileRequestGeneration)) return;

                drawable.SetPreparedProfile(state);
                Canvas.Invalidate();
            }).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // A newer profile superseded this render-state calculation.
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Theme effects profile preparation: {exception}");
        }
        finally
        {
            Interlocked.CompareExchange(ref profileRequest, null, request);
            request.Dispose();
        }
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        timer ??= Dispatcher.CreateTimer();
        timer.Tick -= OnTick;
        timer.Tick += OnTick;

        if (drawable.CurrentState is null || drawable.Profile != requestedProfile) SetProfile(requestedProfile);

        UpdateTimer();
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        if (timer?.IsRunning == true) timer.Stop();

        lastFrameTimestamp = 0;

        CancelPendingProfile();
    }

    private void UpdateTimer()
    {
        if (timer is null) return;

        bool animated = requestedProfile.Effects.Any(effect => effect.IsEnabled && effect.Kind != ThemeCoreLib.Enums.ThemeEffectKind.BackgroundBlur);
        
        if (!animated)
        {
            if (timer.IsRunning) timer.Stop();

            lastFrameTimestamp = 0;

            return;
        }

        timer.Interval = TimeSpan.FromMilliseconds(16);

        if (IsLoaded && !timer.IsRunning)
        {
            lastFrameTimestamp = Stopwatch.GetTimestamp();

            timer.Start();
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        long now = Stopwatch.GetTimestamp();
        double deltaSeconds = lastFrameTimestamp == 0 ? 1d / 60d : Stopwatch.GetElapsedTime(lastFrameTimestamp, now).TotalSeconds;
        lastFrameTimestamp = now;

        drawable.Advance((float)Math.Clamp(deltaSeconds, 1d / 120d, 0.05d));
        Canvas.Invalidate();
        _ = RefreshAnimatedGradientFrameAsync();
    }

    private async Task RefreshAnimatedGradientFrameAsync()
    {
        if (!drawable.NeedsAnimatedGradientFrame) return;

        long now = Stopwatch.GetTimestamp();
        long previousSample = Volatile.Read(ref lastAnimatedGradientSampleTimestamp);

        if (previousSample != 0 && Stopwatch.GetElapsedTime(previousSample, now).TotalMilliseconds < 66d) return;
        if (Interlocked.CompareExchange(ref animatedFrameBusy, 1, 0) != 0) return;

        Volatile.Write(ref lastAnimatedGradientSampleTimestamp, now);

        ProfileState? state = drawable.CurrentState;

        if (state is null)
        {
            Volatile.Write(ref animatedFrameBusy, 0);

            return;
        }

        long generation = Volatile.Read(ref profileRequestGeneration);
        CancellationTokenSource request = new();
        CancellationTokenSource? previous = Interlocked.Exchange(ref animatedFrameRequest, request);

        previous?.Cancel();

        CancellationToken token = request.Token;
        double frameTime = drawable.Elapsed;

        try
        {
            LinearGradientPaint[] rows = await Task.Run(
                () => ThemeEffectsDrawable.PrepareAnimatedGradientFrame(state, frameTime, token), token).ConfigureAwait(false);

            token.ThrowIfCancellationRequested();

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (token.IsCancellationRequested 
                    || generation != Volatile.Read(ref profileRequestGeneration) 
                    || !ReferenceEquals(drawable.CurrentState, state)) return;

                drawable.SetAnimatedGradientRows(rows);
                Canvas.Invalidate();
            }).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Profile or a newer frame request superseded this render pass.
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Animated gradient frame: {exception}");
        }
        finally
        {
            Interlocked.CompareExchange(ref animatedFrameRequest, null, request);
            request.Dispose();
            Volatile.Write(ref animatedFrameBusy, 0);
        }
    }
}
