using ColorCoreLib.Models;
using System.Diagnostics;
using Theme.Controls.Maui.Enums;
using Theme.Maui.Models;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;
using MauiGradientStop = Microsoft.Maui.Controls.GradientStop;

namespace Theme.Maui.Services;

/// <summary>
/// Projects the selected background into dynamic application colors and control metrics.
/// </summary>
public static class ThemeAppearanceResolver
{
    private static readonly Dictionary<string, ColorTween> ColorTweens = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, BrushTween> BrushTweens = new(StringComparer.Ordinal);
    private static IDispatcherTimer? transitionTimer;
    private static readonly TimeSpan DefaultTransitionDuration = TimeSpan.FromMilliseconds(480);
    private static TimeSpan activeTransitionDuration = DefaultTransitionDuration;
    private static readonly object ApplySync = new();
    private static CancellationTokenSource? pendingApply;
    private static long applyRequestId;

    /// <summary>
    /// Invalidates a pending theme calculation immediately when newer input arrives.
    /// </summary>
    public static void CancelPending()
    {
        CancellationTokenSource? pending;

        lock (ApplySync)
        {
            Interlocked.Increment(ref applyRequestId);

            pending = pendingApply;
            pendingApply = null;
        }

        pending.CancelSafely();
    }

    /// <summary>
    /// Schedules theme calculation on a worker thread and applies only the latest completed result.
    /// ResourceDictionary and MAUI brushes are created or mutated exclusively on the UI thread.
    /// </summary>
    public static Task<bool> ApplyLatestAsync(
        this ThemeProfile source,
        IReadOnlyList<ColorRgba>? mediaPalette = null,
        bool forcePalette = false,
        TimeSpan? animationDuration = null,
        CancellationToken cancellationToken = default)
    {
        CancellationTokenSource request = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        CancellationTokenSource? previous;
        long requestId;

        lock (ApplySync)
        {
            requestId = ++applyRequestId;
            previous = pendingApply;
            pendingApply = request;
        }

        previous.CancelSafely();

        return source.PrepareAndApplyLatestAsync(mediaPalette, forcePalette, animationDuration, request, requestId);
    }

    /// <summary>
    /// Compatibility entry point; calculation is still moved off the UI thread.
    /// </summary>
    public static void Apply(
        this ThemeProfile source,
        IReadOnlyList<ColorRgba>? mediaPalette = null,
        bool forcePalette = false,
        TimeSpan? animationDuration = null) => _ = source.ApplyLatestAsync(mediaPalette, forcePalette, animationDuration);

    private static async Task<bool> PrepareAndApplyLatestAsync(
        this ThemeProfile source,
        IReadOnlyList<ColorRgba>? mediaPalette,
        bool forcePalette,
        TimeSpan? animationDuration,
        CancellationTokenSource request,
        long requestId)
    {
        CancellationToken token = request.Token;

        try
        {
            AppearancePlan plan = await Task.Run(
                () => source.PrepareAppearance(mediaPalette, forcePalette, token), token).ConfigureAwait(false);

            token.ThrowIfCancellationRequested();

            bool applied = false;

            await MainThread.InvokeOnMainThreadAsync(() =>
            {
                if (token.IsCancellationRequested || requestId != Volatile.Read(ref applyRequestId)) return;

                plan.ApplyPreparedAppearance(animationDuration);

                applied = true;
            }).ConfigureAwait(false);

            return applied;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Theme appearance calculation: {exception}");

            return false;
        }
        finally
        {
            lock (ApplySync)
            {
                if (ReferenceEquals(pendingApply, request)) pendingApply = null;
            }

            request.Dispose();
        }
    }

