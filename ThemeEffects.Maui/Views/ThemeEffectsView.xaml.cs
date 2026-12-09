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

    public ThemeEffectsView()
    {
        InitializeComponent();

        Canvas.Drawable = drawable;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public void SetProfile(ThemeProfile profile)
    {
        drawable.Profile = profile.Normalize();

        UpdateTimer();
        Canvas.Invalidate();
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        timer ??= Dispatcher.CreateTimer();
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
        if (timer is null) return;

        bool animated = drawable.Profile.Effects.Any(effect => effect.IsEnabled && effect.Kind != ThemeCoreLib.Enums.ThemeEffectKind.BackgroundBlur);
        
        if (!animated)
        {
            if (timer.IsRunning) timer.Stop();

            return;
        }

        timer.Interval = TimeSpan.FromMilliseconds(Environment.ProcessorCount <= 2 ? 66 : Environment.ProcessorCount <= 4 ? 45 : 33);

        if (IsLoaded && !timer.IsRunning) timer.Start();
    }

    private void OnTick(object? sender, EventArgs e)
    {
        drawable.Advance((float)(timer?.Interval.TotalSeconds ?? 0.033));
        Canvas.Invalidate();
    }
}