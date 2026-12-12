using ColorCoreLib.Models;
using HardwareCapabilitiesLib.Services;
using SkiaSharp;

namespace ThemeEffects.Maui.Services;

/// <summary>
/// Bounded image preprocessing. Color grading is delegated to the existing ColorLibs GPU/CPU pipeline.
/// </summary>
public static class ThemeImageProcessor
{
    /// <summary>
    /// Processes the supplied image data using the requested theme effects and returns the resulting image bytes.
    /// </summary>
    public static async ValueTask<byte[]> ProcessAsync(
        byte[] sourceBytes,
        ColorEffectSettings? colorEffects = null,
        float blurRadius = 0,
        int maximumSide = 960,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sourceBytes);

        if (maximumSide < 64) throw new ArgumentOutOfRangeException(nameof(maximumSide));

        using SKData encodedSource = SKData.CreateCopy(sourceBytes);
        using SKCodec codec = SKCodec.Create(encodedSource) ?? throw new InvalidDataException("Unable to decode the theme image.");
        SKImageInfo sourceInfo = codec.Info;

        if (sourceInfo.Width <= 0 || sourceInfo.Height <= 0) throw new InvalidDataException("The theme image has invalid dimensions.");

        float scale = Math.Min(1f, maximumSide / (float)Math.Max(sourceInfo.Width, sourceInfo.Height));
        int width = Math.Max(1, (int)Math.Round(sourceInfo.Width * scale));
        int height = Math.Max(1, (int)Math.Round(sourceInfo.Height * scale));
        SKImageInfo targetInfo = new(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
        using SKBitmap bitmap = SKBitmap.Decode(codec, targetInfo) ?? throw new InvalidDataException("The theme image could not be decoded at the requested size.");

        if (colorEffects is not null)
        {
            ColorRgba[] pixels = new ColorRgba[checked(width * height)];

            for (int y = 0, i = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++, i++)
                {
                    SKColor pixel = bitmap.GetPixel(x, y);
                    pixels[i] = ColorRgba.FromBytes(pixel.Red, pixel.Green, pixel.Blue, pixel.Alpha);
                }
            }

            using ColorProcessingPipeline pipeline = new();
            ColorRgba[] processed = await pipeline.ApplyAsync(pixels, colorEffects, cancellationToken);

            for (int y = 0, i = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++, i++)
                {
                    ColorRgba pixel = processed[i];
                    bitmap.SetPixel(x, y, new SKColor(
                        (byte)Math.Clamp((int)MathF.Round(pixel.R * 255), 0, 255),
                        (byte)Math.Clamp((int)MathF.Round(pixel.G * 255), 0, 255),
                        (byte)Math.Clamp((int)MathF.Round(pixel.B * 255), 0, 255),
                        (byte)Math.Clamp((int)MathF.Round(pixel.A * 255), 0, 255)));
                }
            }
        }

        if (blurRadius > 0.1f)
        {
            using SKBitmap blurred = new(bitmap.Info);
            using (SKCanvas blurCanvas = new(blurred))
            using (SKPaint paint = new()
            {
                ImageFilter = SKImageFilter.CreateBlur(Math.Clamp(blurRadius, 0.1f, 24f), Math.Clamp(blurRadius, 0.1f, 24f))
            })
                blurCanvas.DrawBitmap(bitmap, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None), paint);

            using SKImage blurredImage = SKImage.FromBitmap(blurred);
            using SKData blurredData = blurredImage.Encode(SKEncodedImageFormat.Jpeg, 88);

            return blurredData.ToArray();
        }

        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData encoded = image.Encode(SKEncodedImageFormat.Jpeg, 88);

        return encoded.ToArray();
    }
}