    private static AppearancePlan PrepareAppearance(
        this ThemeProfile source,
        IReadOnlyList<ColorRgba>? mediaPalette,
        bool forcePalette,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ThemeProfile profile = source.Normalize();
        bool isMediaBackground = profile.BackgroundKind is
            ThemeBackgroundKind.Image or ThemeBackgroundKind.Video or ThemeBackgroundKind.YouTube or
            ThemeBackgroundKind.Audio or ThemeBackgroundKind.WallpaperEngine;
        bool useMediaPalette = (isMediaBackground || forcePalette) && mediaPalette is { Count: > 0 };
        bool gradientInterface = profile.InterfaceColorMode == ThemeInterfaceColorMode.Gradient;
        (ColorRgba firstAccent, ColorRgba secondAccent) = profile.ResolveAccentPair(mediaPalette, useMediaPalette);

        cancellationToken.ThrowIfCancellationRequested();

        ColorRgba anchor = useMediaPalette || gradientInterface
            ? firstAccent
            : profile.BackgroundKind switch
            {
                ThemeBackgroundKind.Gradient => profile.Gradient.SampleAt(0.5f, 0.5f),
                ThemeBackgroundKind.Palette when profile.Palette.Count > 0 => profile.Palette[profile.Palette.Count / 2],
                _ => profile.BaseColor
            };
        Color anchorColor = anchor.ToColor();
        Color accent = gradientInterface ? firstAccent.ToColor() : anchorColor;
        Color secondaryAccent = gradientInterface ? secondAccent.ToColor() : anchorColor;
        float luminance = anchor.Luminance;
        Color text = luminance > 0.53f ? Color.FromArgb("#101521") : Color.FromArgb("#F5F7FF");
        Color muted = text.Mix(anchorColor, 0.38f);
        ThemeInterfaceSettings ui = profile.Interface.Normalize();
        Color surfaceBase = anchorColor.Mix(Color.FromArgb("#0B1020"), gradientInterface ? 0.48f : 0.72f);
        Color surface = ui.GlassEnabled ? surfaceBase.Mix(Colors.White, 0.08f).WithAlpha(ui.GlassOpacity) : surfaceBase;
        Color elevated = surfaceBase.Mix(accent, gradientInterface ? 0.12f : 0.14f);

        if (gradientInterface) elevated = elevated.Mix(secondaryAccent, 0.12f);
        if (ui.GlassEnabled) elevated = elevated.WithAlpha(Math.Min(1f, ui.GlassOpacity + 0.12f));

        float candyStrength = ui.CandyStrength;
        Color surfaceGradientStart = gradientInterface ? surface.Mix(accent, 0.22f) : surface;
        Color surfaceGradientEnd = gradientInterface ? surface.Mix(secondaryAccent, 0.54f) : surface;
        Color elevatedGradientStart = gradientInterface ? elevated.Mix(accent, 0.16f) : elevated;
        Color elevatedGradientEnd = gradientInterface ? elevated.Mix(secondaryAccent, 0.58f) : elevated;

        if (ui.DepthEnabled)
        {
            float depth = ui.DepthStrength;
            Color lowerShade = Color.FromArgb("#060910");
            surfaceGradientStart = surfaceGradientStart.Mix(Colors.White, 0.025f + depth * 0.055f);
            surfaceGradientEnd = surfaceGradientEnd.Mix(lowerShade, 0.075f + depth * 0.12f);
            elevatedGradientStart = elevatedGradientStart.Mix(Colors.White, 0.035f + depth * 0.065f);
            elevatedGradientEnd = elevatedGradientEnd.Mix(lowerShade, 0.095f + depth * 0.14f);
        }

        Color selectedSurface = surfaceBase.Mix(accent, gradientInterface ? 0.34f : 0.2f);
        Color selectedGradientEnd = gradientInterface ? selectedSurface.Mix(secondaryAccent, 0.5f) : selectedSurface;
        Color borderColor = text.Mix(anchorColor, 0.72f).WithAlpha(ui.GlassEnabled ? 0.58f : 0.9f);
        Color depthBorderTop = ui.DepthEnabled
            ? borderColor.Mix(Colors.White, 0.22f + ui.DepthStrength * 0.2f) : borderColor;
        Color depthBorderBottom = ui.DepthEnabled 
            ? borderColor.Mix(Color.FromArgb("#060910"), 0.32f + ui.DepthStrength * 0.24f) : borderColor;
        int controlVariant = Math.Clamp(ui.ControlVariant, 0, 3);
        Color controlStart;
        Color controlEnd;
        Color controlText;
        Color controlBorder;

        switch (controlVariant)
        {
            case 0:
                controlStart = surfaceBase.Mix(accent, 0.13f);
                controlEnd = controlStart.Mix(secondaryAccent, 0.04f);
                controlText = accent;
                controlBorder = accent.WithAlpha(0.52f);
                break;
            case 2:
                controlStart = surfaceBase.Mix(accent, 0.24f).WithAlpha(0.84f);
                controlEnd = surfaceBase.Mix(secondaryAccent, 0.3f).WithAlpha(0.72f);
                controlText = text;
                controlBorder = Colors.White.WithAlpha(0.48f);
                break;
            case 3:
                controlStart = accent.Mix(Colors.White, 0.22f + candyStrength * 0.12f);
                controlEnd = accent.Mix(secondaryAccent, 0.34f).Mix(Color.FromArgb("#552B82"), 0.08f);
                controlText = Colors.White;
                controlBorder = Colors.White.WithAlpha(0.62f);
                break;
            default: 
                controlStart = accent;
                controlEnd = accent.Mix(secondaryAccent, 0.18f);
                controlText = Colors.White;
                controlBorder = accent.Mix(Colors.White, 0.24f);
                break;
        }

        if (ui.CandyEnabled && controlVariant != 3)
        {
            controlStart = controlStart.Mix(accent, 0.1f + candyStrength * 0.08f);
            controlEnd = controlEnd.Mix(secondaryAccent, 0.12f + candyStrength * 0.1f);
            controlBorder = controlBorder.Mix(controlEnd, 0.12f + candyStrength * 0.08f);
        }
        if (ui.DepthEnabled) controlBorder = controlBorder.Mix(Colors.White, 0.12f + ui.DepthStrength * 0.22f);

        Color inputStart;
        Color inputEnd;

        switch (controlVariant)
        {
            case 0:
                inputStart = surfaceBase;
                inputEnd = surfaceBase.Mix(accent, 0.035f);
                break;
            case 2:
                inputStart = surfaceBase.Mix(accent, 0.12f).WithAlpha(0.82f);
                inputEnd = surfaceBase.Mix(secondaryAccent, 0.18f).WithAlpha(0.72f);
                break;
            case 3:
                inputStart = controlStart.Mix(surfaceBase, 0.58f);
                inputEnd = controlEnd.Mix(surfaceBase, 0.42f);
                break;
            default:
                inputStart = surfaceBase.Mix(accent, 0.08f);
                inputEnd = surfaceBase.Mix(secondaryAccent, 0.09f);
                break;
        }

        if (ui.CandyEnabled && controlVariant != 3)
        {
            inputStart = inputStart.Mix(accent, 0.08f + candyStrength * 0.06f);
            inputEnd = inputEnd.Mix(secondaryAccent, 0.1f + candyStrength * 0.08f);
        }

        cancellationToken.ThrowIfCancellationRequested();

        return new AppearancePlan(
        [
            ("Theme.Colors.Background", anchorColor),
            ("Theme.Colors.Surface", surface),
            ("Theme.Colors.SurfaceElevated", elevated),
            ("Theme.Brushes.Surface", ui.CandyEnabled
                ? surface.CreateCandyBrushPlan(surface, candyStrength)
                : new GradientBrushPlan(surfaceGradientStart, surfaceGradientEnd)),
            ("Theme.Brushes.SurfaceElevated", ui.CandyEnabled
                ? elevated.CreateCandyBrushPlan(elevated, candyStrength)
                : new GradientBrushPlan(elevatedGradientStart, elevatedGradientEnd)),
            ("Theme.Brushes.SurfaceSelected", ui.CandyEnabled
                ? selectedSurface.CreateCandyBrushPlan(selectedGradientEnd, candyStrength)
                : new GradientBrushPlan(selectedSurface, selectedGradientEnd)),
            ("Theme.Brushes.Control", ui.CandyEnabled || controlVariant == 3
                ? controlStart.CreateCandyBrushPlan(controlEnd, candyStrength)
                : new GradientBrushPlan(controlStart, controlEnd)),
            ("Theme.Brushes.Input", ui.CandyEnabled
                ? inputStart.CreateCandyBrushPlan(inputEnd, candyStrength)
                : new GradientBrushPlan(inputStart, inputEnd)),
            ("Theme.Colors.InterfaceColorMode", profile.InterfaceColorMode),
            ("Theme.Colors.Text", text),
            ("Theme.Colors.Muted", muted),
            ("Theme.Colors.Accent", accent),
            ("Theme.Colors.AccentSoft", accent.WithAlpha(0.28f)),
            ("Theme.Colors.AccentSecondary", secondaryAccent),
            ("Theme.Colors.AccentSecondarySoft", secondaryAccent.WithAlpha(0.28f)),
            ("Theme.Colors.ControlBackground", controlStart),
            ("Theme.Colors.ControlText", controlText),
            ("Theme.Colors.ControlBorder", controlBorder),
            ("Theme.Colors.Border", borderColor),
            ("Theme.Brushes.DepthBorder", new GradientBrushPlan(depthBorderTop, depthBorderBottom)),
            ("Theme.Colors.HeaderBackground", surface.WithAlpha(ui.GlassEnabled ? ui.GlassOpacity : 0.94f)),
            ("Theme.Metrics.CornerRadius", (int)MathF.Round(ui.CornerRadius)),
            ("Theme.Metrics.ControlHeight", 44d),
            ("Theme.Metrics.BorderThickness", ui.DepthEnabled ? 1d + ui.DepthStrength * 1.1d : 1d),
            ("Theme.Metrics.ControlBorderThickness",
                (controlVariant == 0 ? 1d : controlVariant == 2 ? 1.2d : 0.8d) + (ui.DepthEnabled ? ui.DepthStrength * 0.9d : 0d)),
            ("Theme.Interface.ControlVariant", (ThemeControlVariant)controlVariant),
            ("Theme.Interface.CandyEnabled", ui.CandyEnabled),
            ("Theme.Interface.GlassEnabled", ui.GlassEnabled),
            ("Theme.Interface.DepthEnabled", ui.DepthEnabled),
            ("Theme.Interface.CandyStrength", ui.CandyStrength),
            ("Theme.Interface.GlassOpacity", ui.GlassOpacity),
            ("Theme.Interface.DepthStrength", ui.DepthStrength),
            ("Theme.Text.FontSize", profile.Text.FontSize),
            ("Theme.Text.FontFamily", ThemeTextSettingsApplier.ResolveFontFamily(profile.Text.FontFamily))
        ],
        profile.Text.Normalize(),
        ui);
    }

