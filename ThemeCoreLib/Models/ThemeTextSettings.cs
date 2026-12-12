namespace ThemeCoreLib.Models;

/// <summary>
/// Represents font and text-decoration settings for interface text.
/// </summary>
public sealed record ThemeTextSettings
{
    /// <summary>
    /// Gets the base interface font size.
    /// </summary>
    public double FontSize { get; init; } = 14;

    /// <summary>
    /// Gets the requested system font family: System, Serif or Monospace.
    /// </summary>
    public string FontFamily { get; init; } = "System";

    /// <summary>
    /// Gets whether text is bold.
    /// </summary>
    public bool IsBold { get; init; }

    /// <summary>
    /// Gets whether text is italic.
    /// </summary>
    public bool IsItalic { get; init; }

    /// <summary>
    /// Gets whether text is underlined.
    /// </summary>
    public bool IsUnderlined { get; init; }

    /// <summary>
    /// Gets whether text is struck through.
    /// </summary>
    public bool IsStrikethrough { get; init; }

    /// <summary>
    /// Returns a normalized settings copy with values constrained to supported ranges.
    /// </summary>
    public ThemeTextSettings Normalize() => this with
    {
        FontSize = Math.Clamp(double.IsFinite(FontSize) ? FontSize : 14d, 12d, 20d),
        FontFamily = FontFamily is "Serif" or "Monospace" ? FontFamily : "System"
    };
}
