using System.Diagnostics;
using ColorCoreLib.Models;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;

namespace Theme.Maui.Services;

/// <summary>
/// Projects the selected background into dynamic application colors and control metrics.
/// </summary>
public static class ThemeAppearanceResolver
{
    private sealed record ColorTween(Color From, Color To, long StartedAt, TimeSpan Duration);
    private sealed record BrushTween(LinearGradientBrush From, LinearGradientBrush To, long StartedAt, TimeSpan Duration);
    private static readonly Dictionary<string, ColorTween> ColorTweens = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, BrushTween> BrushTweens = new(StringComparer.Ordinal);
    private static IDispatcherTimer? transitionTimer;
    private static readonly TimeSpan DefaultTransitionDuration = TimeSpan.FromMilliseconds(480);
    private static TimeSpan activeTransitionDuration = DefaultTransitionDuration;

    public static void Apply(
        this ThemeProfile source,
        IReadOnlyList<ColorRgba>? mediaPalette = null,
        bool forcePalette = false,
        TimeSpan? animationDuration = null)
    {
        if (!MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(() => source.Apply(mediaPalette, forcePalette, animationDuration));

            return;
        }

        ResourceDictionary? resources = Application.Current?.Resources;

        if (resources is null) return;

        activeTransitionDuration = animationDuration ?? DefaultTransitionDuration;
        ThemeProfile profile = source.Normalize();
        bool isMediaBackground = profile.BackgroundKind is
            ThemeBackgroundKind.Image or ThemeBackgroundKind.Video or ThemeBackgroundKind.YouTube or
            ThemeBackgroundKind.Audio or ThemeBackgroundKind.WallpaperEngine;
        bool useMediaPalette = (isMediaBackground || forcePalette) && mediaPalette is { Count: > 0 };
        ColorRgba anchor = useMediaPalette
            ? mediaPalette![0]
            : profile.BackgroundKind switch
            {
                ThemeBackgroundKind.Gradient => profile.Gradient.SampleAt(0.5f, 0.5f),
                ThemeBackgroundKind.Palette when profile.Palette.Count > 0 => profile.Palette[profile.Palette.Count / 2],
                _ => profile.BaseColor
            };
        ColorRgba accentSource = profile.InterfaceColorMode == ThemeInterfaceColorMode.Solid
            ? anchor
            : useMediaPalette && mediaPalette!.Count > 1
                ? mediaPalette[1]
                : profile.BackgroundKind switch
                {
                    ThemeBackgroundKind.Gradient => profile.Gradient.Stops[^1].Color,
                    ThemeBackgroundKind.Palette when profile.Palette.Count > 1 => profile.Palette[1],
                    _ => profile.BaseColor
                };

        Color anchorColor = anchor.ToColor();
        Color accent = accentSource.ToColor();
        float luminance = anchor.R * 0.2126f + anchor.G * 0.7152f + anchor.B * 0.0722f;
        Color text = luminance > 0.53f ? Color.FromArgb("#101521") : Color.FromArgb("#F5F7FF");
        Color muted = text.Mix(anchorColor, 0.38f);
        ThemeInterfaceSettings ui = profile.Interface.Normalize();

        Color surfaceBase = anchorColor.Mix(Color.FromArgb("#0B1020"), 0.72f);
        Color surface = ui.GlassEnabled ? surfaceBase.Mix(Colors.White, 0.08f).WithAlpha(ui.GlassOpacity) : surfaceBase;
        Color elevated = ui.GlassEnabled ? surfaceBase.Mix(accent, 0.14f).WithAlpha(Math.Min(1f, ui.GlassOpacity + 0.12f)) : surfaceBase.Mix(accent, 0.14f);

        if (ui.CandyEnabled)
        {
            accent = accent.Mix(Colors.White, 0.12f + ui.CandyStrength * 0.22f);
            elevated = elevated.Mix(accent, 0.1f + ui.CandyStrength * 0.12f);
        }

        bool gradientInterface = profile.InterfaceColorMode == ThemeInterfaceColorMode.Gradient;

        Color surfaceGradientEnd = surface.Mix(accent, gradientInterface ? 0.58f : 0f);
        Color elevatedGradientEnd = elevated.Mix(accent, gradientInterface ? 0.72f : 0f);
        Color selectedSurface = surfaceBase.Mix(accent, gradientInterface ? 0.34f : 0.2f);
        Color selectedGradientEnd = selectedSurface.Mix(anchorColor, gradientInterface ? 0.52f : 0f);

        Brush surfaceBrush = surface.CreateGradientBrush(surfaceGradientEnd);
        Brush elevatedBrush = elevated.CreateGradientBrush(elevatedGradientEnd);
        Brush selectedBrush = selectedSurface.CreateGradientBrush(selectedGradientEnd);

        resources.Set("Theme.Colors.Background", anchorColor);
        resources.Set("Theme.Colors.Surface", surface);
        resources.Set("Theme.Colors.SurfaceElevated", elevated);
        resources.Set("Theme.Brushes.Surface", surfaceBrush);
        resources.Set("Theme.Brushes.SurfaceElevated", elevatedBrush);
        resources.Set("Theme.Brushes.SurfaceSelected", selectedBrush);
        resources.Set("Theme.Colors.InterfaceColorMode", profile.InterfaceColorMode);
        resources.Set("Theme.Colors.Text", text);
        resources.Set("Theme.Colors.Muted", muted);
        resources.Set("Theme.Colors.Accent", accent);
        resources.Set("Theme.Colors.AccentSoft", accent.WithAlpha(0.28f));
        resources.Set("Theme.Colors.Border", text.Mix(anchorColor, 0.72f).WithAlpha(ui.GlassEnabled ? 0.58f : 0.9f));
        resources.Set("Theme.Colors.HeaderBackground", surface.WithAlpha(ui.GlassEnabled ? ui.GlassOpacity : 0.94f));
        resources.Set("Theme.Metrics.CornerRadius", (int)MathF.Round(ui.CornerRadius));
        resources.Set("Theme.Metrics.ControlHeight", ui.CandyEnabled ? 48d : 44d);
        resources.Set("Theme.Metrics.BorderThickness", ui.DepthEnabled ? 1d + ui.DepthStrength * 0.65d : 1d);
        resources.Set("Theme.Interface.CandyEnabled", ui.CandyEnabled);
        resources.Set("Theme.Interface.GlassEnabled", ui.GlassEnabled);
        resources.Set("Theme.Interface.DepthEnabled", ui.DepthEnabled);
        resources.Set("Theme.Interface.CandyStrength", ui.CandyStrength);
        resources.Set("Theme.Interface.GlassOpacity", ui.GlassOpacity);
        resources.Set("Theme.Interface.DepthStrength", ui.DepthStrength);
    }

