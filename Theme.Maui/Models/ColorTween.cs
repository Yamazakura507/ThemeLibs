namespace Theme.Maui.Models
{
    internal sealed record ColorTween(Color From, Color To, long StartedAt, TimeSpan Duration);
}
