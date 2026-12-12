using ColorCoreLib.Enums;
using ColorCoreLib.Models;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;
using CoreGradientStop = ColorCoreLib.Models.GradientStop;

namespace ThemeEffects.Maui.Models;

/// <summary>
/// Renders the theme effects preview using the active profile and optional audio spectrum.
/// </summary>
internal sealed class ThemeEffectsDrawable : IDrawable
{
    private static readonly string[][] MatrixDigitPatterns =
    [
        ["01110", "10001", "10011", "10101", "11001", "10001", "01110"],
        ["00100", "01100", "00100", "00100", "00100", "00100", "01110"],
        ["01110", "10001", "00001", "00010", "00100", "01000", "11111"],
        ["11110", "00001", "00001", "01110", "00001", "00001", "11110"],
        ["00010", "00110", "01010", "10010", "11111", "00010", "00010"],
        ["11111", "10000", "10000", "11110", "00001", "00001", "11110"],
        ["01110", "10000", "10000", "11110", "10001", "10001", "01110"],
        ["11111", "00001", "00010", "00100", "01000", "01000", "01000"],
        ["01110", "10001", "10001", "01110", "10001", "10001", "01110"],
        ["01110", "10001", "10001", "01111", "00001", "00001", "01110"]
    ];

    private static bool RequiresSampledGradient(ColorGradient gradient) =>
        gradient.Type is GradientType.Radial or GradientType.Diamond or GradientType.Conic or GradientType.Spiral or GradientType.Reflected ||
        gradient.Repeat || gradient.Reflect ||
        gradient.Interpolation != ColorInterpolation.Srgb;

    private double elapsed;
    private ThemeProfile profile = ThemeProfile.Default;
    private ColorGradient normalizedGradient = ThemeProfile.Default.Gradient.Normalize();
    private ThemeEffectSettings? gradientFlow;
    private ThemeEffectSettings? gradientHueCycle;
    private ThemeEffectSettings? gradientPulse;
    private ThemeEffectSettings? gradientRipple;
    private ThemeEffectSettings[] backgroundEffects = [];
    private LinearGradientPaint[] sampledGradientRows = [];
    private LinearGradientPaint[] animatedGradientRows = [];
    private ProfileState? currentState;

    /// <summary>
    /// Gets the last completely prepared profile being rendered.
    /// </summary>
    public ThemeProfile Profile => profile;

    /// <summary>
    /// Gets the current animation clock for asynchronous frame preparation.
    /// </summary>
    internal double Elapsed => elapsed;

    /// <summary>
    /// Gets the immutable render-state snapshot currently used by the drawable.
    /// </summary>
    internal ProfileState? CurrentState => currentState;

    /// <summary>
    /// Indicates whether this profile requires asynchronously sampled animated gradient frames.
    /// </summary>
    internal bool NeedsAnimatedGradientFrame =>
        currentState is { } state 
        && RequiresSampledGradient(state.NormalizedGradient) 
        && (state.GradientFlow is not null 
            || state.GradientHueCycle is not null 
            || state.GradientPulse is not null 
            || state.GradientRipple is not null);

    /// <summary>
    /// Replaces the last complete animated frame without doing sampling work.
    /// </summary>
    internal void SetAnimatedGradientRows(LinearGradientPaint[] rows) => animatedGradientRows = rows;

    /// <summary>
    /// Builds a high-resolution animated gradient frame without touching UI objects.
    /// </summary>
    internal static LinearGradientPaint[] PrepareAnimatedGradientFrame(ProfileState state, double elapsed, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ColorGradient gradient = state.NormalizedGradient;
        ThemeEffectSettings? flow = state.GradientFlow;
        ThemeEffectSettings? hueCycle = state.GradientHueCycle;
        ThemeEffectSettings? pulse = state.GradientPulse;
        ThemeEffectSettings? ripple = state.GradientRipple;

        float hueShift = hueCycle is null ? 0f : (float)(elapsed * 18d * hueCycle.Speed * hueCycle.Intensity % 360d);
        float brightness = pulse is null ? 1f : 1f + 0.12f * pulse.Intensity * MathF.Sin((float)(elapsed * 0.7d * pulse.Speed % Math.Tau));
        float flowPhase = flow is null ? 0f : (float)(elapsed * 0.035d * flow.Speed * flow.Intensity * Math.Tau);
        float flowShift = flow is null ? 0f : (1f - MathF.Cos(flowPhase)) * 0.5f;
        float flowAngle = flow is null ? gradient.AngleDegrees : gradient.AngleDegrees + 18f * MathF.Sin((float)(elapsed * 0.18d * flow.Speed));
        float rippleShift = ripple is null ? 0f : 0.02f * ripple.Speed * ripple.Intensity * MathF.Sin((float)(elapsed * 0.9d));

        IReadOnlyList<CoreGradientStop> sourceStops = state.Profile.BackgroundKind == ThemeBackgroundKind.Palette
            ? state.Profile.Palette.Select((color, index) => new CoreGradientStop(
                state.Profile.Palette.Count <= 1 ? 0f : index / (float)(state.Profile.Palette.Count - 1), color)).ToArray()
            : gradient.Stops;

        CoreGradientStop[] frameStops = new CoreGradientStop[sourceStops.Count];

        for (int index = 0; index < sourceStops.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            CoreGradientStop stop = sourceStops[index];
            ColorRgba color = stop.Color;

            if (hueCycle is not null)
            {
                (float Hue, float Saturation, float Value) hsv = color.ToHsv();
                color = ColorRgba.FromHsv(hsv.Hue + hueShift, hsv.Saturation, hsv.Value, color.A);
            }
            if (Math.Abs(brightness - 1f) > 0.0001f)
            {
                color = new ColorRgba(
                    Math.Clamp(color.R * brightness, 0f, 1f),
                    Math.Clamp(color.G * brightness, 0f, 1f),
                    Math.Clamp(color.B * brightness, 0f, 1f),
                    color.A);
            }

            frameStops[index] = new CoreGradientStop(stop.Offset, color);
        }

        ColorGradient frameGradient = gradient with
        {
            Stops = frameStops,
            AngleDegrees = flowAngle,
            CenterX = Math.Clamp(gradient.CenterX + flowShift * 0.08f + rippleShift * 0.25f, 0.001f, 0.999f),
            CenterY = Math.Clamp(gradient.CenterY + rippleShift * 0.25f, 0.001f, 0.999f),
            Radius = Math.Max(0.01f, gradient.Radius * (1f + rippleShift))
        };

        return CreateSampledGradientRows(frameGradient, 128, 72, cancellationToken);
    }

