using ColorCoreLib.Enums;
using ColorCoreLib.Models;
using CoreGradientStop = ColorCoreLib.Models.GradientStop;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;

namespace ThemeEffects.Maui.Models;

internal sealed class ThemeEffectsDrawable : IDrawable
{
    private double elapsed;

    public ThemeProfile Profile { get; set; } = ThemeProfile.Default;
    public float[]? Spectrum { get; set; }

    public void Advance(float seconds) => elapsed += Math.Clamp(seconds, 0f, 0.1f);

    public void Draw(ICanvas canvas, RectF rect)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;

        DrawBase(canvas, rect);

        foreach (ThemeEffectSettings effect in Profile.Effects)
        {
            if (effect.IsEnabled && effect.Target == ThemeEffectTarget.Background) DrawEffect(canvas, rect, effect);
        }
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

        ColorGradient gradient = Profile.Gradient.Normalize();
        ThemeEffectSettings? flow = FindGradientEffect(ThemeEffectKind.GradientFlow);
        ThemeEffectSettings? hueCycle = FindGradientEffect(ThemeEffectKind.GradientHueCycle);
        ThemeEffectSettings? pulse = FindGradientEffect(ThemeEffectKind.GradientPulse);
        ThemeEffectSettings? ripple = FindGradientEffect(ThemeEffectKind.GradientRipple);

        float hueShift = hueCycle is null ? 0f :
            (float)(elapsed * 18d * hueCycle.Speed * hueCycle.Intensity % 360d);
        float brightness = pulse is null ? 1f : 1f + 0.12f * pulse.Intensity * MathF.Sin((float)(elapsed * 0.7d * pulse.Speed % Math.Tau));
        float flowPhase = flow is null ? 0f : (float)(elapsed * 0.035d * flow.Speed * flow.Intensity * Math.Tau);
        float flowShift = flow is null ? 0f : (1f - MathF.Cos(flowPhase)) * 0.5f;
        float flowAngle = flow is null ? gradient.AngleDegrees : gradient.AngleDegrees + 18f * MathF.Sin((float)(elapsed * 0.18d * flow.Speed));
        float rippleShift = ripple is null ? 0f : 0.02f * ripple.Speed * ripple.Intensity * MathF.Sin((float)(elapsed * 0.9d));

