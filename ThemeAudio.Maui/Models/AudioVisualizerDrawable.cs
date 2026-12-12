using ColorCoreLib.Models;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;

namespace ThemeAudio.Maui.Models;

/// <summary>
/// Renders audio-reactive visualizer shapes using the current playback spectrum and settings.
/// </summary>
internal sealed class AudioVisualizerDrawable : IDrawable
{
    private double elapsed;
    private readonly float[] smoothed = new float[64];

    /// <summary>
    /// Gets or sets the settings that control the audio visualization style and behavior.
    /// </summary>
    public AudioVisualizerSettings Settings { get; set; } = new();
    /// <summary>
    /// Gets or sets the audio spectrum samples used by the next draw pass.
    /// </summary>
    public float[]? Spectrum { get; set; }

    /// <summary>
    /// Advances time-dependent visualizer animation state by the supplied elapsed time.
    /// </summary>
    public void Advance(float seconds) => elapsed += Math.Clamp(seconds, 0f, 0.1f);

    /// <summary>
    /// Renders the configured audio visualization into the supplied rectangle.
    /// </summary>
    public void Draw(ICanvas canvas, RectF rect)
    {
        if (rect.Width <= 0 || rect.Height <= 0 || !Settings.IsEnabled) return;

        int bands = Math.Clamp(Settings.BandCount, 8, 64);
        float[] source = Spectrum ?? Array.Empty<float>();
        float alpha = Settings.Sensitivity;
        ColorRgba baseColor = ColorRgba.FromHex("#62E6D0");
        ColorRgba secondColor = ColorRgba.FromHex("#9B8CFF");

        canvas.SaveState();
        canvas.ClipRectangle(rect);

        switch (Settings.Kind)
        {
            case ThemeVisualizerKind.Waveform:
                DrawWave(canvas, rect, source, bands, baseColor, alpha);
                break;
            case ThemeVisualizerKind.Radial:
                DrawRadial(canvas, rect, source, bands, baseColor, secondColor, alpha);
                break;
            case ThemeVisualizerKind.Dots:
                DrawDots(canvas, rect, source, bands, baseColor, alpha);
                break;
            case ThemeVisualizerKind.MirrorBars:
                DrawBars(canvas, rect, source, bands, baseColor, alpha, true);
                break;
            case ThemeVisualizerKind.Spectrum:
                DrawSpectrum(canvas, rect, source, bands, baseColor, secondColor, alpha);
                break;
            case ThemeVisualizerKind.Liquid:
                DrawLiquid(canvas, rect, source, bands, baseColor, secondColor, alpha);
                break;
            default:
                DrawBars(canvas, rect, source, bands, baseColor, alpha, false);
                break;
        }

        canvas.RestoreState();
    }

    private void DrawBars(ICanvas canvas, RectF rect, float[] source, int bands, ColorRgba color, float sensitivity, bool mirror)
    {
        float gap = Math.Max(1f, rect.Width / bands * (1f - Settings.BarWidth));
        float barWidth = Math.Max(1f, rect.Width / bands - gap);
        float center = rect.Top + rect.Height * 0.52f;

        for (int i = 0; i < bands; i++)
        {
            float value = GetValue(source, i, sensitivity);
            float height = Math.Max(2, value * rect.Height * Settings.Height);
            float x = rect.Left + i * rect.Width / bands + gap / 2;

            canvas.FillColor = ToColor(ColorRgba.Lerp(color, ColorRgba.FromHex("#A78BFA"), i / (float)bands));

            if (mirror) canvas.FillRoundedRectangle(x, center - height / 2, barWidth, height, Math.Min(5, barWidth / 2));
            else canvas.FillRoundedRectangle(x, center - height, barWidth, height, Math.Min(5, barWidth / 2));
        }
    }