    /// <summary>
    /// Builds immutable render state and high-resolution gradient caches on a worker thread.
    /// </summary>
    internal static ProfileState PrepareProfile(ThemeProfile source, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ThemeProfile profile = (source ?? ThemeProfile.Default).Normalize();
        ColorGradient normalizedGradient = profile.Gradient.Normalize();

        bool isGradient(ThemeEffectSettings effect, ThemeEffectKind themeEffectKind) => 
            effect.IsEnabled && effect.Target == ThemeEffectTarget.Gradient && effect.Kind == themeEffectKind;

        ThemeEffectSettings? gradientFlow = profile.Effects.FirstOrDefault(effect => isGradient(effect, ThemeEffectKind.GradientFlow));
        ThemeEffectSettings? gradientHueCycle = profile.Effects.FirstOrDefault(effect => isGradient(effect, ThemeEffectKind.GradientHueCycle));
        ThemeEffectSettings? gradientPulse = profile.Effects.FirstOrDefault(effect => isGradient(effect, ThemeEffectKind.GradientPulse));
        ThemeEffectSettings? gradientRipple = profile.Effects.FirstOrDefault(effect => isGradient(effect, ThemeEffectKind.GradientRipple));
        ThemeEffectSettings[] backgroundEffects = profile.Effects
            .Where(effect => effect.IsEnabled && effect.Target == ThemeEffectTarget.Background)
            .ToArray();
        ColorGradient baseGradient = normalizedGradient;

        if (profile.BackgroundKind == ThemeBackgroundKind.Palette && profile.Palette.Count > 0)
        {
            baseGradient = baseGradient with
            {
                Stops = profile.Palette.Select((color, index) => new CoreGradientStop(
                    profile.Palette.Count <= 1 ? 0f : index / (float)(profile.Palette.Count - 1), color)).ToArray()
            };
        }

        cancellationToken.ThrowIfCancellationRequested();

        LinearGradientPaint[] sampledGradientRows =
            RequiresSampledGradient(baseGradient) ? CreateSampledGradientRows(baseGradient, 256, 256, cancellationToken) : [];

        cancellationToken.ThrowIfCancellationRequested();

        return new ProfileState(
            profile,
            normalizedGradient,
            gradientFlow,
            gradientHueCycle,
            gradientPulse,
            gradientRipple,
            backgroundEffects,
            sampledGradientRows);
    }

    /// <summary>
    /// Atomically publishes a fully prepared render state.
    /// </summary>
    internal void SetPreparedProfile(ProfileState state)
    {
        currentState = state;
        profile = state.Profile;
        normalizedGradient = state.NormalizedGradient;
        gradientFlow = state.GradientFlow;
        gradientHueCycle = state.GradientHueCycle;
        gradientPulse = state.GradientPulse;
        gradientRipple = state.GradientRipple;
        backgroundEffects = state.BackgroundEffects;
        sampledGradientRows = state.SampledGradientRows;
        animatedGradientRows = [];
    }

    /// <summary>
    /// Gets or sets audio spectrum samples used by audio-reactive theme effects.
    /// </summary>
    public float[]? Spectrum { get; set; }

    /// <summary>
    /// Advances time-dependent theme effect animation state.
    /// </summary>
    public void Advance(float seconds) => elapsed += Math.Clamp(seconds, 0f, 0.1f);

    /// <summary>
    /// Renders the enabled theme effects into the supplied rectangle.
    /// </summary>
    public void Draw(ICanvas canvas, RectF rect)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;

        DrawBase(canvas, rect);