        IReadOnlyList<CoreGradientStop> sourceStops = Profile.BackgroundKind == ThemeBackgroundKind.Palette
            ? Profile.Palette.Select((color, index) => new CoreGradientStop(
                Profile.Palette.Count <= 1 ? 0f : index / (float)(Profile.Palette.Count - 1), color)).ToArray()
            : gradient.Stops;
        PaintGradientStop[] stops = sourceStops.Select(stop =>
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

            return new PaintGradientStop(stop.Offset, ToColor(color));
        }).ToArray();

        Paint paint;

        if (gradient.Type is GradientType.Radial or GradientType.Diamond)
        {
            paint = new RadialGradientPaint(stops, new Point(gradient.CenterX, gradient.CenterY), Math.Max(0.01d, gradient.Radius));
        }
        else
        {
            double x = Math.Cos(flowAngle * Math.PI / 180d) * 0.5d + flowShift + rippleShift;
            double y = Math.Sin(flowAngle * Math.PI / 180d) * 0.5d;

            paint = new LinearGradientPaint(stops, new Point(0.5d - x, 0.5d - y), new Point(0.5d + x, 0.5d + y));
        }

        canvas.SaveState();
        canvas.SetFillPaint(paint, rect);
        canvas.FillRectangle(rect);
        canvas.RestoreState();
    }

    private ThemeEffectSettings? FindGradientEffect(ThemeEffectKind kind) =>
        Profile.Effects.FirstOrDefault(e => e.IsEnabled && e.Target == ThemeEffectTarget.Gradient && e.Kind == kind);

    private void DrawEffect(ICanvas canvas, RectF rect, ThemeEffectSettings effect)
    {
        int count = Math.Clamp((int)(effect.Density * 90), 8, 320);
        float speed = effect.Speed * 22f;
        ColorRgba primaryRgba = effect.Color ?? ColorRgba.FromHex("#B8D7FF");
        ColorRgba secondaryRgba = effect.SecondaryColor ?? ColorRgba.FromHex("#8B5CF6");
        Color primary = ToColor(primaryRgba.WithAlpha(primaryRgba.A * effect.Opacity * effect.Intensity));
        Color secondary = ToColor(secondaryRgba.WithAlpha(secondaryRgba.A * effect.Opacity * effect.Intensity * 0.7f));

        switch (effect.Kind)
        {
            case ThemeEffectKind.Particles:
            case ThemeEffectKind.Dust:
            case ThemeEffectKind.Stars:
            case ThemeEffectKind.Snow:
            case ThemeEffectKind.Fireflies:
            case ThemeEffectKind.Bokeh:
                DrawParticles(canvas, rect, effect, count, speed, primary, secondary);
                break;
            case ThemeEffectKind.Rain:
                for (int i = 0; i < count; i++)
                {
                    float x = Wrap(i * 83.17f + effect.Seed * 11.1f, rect.Width);
                    float y = Wrap(i * 47.31f + (float)elapsed * speed * 2.8f, rect.Height);
                    canvas.StrokeColor = primary;
                    canvas.StrokeSize = MathF.Max(0.7f, effect.Scale);

                    DrawWrappedLine(canvas, rect, x, y, x - 3, y + 13 * effect.Scale);
                }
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
            case ThemeEffectKind.WaveLines:
            case ThemeEffectKind.Aurora:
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
        float twinklePhase = (float)(elapsed * 1.3d % Math.Tau);

        for (int i = 0; i < count; i++)
        {
            float seedX = ((i * 0.6180339f + effect.Seed * 0.071f) % 1f) * rect.Width;
            float seedY = ((i * 0.7548776f + effect.Seed * 0.037f) % 1f) * rect.Height;
            float direction = effect.Kind == ThemeEffectKind.Snow ? 0.35f : effect.Kind == ThemeEffectKind.Stars ? 0f : 1f;
            float x = Wrap(seedX + MathF.Sin(driftPhase + i) * 9f * effect.Scale, rect.Width);
            float y = Wrap(seedY + (float)elapsed * speed * direction * (0.25f + (i % 7) * 0.12f), rect.Height);
            float radius = effect.Scale * (0.8f + (i % 5) * 0.38f);
            float alpha = effect.Kind == ThemeEffectKind.Stars
                ? effect.Opacity * effect.Intensity * (0.35f + 0.65f * (0.5f + 0.5f * MathF.Sin(twinklePhase + i)))
                : effect.Opacity * effect.Intensity;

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
        float spacing = Math.Max(13f, rect.Width / columns);
        canvas.StrokeColor = color;
        canvas.StrokeSize = MathF.Max(1f, effect.Scale);

        for (float x = 0, column = 0; x < rect.Width; x += spacing, column++)
        {
            float offset = (float)(elapsed * effect.Speed * (18 + (int)column % 4 * 13) % rect.Height);

            for (int n = 0; n < 5; n++)
            {
                float y = Wrap(offset - n * 18, rect.Height);

                DrawWrappedLine(canvas, rect, x, y, x, y + 8);
            }
        }
    }

    private void DrawWaves(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color primary, Color secondary)
    {
        int baseLines = effect.Kind == ThemeEffectKind.Aurora ? 7 : 4;
        int lines = Math.Clamp((int)MathF.Round(baseLines * effect.Density), 2, 14);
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

        for (int i = 0; i < rays; i++)
        {
            float x = rect.Left + rect.Width * (i / (float)(rays - 1));
            canvas.FillColor = color.WithAlpha(effect.Opacity * effect.Intensity * 0.09f);
            PathF path = new();

            path.MoveTo(x, rect.Top);
            path.LineTo(x + 25 * MathF.Sin(phase + i), rect.Top);
            path.LineTo(x + rect.Width * 0.16f, rect.Bottom);
            path.LineTo(x - rect.Width * 0.08f, rect.Bottom);
            path.Close();
            canvas.FillPath(path);
        }
    }

    private void DrawOrbits(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color primary, Color secondary)
    {
        float radius = Math.Min(rect.Width, rect.Height) * 0.17f * (0.75f + effect.Intensity * 0.25f);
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
        float pulsePhase = (float)(elapsed * effect.Speed * 0.7d % Math.Tau);
        float pulse = 0.8f + 0.2f * MathF.Sin(pulsePhase);
        int layers = Math.Clamp((int)MathF.Round(5 * effect.Density), 1, 10);

        for (int i = layers; i >= 1; i--)
        {
            float radius = Math.Min(rect.Width, rect.Height) * (0.08f + i * 0.035f) * effect.Scale;
            Color glowColor = (i % 2 == 0 ? primary : secondary).WithAlpha(effect.Opacity * effect.Intensity * 0.07f * pulse);

            FillSoftWrappedCircle(canvas, rect, rect.Width / 2, rect.Height / 2, radius, glowColor, effect.Softness, effect.BlurRadius);
        }
    }

    private void DrawNoise(ICanvas canvas, RectF rect, ThemeEffectSettings effect, int count, Color color)
    {
        canvas.FillColor = color.WithAlpha(effect.Opacity * effect.Intensity * 0.18f);
        int width = Math.Max(1, (int)rect.Width);
        int height = Math.Max(1, (int)rect.Height);

        for (int i = 0; i < count; i++)
        {
            uint value = Hash((uint)(i + effect.Seed * 7919));
            float drift = (float)elapsed * effect.Speed * 18f;
            float x = Wrap(value % (uint)width + drift, width);
            float y = Wrap((value >> 12) % (uint)height + drift * 0.37f, height);
            float size = (value & 7) == 0 ? 1.8f : 0.7f;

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

    private void DrawHighlights(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color primary, Color secondary)
    {
        int count = Math.Clamp((int)MathF.Round(8 * effect.Density), 2, 32);
        float phase = (float)(elapsed * effect.Speed * 0.045d % 1d);

        for (int i = 0; i < count; i++)
        {
            float x = Wrap((i / (float)count + phase) * rect.Width, rect.Width);
            float y = rect.Height * (0.12f + (i * 0.6180339f % 1f) * 0.76f);
            float radius = MathF.Max(1f, effect.Scale * (1.2f + i % 4));
            Color tint = (i % 2 == 0 ? primary : secondary).WithAlpha(effect.Opacity * effect.Intensity * 0.35f);
            canvas.StrokeColor = tint;
            canvas.StrokeSize = MathF.Max(0.7f, effect.Scale * 0.55f);

            DrawWrappedLine(canvas, rect, x - radius * 2f, y, x + radius * 2f, y);
            DrawWrappedLine(canvas, rect, x, y - radius * 2f, x, y + radius * 2f);

            canvas.FillColor = tint.WithAlpha(tint.Alpha * 0.35f);

            FillSoftWrappedCircle(canvas, rect, x, y, radius * 1.8f, tint, effect.Softness, effect.BlurRadius);
        }
    }

    private void DrawLightFlares(ICanvas canvas, RectF rect, ThemeEffectSettings effect, Color primary, Color secondary)
    {
        int count = Math.Clamp((int)MathF.Round(3 * effect.Density), 1, 10);
        float phase = (float)(elapsed * effect.Speed * 0.035d % 1d);

        for (int i = 0; i < count; i++)
        {
            float x = Wrap((phase + i / (float)count) * rect.Width, rect.Width);
            float y = rect.Height * (0.18f + (i * 0.381966f % 1f) * 0.64f);
            float radius = MathF.Max(8f, Math.Min(rect.Width, rect.Height) * 0.045f * effect.Scale);
            Color tint = (i % 2 == 0 ? primary : secondary).WithAlpha(effect.Opacity * effect.Intensity * 0.18f);

            FillSoftWrappedCircle(canvas, rect, x, y, radius, tint, effect.Softness, effect.BlurRadius);

            canvas.StrokeColor = tint.WithAlpha(tint.Alpha * 0.75f);
            canvas.StrokeSize = MathF.Max(0.8f, effect.Scale);

            DrawWrappedLine(canvas, rect, x - radius * 2.8f, y, x + radius * 2.8f, y);
            DrawWrappedLine(canvas, rect, x, y - radius * 1.7f, x, y + radius * 1.7f);
        }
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
        values.Length == 0 
            ? 0.18f + 0.12f * MathF.Sin(index * 0.4f + (float)elapsed) 
            : Math.Clamp(values[index % values.Length], 0f, 1f);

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