    private void DrawWave(ICanvas canvas, RectF rect, float[] source, int bands, ColorRgba color, float sensitivity)
    {
        canvas.StrokeColor = ToColor(color);
        canvas.StrokeSize = Math.Max(1.5f, rect.Width / 360f * 2f);
        PointF previous = default;

        for (int i = 0; i <= bands * 2; i++)
        {
            float x = rect.Left + rect.Width * i / (bands * 2f);
            float amplitude = GetValue(source, i % bands, sensitivity) * rect.Height * Settings.Height;
            float y = rect.Top + rect.Height * 0.5f + MathF.Sin(i * 0.47f + (float)elapsed * 2f) * amplitude;
            PointF current = new(x, y);

            if (i > 0) canvas.DrawLine(previous, current);

            previous = current;
        }
    }

    private void DrawRadial(ICanvas canvas, RectF rect, float[] source, int bands, ColorRgba primary, ColorRgba secondary, float sensitivity)
    {
        float radius = Math.Min(rect.Width, rect.Height) * 0.2f;
        PointF center = new(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2);

        for (int i = 0; i < bands; i++)
        {
            float angle = i * MathF.Tau / bands;
            float value = GetValue(source, i, sensitivity);
            float endRadius = radius + value * Math.Min(rect.Width, rect.Height) * Settings.Height;
            canvas.StrokeColor = ToColor(ColorRgba.Lerp(primary, secondary, i / (float)bands).WithAlpha(0.4f + value * 0.6f));
            canvas.StrokeSize = 2.2f;

            canvas.DrawLine(
                center.X + MathF.Cos(angle) * radius, 
                center.Y + MathF.Sin(angle) * radius,
                center.X + MathF.Cos(angle) * endRadius, 
                center.Y + MathF.Sin(angle) * endRadius);
        }
    }

    private void DrawDots(ICanvas canvas, RectF rect, float[] source, int bands, ColorRgba color, float sensitivity)
    {
        for (int i = 0; i < bands; i++)
        {
            float value = GetValue(source, i, sensitivity);
            canvas.FillColor = ToColor(color.WithAlpha(0.25f + value * 0.75f));

            canvas.FillCircle(
                rect.Left + rect.Width * (i + 0.5f) / bands,
                rect.Top + rect.Height * 0.5f, 
                2.5f + value * 18f);
        }
    }

    private void DrawSpectrum(ICanvas canvas, RectF rect, float[] source, int bands, ColorRgba primary, ColorRgba secondary, float sensitivity)
    {
        float column = rect.Width / bands;

        for (int i = 0; i < bands; i++)
        {
            float value = GetValue(source, i, sensitivity);
            canvas.FillColor = ToColor(ColorRgba.Lerp(primary, secondary, value));

            canvas.FillRectangle(
                rect.Left + i * column, 
                rect.Top + rect.Height * (1 - value * Settings.Height),
                column + 1, 
                rect.Height * value * Settings.Height);
        }
    }

    private void DrawLiquid(ICanvas canvas, RectF rect, float[] source, int bands, ColorRgba primary, ColorRgba secondary, float sensitivity)
    {
        for (int i = 0; i < bands; i++)
        {
            float value = GetValue(source, i, sensitivity);
            float width = rect.Width / bands;
            float height = value * rect.Height * Settings.Height;
            canvas.FillColor = ToColor(ColorRgba.Lerp(primary, secondary, i / (float)bands).WithAlpha(0.7f));

            canvas.FillRoundedRectangle(
                rect.Left + i * width, rect.Bottom - height,
                width + 1, 
                height + 5, width / 2);
            canvas.FillCircle(rect.Left + (i + 0.5f) * width, rect.Bottom - height, width * 0.5f);
        }
    }

    private float GetValue(float[] source, int index, float sensitivity)
    {
        float input = source.Length == 0 ? 0f : Math.Clamp(source[index % source.Length] * sensitivity, 0f, 1f);
        float smoothing = Settings.Smoothing;
        smoothed[index] = smoothed[index] * smoothing + input * (1f - smoothing);

        return smoothed[index];
    }

    private static Color ToColor(ColorRgba color) => new(color.R, color.G, color.B, color.A);
}
