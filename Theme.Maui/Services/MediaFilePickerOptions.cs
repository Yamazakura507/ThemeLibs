using Microsoft.Maui.Storage;

namespace Theme.Maui.Services;

/// <summary>
/// Builds native file-picker filters from the active media extension allow-list.
/// </summary>
public static class MediaFilePickerOptions
{
    private static readonly IReadOnlyDictionary<string, string> MimeTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".png"] = "image/png",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".webp"] = "image/webp",
            [".gif"] = "image/gif",
            [".bmp"] = "image/bmp",
            [".tif"] = "image/tiff",
            [".tiff"] = "image/tiff",
            [".heic"] = "image/heic",
            [".heif"] = "image/heif",
            [".mp4"] = "video/mp4",
            [".m4v"] = "video/mp4",
            [".mov"] = "video/quicktime",
            [".webm"] = "video/webm",
            [".mkv"] = "video/x-matroska",
            [".avi"] = "video/x-msvideo",
            [".wmv"] = "video/x-ms-wmv",
            [".mp3"] = "audio/mpeg",
            [".m4a"] = "audio/mp4",
            [".aac"] = "audio/aac",
            [".wav"] = "audio/wav",
            [".flac"] = "audio/flac",
            [".ogg"] = "audio/ogg",
            [".opus"] = "audio/opus",
            [".wma"] = "audio/x-ms-wma",
            [".aiff"] = "audio/aiff",
            [".aif"] = "audio/aiff"
        };

    private static readonly IReadOnlyDictionary<string, string> AppleTypes =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".png"] = "public.png",
            [".jpg"] = "public.jpeg",
            [".jpeg"] = "public.jpeg",
            [".webp"] = "org.webmproject.webp",
            [".gif"] = "com.compuserve.gif",
            [".bmp"] = "com.microsoft.bmp",
            [".tif"] = "public.tiff",
            [".tiff"] = "public.tiff",
            [".heic"] = "public.heic",
            [".heif"] = "public.heif",
            [".mp4"] = "public.mpeg-4",
            [".m4v"] = "com.apple.m4v-video",
            [".mov"] = "com.apple.quicktime-movie",
            [".webm"] = "org.webmproject.webm",
            [".mkv"] = "org.matroska.mkv",
            [".avi"] = "public.avi",
            [".wmv"] = "com.microsoft.windows-media-wmv",
            [".mp3"] = "public.mp3",
            [".m4a"] = "public.mpeg-4-audio",
            [".aac"] = "public.aac-audio",
            [".wav"] = "com.microsoft.waveform-audio",
            [".flac"] = "org.xiph.flac",
            [".ogg"] = "org.xiph.ogg-audio",
            [".opus"] = "org.xiph.opus",
            [".wma"] = "com.microsoft.windows-media-wma",
            [".aiff"] = "public.aiff-audio",
            [".aif"] = "public.aiff-audio"
        };

    /// <summary>
    /// Creates file-picker options with the supported file extensions and the supplied dialog title.
    /// </summary>
    public static PickOptions Create(string title, IEnumerable<string> extensions)
    {
        ArgumentNullException.ThrowIfNull(extensions);

        string[] normalized = extensions
            .Select(NormalizeExtension)
            .Where(extension => extension.Length > 1)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (normalized.Length == 0) throw new ArgumentException("Для диалога выбора не заданы разрешённые форматы.", nameof(extensions));

        string[] windowsPatterns = normalized;
        string[] androidMimeTypes = normalized
            .Select(extension => MimeTypes.TryGetValue(extension, out string? mime) ? mime : "application/octet-stream")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        string[] appleTypes = normalized
            .Select(extension => AppleTypes.TryGetValue(extension, out string? type) ? type : "public.data")
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        FilePickerFileType fileTypes = new(new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            [DevicePlatform.WinUI] = windowsPatterns,
            [DevicePlatform.Android] = androidMimeTypes,
            [DevicePlatform.iOS] = appleTypes,
            [DevicePlatform.MacCatalyst] = appleTypes
        });

        return new PickOptions
        {
            PickerTitle = title,
            FileTypes = fileTypes
        };
    }

    private static string NormalizeExtension(string? value)
    {
        string extension = (value ?? string.Empty).Trim();

        if (extension.Length == 0) return string.Empty;

        return extension.StartsWith('.') ? extension.ToLowerInvariant() : "." + extension.ToLowerInvariant();
    }
}