        foreach (ThemeEffectSettings effect in backgroundEffects) DrawEffect(canvas, rect, effect);
    }

    private void DrawBase(ICanvas canvas, RectF rect)
    {
        if (Profile.BackgroundKind == ThemeBackgroundKind.Solid)
        {
            canvas.FillColor = ToColor(Profile.BaseColor);
            canvas.FillRectangle(rect);

            return;
        }
        if (Profile.BackgroundKind == ThemeBackgroundKind.Audio)
        {
            canvas.FillColor = Color.FromArgb("#090E1B");
            canvas.FillRectangle(rect);

            return;
        }
        if (Profile.BackgroundKind is not (ThemeBackgroundKind.Gradient or ThemeBackgroundKind.Palette)) return;

        ColorGradient gradient = normalizedGradient;
        ThemeEffectSettings? flow = gradientFlow;
        ThemeEffectSettings? hueCycle = gradientHueCycle;
        ThemeEffectSettings? pulse = gradientPulse;
        ThemeEffectSettings? ripple = gradientRipple;

        if (RequiresSampledGradient(gradient))
        {
            LinearGradientPaint[] rows = animatedGradientRows.Length > 0 ? animatedGradientRows : sampledGradientRows;

            DrawSampledGradient(canvas, rect, rows);
            return;
        }

        float hueShift = hueCycle is null ? 0f : (float)(elapsed * 18d * hueCycle.Speed * hueCycle.Intensity % 360d);
        float brightness = pulse is null ? 1f : 1f + 0.12f * pulse.Intensity * MathF.Sin((float)(elapsed * 0.7d * pulse.Speed % Math.Tau));
        float flowPhase = flow is null ? 0f : (float)(elapsed * 0.035d * flow.Speed * flow.Intensity * Math.Tau);
        float flowShift = flow is null ? 0f : (1f - MathF.Cos(flowPhase)) * 0.5f;
        float flowAngle = flow is null ? gradient.AngleDegrees : gradient.AngleDegrees + 18f * MathF.Sin((float)(elapsed * 0.18d * flow.Speed));
        float rippleShift = ripple is null ? 0f : 0.02f * ripple.Speed * ripple.Intensity * MathF.Sin((float)(elapsed * 0.9d));

        IReadOnlyList<CoreGradientStop> sourceStops = Profile.BackgroundKind == ThemeBackgroundKind.Palette
            ? Profile.Palette.Select((color, index) => new CoreGradientStop(
                Profile.Palette.Count <= 1 ? 0f : index / (float)(Profile.Palette.Count - 1), color)).ToArray()
            : gradient.Stops;
        CoreGradientStop[] frameStops = sourceStops.Select(stop =>
        {
            ColorRgba color = stop.Color;

            if (hueCycle is not null)
            {
                (float Hue, float Saturation, float Value) hsv = color.ToHsv();
                color = ColorRgba.FromHsv(hsv.Hue + hueShift, hsv.Saturation, hsv.Value, color.A);
            }
            if (Math.Abs(brightness - 1f) > 0.0001f)
            {
                color = new ColorRgba(
                    Math.Clamp(color.R * brightness, 0f, 1f),
                    Math.Clamp(color.G * brightness, 0f, 1f),
                    Math.Clamp(color.B * brightness, 0f, 1f), color.A);
            }

            return new CoreGradientStop(stop.Offset, color);
        }).ToArray();

        PaintGradientStop[] stops = frameStops.Select(stop => new PaintGradientStop(stop.Offset, ToColor(stop.Color))).ToArray();
        double x = Math.Cos(flowAngle * Math.PI / 180d) * 0.5d + flowShift + rippleShift;
        double y = Math.Sin(flowAngle * Math.PI / 180d) * 0.5d;
        Paint paint = new LinearGradientPaint(stops, new Point(0.5d - x, 0.5d - y), new Point(0.5d + x, 0.5d + y));

        canvas.SaveState();
        canvas.SetFillPaint(paint, rect);
        canvas.FillRectangle(rect);
        canvas.RestoreState();
    }

    private static LinearGradientPaint[] CreateSampledGradientRows(ColorGradient gradient, int sampleWidth, int sampleHeight, CancellationToken cancellationToken = default)
    {
        LinearGradientPaint[] rows = new LinearGradientPaint[sampleHeight];

        for (int y = 0; y < sampleHeight; y++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            float normalizedY = (y + 0.5f) / sampleHeight;
            PaintGradientStop[] rowStops = new PaintGradientStop[sampleWidth];

            for (int x = 0; x < sampleWidth; x++)
            {
                float normalizedX = (x + 0.5f) / sampleWidth;
                rowStops[x] = new PaintGradientStop(normalizedX, ToColor(gradient.SampleAt(normalizedX, normalizedY)));
            }

            rows[y] = new LinearGradientPaint(rowStops, new Point(0, 0), new Point(1, 0));
        }

        return rows;
    }

    private static void DrawSampledGradient(ICanvas canvas, RectF rect, LinearGradientPaint[] rows)
    {
        if (rows.Length == 0) return;

        float rowHeight = rect.Height / rows.Length;

        for (int y = 0; y < rows.Length; y++)
        {
            RectF row = new(rect.Left, rect.Top + y * rowHeight, rect.Width, rowHeight + 0.5f);

            canvas.SetFillPaint(rows[y], row);
            canvas.FillRectangle(row);
        }
    }

    private ThemeEffectSettings? FindGradientEffect(ThemeEffectKind kind) =>
        Profile.Effects.FirstOrDefault(e => e.IsEnabled && e.Target == ThemeEffectTarget.Gradient && e.Kind == kind);

    private void DrawEffect(ICanvas canvas, RectF rect, ThemeEffectSettings effect)
    {
        int densityScale = backgroundEffects.Length > 2 ? 42 : 60;
        int maximumCount = backgroundEffects.Length > 2 ? 112 : 180;
        int count = Math.Clamp((int)(effect.Density * densityScale), 8, maximumCount);
        float speed = effect.Speed * 22f;
        ColorRgba primaryRgba = effect.Color ?? ColorRgba.FromHex("#B8D7FF");
        ColorRgba secondaryRgba = effect.SecondaryColor ?? ColorRgba.FromHex("#8B5CF6");
        Color primary = ToColor(primaryRgba.WithAlpha(primaryRgba.A * effect.Opacity * effect.Intensity));
        Color secondary = ToColor(secondaryRgba.WithAlpha(secondaryRgba.A * effect.Opacity * effect.Intensity * 0.7f));

        switch (effect.Kind)
        {
            case ThemeEffectKind.Particles:
            case ThemeEffectKind.Dust:
            case ThemeEffectKind.Snow:
            case ThemeEffectKind.Fireflies:
            case ThemeEffectKind.Bokeh:
                DrawParticles(canvas, rect, effect, count, speed, primary, secondary);
                break;
            case ThemeEffectKind.Stars:
                DrawStars(canvas, rect, effect, count, primary, secondary);
                break;
            case ThemeEffectKind.Rain:
                DrawRain(canvas, rect, effect, primary);
                break;
            case ThemeEffectKind.Scanlines:
                canvas.StrokeColor = primary;
                canvas.StrokeSize = MathF.Max(0.5f, effect.Scale);
                float spacing = MathF.Max(2f, 5f * effect.Scale / effect.Density);
                float offset = (float)(elapsed * effect.Speed * 8d % spacing);

                for (float y = rect.Top - spacing + offset; y < rect.Bottom + spacing; y += spacing)
                {
                    canvas.DrawLine(rect.Left, y, rect.Right, y);
                }
                break;
            case ThemeEffectKind.NeonGrid:
                DrawGrid(canvas, rect, effect, primary);
                break;
            case ThemeEffectKind.MatrixRain:
                DrawMatrix(canvas, rect, effect, primary);
                break;
            case ThemeEffectKind.Aurora:
                DrawAurora(canvas, rect, effect, primary, secondary);
                break;
            case ThemeEffectKind.WaveLines:
                DrawWaves(canvas, rect, effect, primary, secondary);
                break;
            case ThemeEffectKind.LightRays:
                DrawRays(canvas, rect, effect, primary);
                break;
            case ThemeEffectKind.OrbitRings:
                DrawOrbits(canvas, rect, effect, primary, secondary);
                break;
            case ThemeEffectKind.SoftGlow:
                DrawGlow(canvas, rect, effect, primary, secondary);
                break;
            case ThemeEffectKind.Noise:
                DrawNoise(canvas, rect, effect, count * 3, primary);
                break;
            case ThemeEffectKind.Vignette:
                DrawVignette(canvas, rect, effect);
                break;
            case ThemeEffectKind.BackgroundBlur:
                // The image layer is blurred once by ThemeImageProcessor, below this composited effect layer.
                break;
            case ThemeEffectKind.Highlights:
                DrawHighlights(canvas, rect, effect, primary, secondary);
                break;
            case ThemeEffectKind.LightFlares:
                DrawLightFlares(canvas, rect, effect, primary, secondary);
                break;
        }
    }

    private void DrawParticles(
        ICanvas canvas, 
        RectF rect, 
        ThemeEffectSettings effect, 
        int count,
        float speed, 
        Color primary, 
        Color secondary)
    {
        float driftPhase = (float)(elapsed * 0.25d % Math.Tau);

        for (int i = 0; i < count; i++)
        {
            float seedX = ((i * 0.6180339f + effect.Seed * 0.071f) % 1f) * rect.Width;
            float seedY = ((i * 0.7548776f + effect.Seed * 0.037f) % 1f) * rect.Height;
            float direction = effect.Kind == ThemeEffectKind.Snow ? 0.35f : 1f;
            float x = Wrap(seedX + MathF.Sin(driftPhase + i) * 9f * effect.Scale, rect.Width);
            float y = Wrap(seedY + (float)elapsed * speed * direction * (0.25f + (i % 7) * 0.12f), rect.Height);
            float radius = effect.Scale * (0.8f + (i % 5) * 0.38f);
            float alpha = effect.Opacity * effect.Intensity;

            Color particleColor = (i % 3 == 0 ? secondary : primary).WithAlpha(alpha);

            if (effect.Kind is ThemeEffectKind.Bokeh or ThemeEffectKind.Fireflies)
            {
                float outerRadius = radius * (effect.Kind == ThemeEffectKind.Bokeh ? 4f : 2f) + effect.BlurRadius;

                FillSoftWrappedCircle(canvas, rect, x, y, outerRadius, particleColor, effect.Softness, effect.BlurRadius);

                canvas.FillColor = particleColor;

                FillWrappedCircle(canvas, rect, x, y, radius);
            }
            else
            {
                canvas.FillColor = particleColor;

                FillWrappedCircle(canvas, rect, x, y, radius);
            }
        }
    }

    private void DrawRain(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color color)
    {
        int dropCount = Math.Clamp((int)MathF.Round(110f * effect.Density), 30, 440);

        canvas.SaveState();

        canvas.StrokeLineCap = LineCap.Round;

        for (int i = 0; i < dropCount; i++)
        {
            uint seed = Hash((uint)(i * 104729 + effect.Seed * 7919));
            float depth = ((seed >> 8) & 0xFFFF) / 65535f;
            float startX = (seed & 0xFFFF) / 65535f * rect.Width;
            float startY = ((seed >> 16) & 0xFFFF) / 65535f * rect.Height;
            float length = effect.Scale * (7f + depth * 25f);
            float velocity = 55f + depth * 155f;
            float fall = (float)(elapsed * effect.Speed * velocity);
            float x = Wrap(startX - fall * (0.025f + depth * 0.045f), rect.Width);
            float y = Wrap(startY + fall, rect.Height);
            float slant = length * (0.08f + depth * 0.16f);
            float alpha = color.Alpha * (0.2f + depth * 0.68f);
            float stroke = Math.Clamp(effect.Scale * (0.45f + depth * 0.7f), 0.55f, 3.2f);

            canvas.StrokeColor = color.WithAlpha(alpha);
            canvas.StrokeSize = stroke;

            DrawWrappedLine(canvas, rect, x, y, x - slant, y + length);

            if (depth > 0.78f)
            {
                canvas.FillColor = color.WithAlpha(alpha * 0.72f);

                FillWrappedCircle(canvas, rect, x, y, MathF.Max(0.6f, stroke * 0.42f));
            }
        }

        canvas.RestoreState();
    }

    private void DrawStars(ICanvas canvas, RectF rect, ThemeEffectSettings effect, int count, Color primary, Color secondary)
    {
        float twinklePhase = (float)(elapsed * Math.Max(0.05f, effect.Speed) * 1.3d % Math.Tau);
        float driftPhase = (float)(elapsed * 0.08d % Math.Tau);
        int points = Math.Clamp(effect.StarPoints, 3, 16);
        float innerRatio = Math.Clamp(effect.StarInnerRadius, 0.15f, 0.85f);

        for (int i = 0; i < count; i++)
        {
            float seedX = ((i * 0.6180339f + effect.Seed * 0.071f) % 1f) * rect.Width;
            float seedY = ((i * 0.7548776f + effect.Seed * 0.037f) % 1f) * rect.Height;
            float x = Wrap(seedX + MathF.Sin(driftPhase + i * 0.7f) * 3f * effect.Scale, rect.Width);
            float y = Wrap(seedY + MathF.Cos(driftPhase * 0.7f + i) * 2f * effect.Scale, rect.Height);
            float twinkle = 0.38f + 0.62f * (0.5f + 0.5f * MathF.Sin(twinklePhase + i * 1.71f));
            float radius = effect.Scale * (1.8f + (i % 5) * 0.72f);
            Color sourceColor = i % 4 == 0 ? secondary : primary;
            Color starColor = sourceColor.WithAlpha(Math.Clamp(sourceColor.Alpha * twinkle, 0f, 1f));

            PathF star = new();

            for (int vertex = 0; vertex < points * 2; vertex++)
            {
                float angle = -MathF.PI / 2f + vertex * MathF.PI / points;
                float vertexRadius = vertex % 2 == 0 ? radius : radius * innerRatio;
                float px = rect.Left + x + MathF.Cos(angle) * vertexRadius;
                float py = rect.Top + y + MathF.Sin(angle) * vertexRadius;

                if (vertex == 0) star.MoveTo(px, py);
                else star.LineTo(px, py);
            }

            star.Close();

            canvas.FillColor = starColor;

            canvas.FillPath(star);
        }
    }

    private static void DrawWrappedLine(ICanvas canvas, RectF rect, float x1, float y1, float x2, float y2)
    {
        float minX = MathF.Min(x1, x2);
        float maxX = MathF.Max(x1, x2);
        float minY = MathF.Min(y1, y2);
        float maxY = MathF.Max(y1, y2);

        for (int wrapX = -1; wrapX <= 1; wrapX++)
        {
            for (int wrapY = -1; wrapY <= 1; wrapY++)
            {
                float offsetX = wrapX * rect.Width;
                float offsetY = wrapY * rect.Height;

                if (maxX + offsetX < 0 || minX + offsetX > rect.Width ||
                    maxY + offsetY < 0 || minY + offsetY > rect.Height) continue;

                canvas.DrawLine(
                    rect.Left + x1 + offsetX, rect.Top + y1 + offsetY,
                    rect.Left + x2 + offsetX, rect.Top + y2 + offsetY);
            }
        }
    }

    private static void FillWrappedCircle(ICanvas canvas, RectF rect, float x, float y, float radius)
    {
        canvas.FillCircle(rect.Left + x, rect.Top + y, radius);

        bool left = x < radius;
        bool right = x + radius > rect.Width;
        bool top = y < radius;
        bool bottom = y + radius > rect.Height;

        if (left) canvas.FillCircle(rect.Left + x + rect.Width, rect.Top + y, radius);
        if (right) canvas.FillCircle(rect.Left + x - rect.Width, rect.Top + y, radius);
        if (top) canvas.FillCircle(rect.Left + x, rect.Top + y + rect.Height, radius);
        if (bottom) canvas.FillCircle(rect.Left + x, rect.Top + y - rect.Height, radius);
        if (left && top) canvas.FillCircle(rect.Left + x + rect.Width, rect.Top + y + rect.Height, radius);
        if (left && bottom) canvas.FillCircle(rect.Left + x + rect.Width, rect.Top + y - rect.Height, radius);
        if (right && top) canvas.FillCircle(rect.Left + x - rect.Width, rect.Top + y + rect.Height, radius);
        if (right && bottom) canvas.FillCircle(rect.Left + x - rect.Width, rect.Top + y - rect.Height, radius);
    }

    private static void FillSoftWrappedCircle(
        ICanvas canvas, RectF rect, float x, float y, float radius, Color color, float softness, float blurRadius)
    {
        int passes = Math.Clamp((int)MathF.Ceiling(softness * 5f), 1, 5);

        for (int pass = passes; pass >= 1; pass--)
        {
            float amount = pass / (float)(passes + 1);
            canvas.FillColor = color.WithAlpha(color.Alpha * (1f - amount) * 0.22f);

            FillWrappedCircle(canvas, rect, x, y, radius + blurRadius * amount + radius * softness * amount * 0.55f);
        }
    }

    private void DrawGrid(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color color)
    {
        float step = Math.Clamp(42f / (effect.Scale * effect.Density), 14f, 96f);
        float offset = (float)(elapsed * effect.Speed * 9d % step);
        canvas.StrokeColor = color;
        canvas.StrokeSize = MathF.Max(0.5f, effect.Scale);

        for (float x = rect.Left - step + offset; x < rect.Right + step; x += step) canvas.DrawLine(x, rect.Top, x, rect.Bottom);
        for (float y = rect.Top - step + offset; y < rect.Bottom + step; y += step) canvas.DrawLine(rect.Left, y, rect.Right, y);
    }

    private void DrawMatrix(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color color)
    {
        int columns = Math.Clamp((int)MathF.Round(24 * effect.Density), 6, 48);
        float spacing = rect.Width / columns;
        float glyphHeight = Math.Clamp(14f * effect.Scale, 8f, 32f);
        float glyphSpacing = Math.Max(16f, glyphHeight * 1.55f);
        float cell = glyphHeight / 7f;

        canvas.SaveState();

        canvas.StrokeLineCap = LineCap.Round;

        for (int column = 0; column < columns; column++)
        {
            uint columnSeed = Hash((uint)(column * 104729 + effect.Seed * 7919));
            float columnX = column * spacing + spacing * 0.5f;
            float x = rect.Left + columnX;
            float speed = 18f + (columnSeed % 1000) / 1000f * 24f;
            float offset = (float)(elapsed * effect.Speed * speed % (rect.Height + glyphSpacing));

            if (effect.MatrixRainGlyphMode == MatrixRainGlyphMode.Digits)
            {
                int visibleGlyphs = Math.Clamp((int)MathF.Ceiling(rect.Height / glyphSpacing) + 1, 2, 40);

                for (int n = 0; n < visibleGlyphs; n++)
                {
                    float y = Wrap(offset - n * glyphSpacing, rect.Height + glyphSpacing) - glyphHeight;
                    float fade = MathF.Max(0.12f, 1f - n * 0.14f);
                    Color glyphColor = color.WithAlpha(color.Alpha * fade);
                    uint glyphSeed = Hash(columnSeed + (uint)(n * 65537));

                    DrawMatrixDigit(canvas, x, y, cell, (int)(glyphSeed % 10), glyphColor);
                }
            }
            else
            {
                float glyphLength = Math.Clamp(8f * effect.Scale, 3f, 48f);
                canvas.StrokeColor = color;
                canvas.StrokeSize = MathF.Max(1f, effect.Scale);

                for (int n = 0; n < 5; n++)
                {
                    float y = Wrap(offset - n * glyphSpacing, rect.Height);

                    DrawWrappedLine(canvas, rect, columnX, y, columnX, y + glyphLength);
                }
            }
        }

        canvas.RestoreState();
    }

    private static void DrawMatrixDigit(
        ICanvas canvas,
        float centerX,
        float top,
        float cell,
        int digit,
        Color color)
    {
        string[] rows = MatrixDigitPatterns[Math.Clamp(digit, 0, 9)];
        float pixel = cell * 0.82f;
        float glyphWidth = cell * 5f;
        float left = centerX - glyphWidth / 2f;

        canvas.FillColor = color;

        for (int row = 0; row < rows.Length; row++)
        {
            for (int column = 0; column < rows[row].Length; column++)
            {
                if (rows[row][column] != '1') continue;

                canvas.FillRectangle(left + column * cell, top + row * cell, pixel, pixel);
            }
        }
    }

    private void DrawAurora(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color primary, Color secondary)
    {
        int curtains = Math.Clamp((int)MathF.Round(3f + effect.Density * 1.35f), 3, 10);
        float phase = (float)(elapsed * effect.Speed * 0.13d);
        float minimum = Math.Min(rect.Width, rect.Height);
        float ribbonWidth = Math.Clamp(minimum * (0.025f + effect.Scale * 0.009f), 5f, minimum * 0.13f);
        float sway = rect.Width * (0.018f + effect.Softness * 0.055f);

        canvas.SaveState();

        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;

        for (int curtain = 0; curtain < curtains; curtain++)
        {
            float position = (curtain + 0.5f) / curtains;
            float baseX = rect.Left + rect.Width * (0.08f + position * 0.84f);
            float localSway = sway * (0.72f + (curtain % 3) * 0.18f);
            PathF path = new();

            for (int step = 0; step <= 42; step++)
            {
                float t = step / 42f;
                float y = rect.Top + rect.Height * (t * 1.12f - 0.06f);
                float x = baseX +
                    MathF.Sin(t * 3.2f + phase + curtain * 1.27f) * localSway +
                    MathF.Sin(t * 8.4f - phase * 0.62f + curtain * 0.73f) * localSway * 0.28f;

                if (step == 0) path.MoveTo(x, y);
                else path.LineTo(x, y);
            }

            Color tint = curtain % 3 == 1 ? secondary : primary;
            float blur = effect.BlurRadius + effect.Softness * ribbonWidth * 0.45f;

            for (int layer = 3; layer >= 1; layer--)
            {
                float layerAlpha = tint.Alpha * (0.055f + effect.Softness * 0.025f) * (4 - layer);
                canvas.StrokeColor = tint.WithAlpha(layerAlpha);
                canvas.StrokeSize = ribbonWidth + blur * layer * 0.82f;

                canvas.DrawPath(path);
            }

            canvas.StrokeColor = tint.WithAlpha(tint.Alpha * 0.52f);
            canvas.StrokeSize = MathF.Max(0.8f, ribbonWidth * 0.12f);

            canvas.DrawPath(path);
        }

        canvas.RestoreState();
    }

    private void DrawWaves(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color primary, Color secondary)
    {
        int lines = Math.Clamp((int)MathF.Round(4 * effect.Density), 2, 14);
        float phase = (float)(elapsed * effect.Speed * 0.45d % Math.Tau);

        for (int line = 0; line < lines; line++)
        {
            canvas.StrokeColor = (line % 2 == 0 ? primary : secondary).WithAlpha(effect.Opacity * effect.Intensity * 0.72f);
            canvas.StrokeSize = MathF.Max(0.7f, effect.Scale);
            PointF previous = default;

            for (int step = 0; step <= 36; step++)
            {
                float x = rect.Left + rect.Width * step / 36f;
                float linePhase = phase + line * 1.4f;
                float xPhase = step / 36f * MathF.Tau;
                float amplitude = Math.Clamp(effect.Intensity, 0f, 2f);
                float y = rect.Top + rect.Height * (0.26f + line * 0.09f) +
                    MathF.Sin(xPhase + linePhase) * rect.Height * 0.045f * amplitude +
                    MathF.Sin(xPhase * 2f - linePhase * 0.7f) * rect.Height * 0.025f * amplitude;
                PointF current = new(x, y);

                if (step > 0) canvas.DrawLine(previous, current);

                previous = current;
            }
        }
    }

    private void DrawRays(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color color)
    {
        float phase = (float)(elapsed * effect.Speed * 0.24d % Math.Tau);
        int rays = Math.Clamp((int)MathF.Round(7 * effect.Density), 2, 18);
        float rayWidth = Math.Clamp(rect.Width * 0.16f * effect.Scale, rect.Width * 0.025f, rect.Width * 0.42f);

        for (int i = 0; i < rays; i++)
        {
            float x = rect.Left + rect.Width * (i / (float)(rays - 1));
            canvas.FillColor = color.WithAlpha(effect.Opacity * effect.Intensity * 0.09f);
            PathF path = new();

            path.MoveTo(x, rect.Top);
            path.LineTo(x + 25 * MathF.Sin(phase + i) * effect.Scale, rect.Top);
            path.LineTo(x + rayWidth, rect.Bottom);
            path.LineTo(x - rayWidth * 0.5f, rect.Bottom);
            path.Close();
            canvas.FillPath(path);
        }
    }

    private void DrawOrbits(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color primary, Color secondary)
    {
        float radius = Math.Min(rect.Width, rect.Height) * 0.17f *
            Math.Clamp(effect.Scale, 0.25f, 2.5f) * (0.75f + effect.Intensity * 0.25f);
        float rotation = (float)(elapsed * effect.Speed * 0.6d % Math.Tau);
        PointF center = new(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);
        int orbitCount = Math.Clamp((int)MathF.Round(3 * effect.Density), 1, 6);

        for (int i = 0; i < orbitCount; i++)
        {
            canvas.StrokeColor = i % 2 == 0 ? primary : secondary;
            canvas.StrokeSize = MathF.Max(0.7f, effect.Scale);

            canvas.DrawEllipse(
                center.X - radius * (1 + i * 0.32f), center.Y - radius * (0.55f + i * 0.12f),
                radius * 2 * (1 + i * 0.32f), 
                radius * (1.1f + i * 0.24f));

            float angle = rotation + i * 2.1f;
            canvas.FillColor = primary;

            canvas.FillCircle(
                center.X + MathF.Cos(angle) * radius * (1 + i * 0.25f),
                center.Y + MathF.Sin(angle) * radius * 0.55f, 
                3.5f * effect.Scale);
        }
    }

    private void DrawGlow(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color primary, Color secondary)
    {
        float pulsePhase = (float)(elapsed * effect.Speed * 0.22d % Math.Tau);
        float pulse = 0.94f + 0.06f * MathF.Sin(pulsePhase);
        int layers = Math.Clamp((int)MathF.Round(6 * effect.Density), 2, 12);
        float minimum = Math.Min(rect.Width, rect.Height);

        for (int i = layers; i >= 1; i--)
        {
            float layer = i / (float)layers;
            float radius = minimum * (0.11f + (1f - layer) * 0.17f) * effect.Scale;
            float alpha = primary.Alpha * (0.46f + (1f - layer) * 0.24f) * pulse;
            Color glowColor = primary.WithAlpha(alpha);

            FillSoftWrappedCircle(
                canvas,
                rect,
                rect.Width / 2,
                rect.Height / 2,
                radius,
                glowColor,
                Math.Max(0.45f, effect.Softness),
                effect.BlurRadius);
        }
    }

    private void DrawNoise(ICanvas canvas, RectF rect, ThemeEffectSettings effect, int count, Color color)
    {
        int width = Math.Max(1, (int)rect.Width);
        int height = Math.Max(1, (int)rect.Height);
        int samples = Math.Clamp((int)(width * (long)height * 0.01f * effect.Density), 260, 2200);
        uint frame = (uint)Math.Max(0d, Math.Floor(elapsed * effect.Speed * 14d));

        for (int i = 0; i < samples; i++)
        {
            uint value = Hash((uint)(i * 65537 + effect.Seed * 7919) ^ (frame * 2654435761u));
            float x = value % (uint)width;
            float y = (value >> 12) % (uint)height;
            float variation = ((value >> 22) & 0x3FF) / 1023f;
            float alpha = color.Alpha * (0.2f + variation * 0.72f);
            bool darkGrain = (value & 3) == 0;
            float size = ((value & 15) == 0 ? 1.65f : (value & 3) == 1 ? 1.05f : 0.7f) * Math.Clamp(effect.Scale, 0.35f, 3f);

            canvas.FillColor = darkGrain ? Colors.Black.WithAlpha(alpha * 0.72f) : color.WithAlpha(alpha);

            FillWrappedRectangle(canvas, rect, x, y, size, size);
        }
    }

    private static void FillWrappedRectangle(ICanvas canvas, RectF rect, float x, float y, float width, float height)
    {
        canvas.FillRectangle(rect.Left + x, rect.Top + y, width, height);

        if (x + width > rect.Width) canvas.FillRectangle(rect.Left + x - rect.Width, rect.Top + y, width, height);
        if (y + height > rect.Height) canvas.FillRectangle(rect.Left + x, rect.Top + y - rect.Height, width, height);
        if (x + width > rect.Width && y + height > rect.Height) canvas.FillRectangle(rect.Left + x - rect.Width, rect.Top + y - rect.Height, width, height);
    }

    private static void FillTaperedHighlight(
        ICanvas canvas,
        RectF rect,
        float centerX,
        float centerY,
        float length,
        float thickness,
        float angle,
        Color color)
    {
        const int segments = 28;
        float cos = MathF.Cos(angle);
        float sin = MathF.Sin(angle);
        PathF shape = new();

        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float along = (t - 0.5f) * length;
            float envelope = MathF.Pow(MathF.Sin(t * MathF.PI), 0.72f);
            float across = thickness * 0.5f * envelope;
            float x = centerX + cos * along - sin * across;
            float y = centerY + sin * along + cos * across;

            if (i == 0) shape.MoveTo(rect.Left + x, rect.Top + y);
            else shape.LineTo(rect.Left + x, rect.Top + y);
        }

        for (int i = segments; i >= 0; i--)
        {
            float t = i / (float)segments;
            float along = (t - 0.5f) * length;
            float envelope = MathF.Pow(MathF.Sin(t * MathF.PI), 0.72f);
            float across = -thickness * 0.5f * envelope;
            float x = centerX + cos * along - sin * across;
            float y = centerY + sin * along + cos * across;

            shape.LineTo(rect.Left + x, rect.Top + y);
        }

        shape.Close();

        canvas.FillColor = color;

        canvas.FillPath(shape);
    }

    private static float SmoothStep(float edge0, float edge1, float value)
    {
        float t = Math.Clamp((value - edge0) / (edge1 - edge0), 0f, 1f);

        return t * t * (3f - 2f * t);
    }

    private void DrawHighlights(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color primary, Color secondary)
    {
        int count = Math.Clamp((int)MathF.Round(2f + effect.Density * 2.2f), 3, 10);
        float minimum = Math.Min(rect.Width, rect.Height);
        float motionSpeed = Math.Clamp(0.2f + effect.Speed * 0.24f, 0.2f, 1.8f);
        float baseRadius = Math.Min(
            Math.Max(5f, minimum * (0.014f + effect.Scale * 0.008f)),
            Math.Max(2f, minimum * 0.075f));
        float softness = Math.Clamp(effect.Softness, 0f, 1f);
        float blur = Math.Clamp(effect.BlurRadius, 0f, 24f);
        const float tau = MathF.PI * 2f;

        for (int i = 0; i < count; i++)
        {
            uint seed = Hash((uint)(i * 104729 + effect.Seed * 7919));
            float randomX = (seed & 0xFFFF) / 65535f;
            float randomY = ((seed >> 8) & 0xFFFF) / 65535f;
            float randomSize = ((seed >> 20) & 0xFF) / 255f;
            float phaseX = randomX * tau;
            float phaseY = randomY * tau;
            float time = (float)elapsed * motionSpeed;
            float anchorX = rect.Left + rect.Width * (0.13f + randomX * 0.74f);
            float anchorY = rect.Top + rect.Height * (0.13f + randomY * 0.74f);
            float x = anchorX
                + MathF.Sin(time * (0.39f + randomSize * 0.19f) + phaseX) * rect.Width * (0.045f + randomSize * 0.045f)
                + MathF.Sin(time * (0.21f + randomY * 0.12f) + phaseY * 1.37f) * rect.Width * 0.025f;
            float y = anchorY
                + MathF.Cos(time * (0.31f + randomY * 0.17f) + phaseY) * rect.Height * (0.055f + randomSize * 0.055f)
                + MathF.Sin(time * (0.67f + randomX * 0.18f) + phaseX * 0.73f) * rect.Height * 0.025f;
            float sizeFactor = 0.72f + randomSize * 0.68f;
            float shapePhase = time * (0.78f + randomSize * 0.42f) + phaseY;
            float breathe = 0.82f + 0.18f * (0.5f + 0.5f * MathF.Sin(shapePhase));
            float aspect = 0.88f + 0.25f * MathF.Sin(shapePhase * 0.71f + phaseX);
            float radiusX = baseRadius * sizeFactor * breathe * (1.05f + softness * 0.25f) * aspect;
            float radiusY = baseRadius * sizeFactor * breathe * (0.5f + 0.16f * MathF.Sin(shapePhase * 0.93f + phaseY * 0.6f));
            float rotation = 0.52f * MathF.Sin(time * 0.36f + phaseX) + 0.2f * MathF.Sin(time * 0.79f + phaseY);
            float shimmer = 0.68f
                + 0.21f * MathF.Sin(time * (1.05f + randomX * 0.65f) + phaseX)
                + 0.11f * MathF.Sin(time * (2.35f + randomY * 0.9f) + phaseY * 1.4f);
            float strength = Math.Clamp((i % 3 == 0 ? secondary.Alpha : primary.Alpha) * 2.1f * shimmer, 0f, 0.9f);

            if (strength <= 0.003f) continue;

            Color tint = i % 3 == 0 ? secondary : primary;
            float outer = 1f + softness * 0.65f + blur * 0.045f;
            canvas.FillColor = tint.WithAlpha(strength * 0.045f);

            canvas.FillEllipse(
                x - radiusX * (3.5f + outer),
                y - radiusY * (3.5f + outer),
                radiusX * (7f + outer * 2f),
                radiusY * (7f + outer * 2f));
            FillOrganicGlint(
                canvas, x, y, radiusX * 2.55f, radiusY * 2.55f,
                rotation, shapePhase, 0.075f + softness * 0.055f,
                tint.WithAlpha(strength * 0.085f));
            FillOrganicGlint(
                canvas, x, y, radiusX * 1.42f, radiusY * 1.42f,
                rotation * 1.18f, shapePhase * 1.13f, 0.11f + softness * 0.07f,
                tint.WithAlpha(strength * 0.22f));
            FillOrganicGlint(
                canvas, x, y, radiusX * (0.47f + 0.07f * MathF.Sin(shapePhase)),
                radiusY * (0.48f + 0.06f * MathF.Cos(shapePhase * 0.83f)),
                rotation * 1.35f, shapePhase * 1.7f, 0.14f,
                Colors.White.WithAlpha(strength * 0.72f));

            float catchAngle = rotation + shapePhase * 0.34f;
            float catchDistance = radiusX * (0.65f + 0.12f * MathF.Sin(shapePhase * 1.3f));
            float catchX = x + MathF.Cos(catchAngle) * catchDistance;
            float catchY = y + MathF.Sin(catchAngle) * catchDistance * 0.72f;
            float catchSize = 0.19f + 0.05f * (0.5f + 0.5f * MathF.Sin(shapePhase * 1.6f));
            canvas.FillColor = Colors.White.WithAlpha(strength * 0.38f);

            canvas.FillEllipse(
                catchX - radiusX * catchSize,
                catchY - radiusY * catchSize * 0.72f,
                radiusX * catchSize * 2f,
                radiusY * catchSize * 1.44f);
        }
    }

    private static void FillOrganicGlint(
        ICanvas canvas,
        float centerX,
        float centerY,
        float radiusX,
        float radiusY,
        float rotation,
        float phase,
        float irregularity,
        Color color)
    {
        const int segments = 28;
        float cosRotation = MathF.Cos(rotation);
        float sinRotation = MathF.Sin(rotation);
        PathF shape = new();

        for (int step = 0; step <= segments; step++)
        {
            float angle = step * (MathF.Tau / segments);
            float contour = 1f + irregularity * (
                0.55f * MathF.Sin(angle * 3f + phase)
                + 0.3f * MathF.Sin(angle * 5f - phase * 0.73f)
                + 0.15f * MathF.Sin(angle * 2f + phase * 1.31f));
            float localX = MathF.Cos(angle) * radiusX * contour;
            float localY = MathF.Sin(angle) * radiusY * contour;
            float x = centerX + localX * cosRotation - localY * sinRotation;
            float y = centerY + localX * sinRotation + localY * cosRotation;

            if (step == 0) shape.MoveTo(x, y);
            else shape.LineTo(x, y);
        }

        shape.Close();

        canvas.FillColor = color;

        canvas.FillPath(shape);
    }

    private void DrawLightFlares(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color primary, Color secondary)
    {
        int count = Math.Clamp((int)MathF.Round(2.2f + effect.Density * 1.7f), 2, 9);
        float minimum = Math.Min(rect.Width, rect.Height);
        float speedFactor = 0.82f + effect.Speed * 0.17f;

        canvas.SaveState();

        for (int i = 0; i < count; i++)
        {
            uint seed = Hash((uint)(i * 104729 + effect.Seed * 7919));
            float random = (seed & 0xFFFF) / 65535f;
            float cycle = (3.0f + random * 0.6f) / speedFactor;
            float duration = 0.82f + ((seed >> 16) & 0xFF) / 255f * 0.26f;
            float phaseOffset = i / (float)count * cycle;
            float age = Wrap((float)elapsed + phaseOffset, cycle);

            if (age >= duration) continue;

            float progress = age / duration;
            float ignition = SmoothStep(0f, 0.075f, progress);
            float decay = 1f - SmoothStep(0.3f, 1f, progress);
            float flash = ignition * decay;

            if (flash < 0.008f) continue;

            Color tint = (i % 3 == 0) ? secondary : primary;
            float sourceAlpha = Math.Clamp(tint.Alpha * flash, 0f, 1f);
            float whiteAlpha = Math.Clamp(sourceAlpha * 3.2f, 0f, 0.96f);

            float x = rect.Left + rect.Width * (0.12f + ((seed >> 3) & 0xFFFF) / 65535f * 0.76f);
            float y = rect.Top + rect.Height * (0.12f + ((seed >> 19) & 0x1FFF) / 8191f * 0.76f);
            float grow = SmoothStep(0f, 0.24f, progress);
            float contract = 1f - SmoothStep(0.25f, 1f, progress) * 0.42f;
            float baseRadius = Math.Min(Math.Max(4f, minimum * (0.012f + effect.Scale * 0.006f)), minimum * 0.075f);
            float radius = baseRadius * (0.42f + grow * 1.18f) * contract;
            float haloRadius = radius * (2.1f + effect.Softness * 1.6f + effect.BlurRadius * 0.045f);
            canvas.FillColor = tint.WithAlpha(sourceAlpha * 0.065f);

            canvas.FillEllipse(
                x - haloRadius * 2f,
                y - haloRadius * 1.35f,
                haloRadius * 4f,
                haloRadius * 2.7f);

            canvas.FillColor = tint.WithAlpha(sourceAlpha * 0.11f);

            canvas.FillEllipse(
                x - haloRadius * 1.08f,
                y - haloRadius * 0.96f,
                haloRadius * 2.16f,
                haloRadius * 1.92f);

            canvas.FillColor = Colors.White.WithAlpha(whiteAlpha * 0.2f);

            canvas.FillCircle(x, y, radius * 1.18f);

            float streakLength = radius * (7.5f + effect.BlurRadius * 0.12f);
            float streakThickness = Math.Max(0.65f, radius * (0.11f + effect.Softness * 0.07f));

            FillTaperedHighlight(
                canvas, rect, x - rect.Left, y - rect.Top,
                streakLength * 1.25f, streakThickness * 2.6f,
                0f, tint.WithAlpha(sourceAlpha * 0.24f));
            FillTaperedHighlight(
                canvas, rect, x - rect.Left, y - rect.Top,
                streakLength * 0.72f, Math.Max(0.55f, streakThickness * 0.42f),
                0f, Colors.White.WithAlpha(whiteAlpha * 0.62f));

            float ringRadius = radius * (1.1f + progress * 1.55f);
            canvas.StrokeColor = tint.WithAlpha(sourceAlpha * 0.46f);
            canvas.StrokeSize = Math.Max(0.7f, effect.Scale * 0.24f);

            canvas.DrawEllipse(
                x - ringRadius,
                y - ringRadius * 0.72f,
                ringRadius * 2f,
                ringRadius * 1.44f);

            float centerX = rect.Left + rect.Width * 0.5f;
            float centerY = rect.Top + rect.Height * 0.5f;

            for (int ghost = 0; ghost < 2; ghost++)
            {
                float along = ghost == 0 ? 0.46f : 0.78f;
                float ghostX = x + (centerX - x) * along;
                float ghostY = y + (centerY - y) * along;
                float ghostRadius = radius * (ghost == 0 ? 0.48f : 0.26f);

                canvas.FillColor = tint.WithAlpha(sourceAlpha * (ghost == 0 ? 0.09f : 0.055f));

                canvas.FillEllipse(
                    ghostX - ghostRadius * 1.6f,
                    ghostY - ghostRadius,
                    ghostRadius * 3.2f,
                    ghostRadius * 2f);
            }

            canvas.FillColor = Colors.White.WithAlpha(whiteAlpha);

            canvas.FillCircle(x, y, Math.Max(1.6f, radius * 0.26f));

            canvas.FillColor = tint.WithAlpha(sourceAlpha * 0.82f);

            canvas.FillCircle(x, y, Math.Max(1.8f, radius * 0.16f));
        }

        canvas.RestoreState();
    }

    private void DrawVignette(ICanvas canvas, RectF rect, ThemeEffectSettings effect)
    {
        canvas.FillColor = Colors.Black.WithAlpha(effect.Opacity * effect.Intensity * 0.18f);
        float width = rect.Width * 0.08f * effect.Scale;

        canvas.FillRectangle(rect.Left, rect.Top, width, rect.Height);
        canvas.FillRectangle(rect.Right - width, rect.Top, width, rect.Height);
        canvas.FillRectangle(rect.Left, rect.Top, rect.Width, width * 0.55f);
        canvas.FillRectangle(rect.Left, rect.Bottom - width * 0.55f, rect.Width, width * 0.55f);
    }

    private void DrawVisualizer(ICanvas canvas, RectF rect)
    {
        float[] values = Spectrum ?? Array.Empty<float>();
        int count = Math.Min(32, values.Length == 0 ? 32 : values.Length);
        float center = rect.Top + rect.Height / 2;
        Color tint = ToColor(Profile.Effects.FirstOrDefault(e => e.Color is not null)?.Color ?? ColorRgba.FromHex("#67E8F9"));
        canvas.FillColor = tint.WithAlpha(0.55f);

        switch (Profile.Visualizer)
        {
            case ThemeVisualizerKind.Waveform:
                canvas.StrokeColor = tint.WithAlpha(0.72f);
                canvas.StrokeSize = 2f;
                PointF previous = new(rect.Left, center);

                for (int i = 1; i <= count * 2; i++)
                {
                    float value = ValueAt(values, i % Math.Max(1, values.Length));
                    PointF next = new(rect.Left + rect.Width * i / (count * 2f), 
                        center + MathF.Sin(i * 0.6f + (float)elapsed) * value * rect.Height * 0.36f);

                    canvas.DrawLine(previous, next);

                    previous = next;
                }
                break;
            case ThemeVisualizerKind.Radial:
                float radius = Math.Min(rect.Width, rect.Height) * 0.22f;

                for (int i = 0; i < count; i++)
                {
                    float angle = i * MathF.Tau / count;
                    float value = ValueAt(values, i);
                    PointF a = new(rect.Left + rect.Width / 2 + MathF.Cos(angle) * radius, center + MathF.Sin(angle) * radius);
                    PointF b = new(rect.Left + rect.Width / 2 + MathF.Cos(angle) * (radius + value * 85),
                        center + MathF.Sin(angle) * (radius + value * 85));
                    canvas.StrokeColor = tint.WithAlpha(0.35f + value * 0.55f);
                    canvas.StrokeSize = 2f;

                    canvas.DrawLine(a, b);
                }
                break;
            case ThemeVisualizerKind.Dots:
                for (int i = 0; i < count; i++) canvas.FillCircle(rect.Left + rect.Width * (i + 0.5f) / count, center, 2f + 13f * ValueAt(values, i));
                break;
            default:
                float barWidth = rect.Width / count * 0.62f;

                for (int i = 0; i < count; i++)
                {
                    float value = ValueAt(values, i);
                    float height = 6f + value * rect.Height * 0.44f;
                    float x = rect.Left + rect.Width * (i + 0.5f) / count - barWidth / 2;

                    if (Profile.Visualizer == ThemeVisualizerKind.MirrorBars) canvas.FillRectangle(x, center - height, barWidth, height * 2);
                    else
                    {
                        canvas.FillRectangle(x, center - height, barWidth, height);

                        if (Profile.Visualizer == ThemeVisualizerKind.Liquid) canvas.FillCircle(x + barWidth / 2, center - height, barWidth * 0.8f);
                    }
                }
                break;
        }
    }

    private static float Reflect01(float value)
    {
        float reflected = MathF.Abs(value % 2f);

        return reflected > 1f ? 2f - reflected : reflected;
    }

    private static ColorRgba SamplePalette(IReadOnlyList<ColorRgba> palette, float position)
    {
        if (palette.Count == 0) return ColorRgba.Black;
        if (palette.Count == 1) return palette[0];

        float scaled = Math.Clamp(position, 0f, 0.99999f) * (palette.Count - 1);
        int index = (int)scaled;

        return ColorRgba.Lerp(palette[index], palette[Math.Min(index + 1, palette.Count - 1)], scaled - index);
    }

    private float ValueAt(float[] values, int index) =>
        values.Length == 0   ? 0.18f + 0.12f * MathF.Sin(index * 0.4f + (float)elapsed) : Math.Clamp(values[index % values.Length], 0f, 1f);

    private static float Wrap(float value, float size) => size <= 0 ? 0 : (value % size + size) % size;

    private static uint Hash(uint x)
    {
        x ^= x >> 16;
        x *= 0x7feb352d;
        x ^= x >> 15;
        x *= 0x846ca68b;

        return x ^ (x >> 16);
    }

    private static Color ToColor(ColorRgba color) => new(color.R, color.G, color.B, color.A);
}
