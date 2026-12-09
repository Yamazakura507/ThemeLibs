namespace ThemeCoreLib.Models;
public sealed record ThemeTextSettings
{
    public double FontSize{ get; init; } = 14;
    public bool IsBold{ get; init; }
    public bool IsItalic{ get; init; }
    public bool IsUnderlined{ get; init; }
    public bool IsStrikethrough{ get; init; }
    public bool ShakeEnabled{ get; init; }
    public float ShakeIntensity{ get; init; } =.35f;

    public ThemeTextSettings Normalize() => this with
    {
        FontSize = Math.Clamp(FontSize,8,48),
        ShakeIntensity = Math.Clamp(ShakeIntensity,0,1)
    };
}