    private static void ApplyPreparedAppearance(this AppearancePlan plan, TimeSpan? animationDuration)
    {
        ResourceDictionary? resources = Application.Current?.Resources;

        if (resources is null) return;

        activeTransitionDuration = animationDuration ?? DefaultTransitionDuration;

        foreach ((string key, object plannedValue) in plan.Resources)
        {
            object value = plannedValue switch
            {
                GradientBrushPlan gradient => gradient.Start.CreateGradientBrush(gradient.End),
                CandyBrushPlan candy => candy.CreateGradientBrush(),
                _ => plannedValue
            };

            resources.Set(key, value);
        }

        ThemeInterfaceSettingsApplier.Apply(plan.Interface);
        ThemeTextSettingsApplier.Apply(plan.Text);
    }

    private static void Set(this ResourceDictionary resources, string key, object value)
    {
        resources.TryGetValue(key, out object? currentValue);

        if (value is Color targetColor && currentValue is Color currentColor && currentColor.ColorsEqual(targetColor))
        {
            ColorTweens.Remove(key);
            BrushTweens.Remove(key);

            return;
        }
        if (value is LinearGradientBrush targetBrush &&
            currentValue is LinearGradientBrush currentBrush &&
            currentBrush.BrushesEqual(targetBrush))
        {
            ColorTweens.Remove(key);
            BrushTweens.Remove(key);

            return;
        }
        if (value is not (Color or LinearGradientBrush) && Equals(currentValue, value)) return;
        if (activeTransitionDuration <= TimeSpan.Zero)
        {
            ColorTweens.Remove(key);
            BrushTweens.Remove(key);

            resources[key] = value;

            return;
        }
        if (value is Color nextColor && currentValue is Color previousColor)
        {
            ColorTweens[key] = new ColorTween(previousColor, nextColor, Stopwatch.GetTimestamp(), activeTransitionDuration);

            resources.EnsureTransitionTimer();

            return;
        }
        if (value is LinearGradientBrush nextBrush &&
            currentValue is LinearGradientBrush previousBrush &&
            previousBrush.GradientStops.Count == nextBrush.GradientStops.Count)
        {
            BrushTweens[key] = new BrushTween(
                previousBrush.CloneBrush(),
                nextBrush.CloneBrush(),
                Stopwatch.GetTimestamp(),
                activeTransitionDuration);

            resources.EnsureTransitionTimer();

            return;
        }

        ColorTweens.Remove(key);
        BrushTweens.Remove(key);

        resources[key] = value;
    }

