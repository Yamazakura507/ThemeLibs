using TagLib;
using ThemeAudio.Maui.Models;

namespace ThemeAudio.Maui.Services;

/// <summary>
/// Reads common audio tags and embedded album art without modifying the source file.
/// </summary>
public static class AudioMetadataReader
{
    /// <summary>
    /// Reads audio metadata from the specified file and returns the parsed track information.
    /// </summary>
    public static Task<AudioTrackMetadata> ReadAsync(string path, CancellationToken cancellationToken = default) =>
        Task.Run(() => Read(path), cancellationToken);

    private static AudioTrackMetadata Read(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string fallback = Path.GetFileNameWithoutExtension(path);

        try
        {
            using TagLib.File file = TagLib.File.Create(path);
            Tag tag = file.Tag;
            byte[]? artwork = tag.Pictures?.FirstOrDefault()?.Data?.Data;

            return new AudioTrackMetadata(
                string.IsNullOrWhiteSpace(tag.Title) ? fallback : tag.Title,
                string.IsNullOrWhiteSpace(tag.FirstPerformer) ? "Неизвестный исполнитель" : tag.FirstPerformer,
                tag.Album ?? string.Empty,
                file.Properties.Duration,
                artwork,
                path);
        }
        catch
        {
            return new AudioTrackMetadata(fallback, "Неизвестный исполнитель", string.Empty, TimeSpan.Zero, null, path);
        }
    }
}
