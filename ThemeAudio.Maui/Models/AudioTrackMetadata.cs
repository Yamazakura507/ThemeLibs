namespace ThemeAudio.Maui.Models;

/// <summary>
/// Describes a playable audio track and its optional embedded artwork.
/// </summary>
/// <param name="Title">Display title of the track.</param>
/// <param name="Artist">Performer or artist name.</param>
/// <param name="Album">Album title.</param>
/// <param name="Duration">Track duration.</param>
/// <param name="ArtworkBytes">Optional encoded artwork bytes.</param>
/// <param name="SourcePath">Original media source path or identifier.</param>
public sealed record AudioTrackMetadata(
    string Title,
    string Artist,
    string Album,
    TimeSpan Duration,
    byte[]? ArtworkBytes,
    string SourcePath)
{
    /// <summary>
    /// Gets whether the metadata contains non-empty artwork bytes.
    /// </summary>
    public bool HasArtwork => ArtworkBytes is { Length: > 0 };
}
