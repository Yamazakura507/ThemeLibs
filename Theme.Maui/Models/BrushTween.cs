namespace Theme.Maui.Models
{
    internal sealed record BrushTween(LinearGradientBrush From, LinearGradientBrush To, long StartedAt, TimeSpan Duration);
}