    private static bool BrushesEqual(this LinearGradientBrush left, LinearGradientBrush right)
    {
        if (left.StartPoint != right.StartPoint ||
            left.EndPoint != right.EndPoint ||
            left.GradientStops.Count != right.GradientStops.Count) return false;

        for (int index = 0; index < left.GradientStops.Count; index++)
        {
            MauiGradientStop first = left.GradientStops[index];
            MauiGradientStop second = right.GradientStops[index];

            if (!first.Color.ColorsEqual(second.Color) || Math.Abs(first.Offset - second.Offset) >= 0.001d) return false;
        }

        return true;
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
        new((float)(from.Red + (to.Red - from.Red) * progress),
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

        foreach (MauiGradientStop stop in brush.GradientStops) clone.GradientStops.Add(new MauiGradientStop(stop.Color, stop.Offset));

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
            stops.Add(new MauiGradientStop(
                from.GradientStops[i].Color.Interpolate(to.GradientStops[i].Color, progress),
                (float)(from.GradientStops[i].Offset +
                (to.GradientStops[i].Offset - from.GradientStops[i].Offset) * progress)));
        }

        result.GradientStops = stops;

        return result;
    }

    private static (ColorRgba Primary, ColorRgba Secondary) ResolveAccentPair(
        this ThemeProfile profile,
        IReadOnlyList<ColorRgba>? mediaPalette,
        bool useMediaPalette)
    {
        IEnumerable<ColorRgba> source = useMediaPalette
            ? mediaPalette!
            : profile.BackgroundKind switch
            {
                ThemeBackgroundKind.Gradient => profile.Gradient.Stops.Select(stop => stop.Color),
                ThemeBackgroundKind.Palette => profile.Palette,
                _ => new[] { profile.BaseColor }
            };

        (ColorRgba Color, float Score)[] ranked = source
            .Where(color => color.A > 0.05f)
            .Distinct()
            .Select((color, index) => (color, color.GetAccentScore(index)))
            .ToArray();

        if (ranked.Length == 0) return (profile.BaseColor, profile.BaseColor.CreateSecondaryAccent());

        ColorRgba primary = ranked.OrderByDescending(item => item.Score).First().Color;
        (ColorRgba Color, float Score)[] alternatives = ranked.Where(item => item.Color != primary).ToArray();

        if (alternatives.Length == 0) return (primary, primary.CreateSecondaryAccent());

        ColorRgba secondary = alternatives
            .OrderByDescending(item => item.Score * (0.2f + 0.8f * item.Color.ColorDistance(primary)))
            .First().Color;

        if (primary.ColorDistance(secondary) < 0.08f) secondary = primary.CreateSecondaryAccent();

        return (primary, secondary);
    }