    private static void Set(this ResourceDictionary resources, string key, object value)
    {
        if (value is Color targetColor &&
            resources.TryGetValue(key, out object? currentValue) &&
            currentValue is Color currentColor &&
            !currentColor.ColorsEqual(targetColor))
        {
            ColorTweens[key] = new ColorTween(currentColor, targetColor, Stopwatch.GetTimestamp(), activeTransitionDuration);

            resources.EnsureTransitionTimer();

            return;
        }

        if (value is LinearGradientBrush targetBrush &&
            resources.TryGetValue(key, out currentValue) &&
            currentValue is LinearGradientBrush currentBrush &&
            currentBrush.GradientStops.Count == targetBrush.GradientStops.Count)
        {
            BrushTweens[key] = 
                new BrushTween(currentBrush.CloneBrush(), targetBrush.CloneBrush(), Stopwatch.GetTimestamp(), activeTransitionDuration);

            resources.EnsureTransitionTimer();
            
            return;
        }

        resources[key] = value;
    }

    private static void EnsureTransitionTimer(this ResourceDictionary resources)
    {
        if (transitionTimer is not null)
        {
            if (!transitionTimer.IsRunning) transitionTimer.Start();

            return;
        }

        transitionTimer = Application.Current?.Dispatcher.CreateTimer();

        if (transitionTimer is null) return;

        transitionTimer.Interval = TimeSpan.FromMilliseconds(16);
        transitionTimer.IsRepeating = true;
        transitionTimer.Tick += (_, _) => resources.AdvanceTransitions();
        transitionTimer.Start();
    }

