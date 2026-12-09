namespace ThemeAudio.Maui.Models;

public sealed record AudioTrackMetadata(
    string Title,
    string Artist,
    string Album,
    TimeSpan Duration,
    byte[]? ArtworkBytes,
    string SourcePath)
{
    public bool HasArtwork => ArtworkBytes is { Length: > 0 };
}