    private static float GetAccentScore(this ColorRgba color, int sourceIndex)
    {
        (float _, float saturation, float value) = color.ToHsv();
        float chromaScore = 0.28f + 0.72f * saturation;
        float brightnessScore = 0.38f + 0.62f * value;
        float sourcePriority = 1f / (1f + sourceIndex * 0.08f);

        return chromaScore * brightnessScore * sourcePriority;
    }

    private static float ColorDistance(this ColorRgba left, ColorRgba right)
    {
        float red = left.R - right.R;
        float green = left.G - right.G;
        float blue = left.B - right.B;

        return MathF.Sqrt(red * red + green * green + blue * blue) / 1.7320508f;
    }

    private static ColorRgba CreateSecondaryAccent(this ColorRgba primary)
    {
        (float hue, float saturation, float value) = primary.ToHsv();
        float secondaryHue = hue + (saturation < 0.16f ? 156f : 48f);
        float secondarySaturation = Math.Clamp(Math.Max(saturation, 0.52f) * 0.82f, 0.42f, 0.92f);
        float secondaryValue = Math.Clamp(Math.Max(value, 0.56f), 0.48f, 0.94f);

        return ColorRgba.FromHsv(secondaryHue, secondarySaturation, secondaryValue, primary.A);
    }

    private static Color ToColor(this ColorRgba color) => new(color.R, color.G, color.B, color.A);

    private static LinearGradientBrush CreateGradientBrush(this Color start, Color end) => new()
    {
        StartPoint = new Point(0, 0),
        EndPoint = new Point(1, 1),
        GradientStops = new GradientStopCollection
        {
            new MauiGradientStop(start, 0),
            new MauiGradientStop(end, 1)
        }
    };

    private static CandyBrushPlan CreateCandyBrushPlan(this Color topBase, Color bodyBase, float strength)
    {
        strength = Math.Clamp(strength, 0f, 1f);

        Color body = topBase.Mix(bodyBase, 0.34f);
        Color top = topBase.Mix(Colors.White, 0.06f + strength * 0.05f);
        Color highlight = topBase.Mix(Colors.White, 0.4f + strength * 0.26f);
        Color shadow = body.Mix(Color.FromArgb("#080A12"), 0.2f + strength * 0.18f);

        return new CandyBrushPlan(top, highlight, body, shadow);
    }

    private static LinearGradientBrush CreateGradientBrush(this CandyBrushPlan candy) => new()
    {
        StartPoint = new Point(0, 0),
        EndPoint = new Point(0, 1),
        GradientStops = new GradientStopCollection
        {
            new MauiGradientStop(candy.Top, 0),
            new MauiGradientStop(candy.Highlight, 0.1f),
            new MauiGradientStop(candy.Body, 0.2f),
            new MauiGradientStop(candy.Body.Mix(candy.Shadow, 0.28f), 0.74f),
            new MauiGradientStop(candy.Shadow, 1)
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

    private static void CancelSafely(this CancellationTokenSource? source)
    {
        try
        {
            source?.Cancel();
        }
        catch (ObjectDisposedException) { }
    }
}