    private static void AdvanceTransitions(this ResourceDictionary resources)
    {
        long now = Stopwatch.GetTimestamp();
        bool hasTransitions = false;

        foreach ((string key, ColorTween tween) in ColorTweens.ToArray())
        {
            double progress = 
                Math.Clamp(Stopwatch.GetElapsedTime(tween.StartedAt, now).TotalMilliseconds / tween.Duration.TotalMilliseconds, 0d, 1d);

            resources[key] = tween.From.Interpolate(tween.To, progress.Ease());

            if (progress >= 1d) ColorTweens.Remove(key);
            else hasTransitions = true;
        }

        foreach ((string key, BrushTween tween) in BrushTweens.ToArray())
        {
            double progress = 
                Math.Clamp(Stopwatch.GetElapsedTime(tween.StartedAt, now).TotalMilliseconds / tween.Duration.TotalMilliseconds, 0d, 1d);

            resources[key] = tween.From.Interpolate(tween.To, progress.Ease());

            if (progress >= 1d) BrushTweens.Remove(key);
            else hasTransitions = true;
        }

        if (hasTransitions) return;

        transitionTimer?.Stop();
        transitionTimer = null;
    }

    private static double Ease(this double value) => value * value * value * (value * (value * 6d - 15d) + 10d);

    private static bool ColorsEqual(this Color left, Color right) =>
        Math.Abs(left.Red - right.Red) < 0.001f &&
        Math.Abs(left.Green - right.Green) < 0.001f &&
        Math.Abs(left.Blue - right.Blue) < 0.001f &&
        Math.Abs(left.Alpha - right.Alpha) < 0.001f;

    private static Color Interpolate(this Color from, Color to, double progress) =>
        new(
            (float)(from.Red + (to.Red - from.Red) * progress),
            (float)(from.Green + (to.Green - from.Green) * progress),
            (float)(from.Blue + (to.Blue - from.Blue) * progress),
            (float)(from.Alpha + (to.Alpha - from.Alpha) * progress));

    private static LinearGradientBrush CloneBrush(this LinearGradientBrush brush)
    {
        LinearGradientBrush clone = new()
        {
            StartPoint = brush.StartPoint,
            EndPoint = brush.EndPoint
        };

        foreach (Microsoft.Maui.Controls.GradientStop stop in brush.GradientStops)
            clone.GradientStops.Add(new Microsoft.Maui.Controls.GradientStop(stop.Color, stop.Offset));

        return clone;
    }

    private static LinearGradientBrush Interpolate(this LinearGradientBrush from, LinearGradientBrush to, double progress)
    {
        LinearGradientBrush result = new()
        {
            StartPoint = new Point(
                from.StartPoint.X + (to.StartPoint.X - from.StartPoint.X) * progress,
                from.StartPoint.Y + (to.StartPoint.Y - from.StartPoint.Y) * progress),
            EndPoint = new Point(
                from.EndPoint.X + (to.EndPoint.X - from.EndPoint.X) * progress,
                from.EndPoint.Y + (to.EndPoint.Y - from.EndPoint.Y) * progress)
        };

        GradientStopCollection stops = [];

        for (int i = 0; i < from.GradientStops.Count; i++)
        {
            stops.Add(new Microsoft.Maui.Controls.GradientStop(
                from.GradientStops[i].Color.Interpolate(to.GradientStops[i].Color, progress),
                (float)(from.GradientStops[i].Offset +
                (to.GradientStops[i].Offset - from.GradientStops[i].Offset) * progress)));
        }

        result.GradientStops = stops;

        return result;
    }

    private static Color ToColor(this ColorRgba color) => new(color.R, color.G, color.B, color.A);

    private static LinearGradientBrush CreateGradientBrush(this Color start, Color end) => new()
    {
        StartPoint = new Point(0, 0),
        EndPoint = new Point(1, 1),
        GradientStops = new GradientStopCollection
        {
            new Microsoft.Maui.Controls.GradientStop(start, 0),
            new Microsoft.Maui.Controls.GradientStop(end, 1)
        }
    };

    private static Color Mix(this Color first, Color second, float amount)
    {
        amount = Math.Clamp(amount, 0f, 1f);

        return new Color(
            first.Red + (second.Red - first.Red) * amount,
            first.Green + (second.Green - first.Green) * amount,
            first.Blue + (second.Blue - first.Blue) * amount,
            first.Alpha + (second.Alpha - first.Alpha) * amount);
    }

    private static Color WithAlpha(this Color color, float alpha) => new(color.Red, color.Green, color.Blue, Math.Clamp(alpha, 0f, 1f));
}
