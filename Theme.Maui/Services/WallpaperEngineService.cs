using System.Text.Json;
using System.Text.RegularExpressions;
using Theme.Maui.Models;

namespace Theme.Maui.Services;

/// <summary>
/// Discovers accessible Wallpaper Engine video/image wallpapers; scene and web projects require the original renderer.
/// </summary>
public static class WallpaperEngineService
{
    private const string AndroidCompanionPackage = "io.wallpaperengine.weclient";

    /// <summary>
    /// Gets whether the Wallpaper Engine companion app is installed on Android.
    /// </summary>
    public static bool IsAndroidCompanion
    {
        get
        {
            #if ANDROID
            return IsInstalled();
            #else
            return false;
            #endif
        }
    }

    /// <summary>
    /// Checks whether Wallpaper Engine is installed in a supported Steam library.
    /// </summary>
    public static bool IsInstalled()
    {
        #if WINDOWS
        return GetWorkshopRoots().Any(Directory.Exists) || GetEngineRoots().Any(Directory.Exists) || IsEngineProcessRunning();
        #elif ANDROID
        try
        {
            _ = Android.App.Application.Context.PackageManager?.GetApplicationInfo(AndroidCompanionPackage, 0);

            return true;
        }
        catch 
        { 
            return false; 
        }
        #else
        return false;
        #endif
    }

    /// <summary>
    /// Attempts to launch the Wallpaper Engine companion application and reports whether it was started.
    /// </summary>
    public static bool TryOpenCompanion()
    {
        #if ANDROID
        try
        {
            Android.Content.Context context = Android.App.Application.Context;
            Android.Content.Intent? intent = context.PackageManager?.GetLaunchIntentForPackage(AndroidCompanionPackage);

            if (intent is null) return false;

            intent.AddFlags(Android.Content.ActivityFlags.NewTask);
            context.StartActivity(intent);

            return true;
        }
        catch 
        { 
            return false; 
        }
        #else
        return false;
        #endif
    }

    /// <summary>
    /// Returns the supported Wallpaper Engine media files discovered in the installed libraries.
    /// </summary>
    public static IReadOnlyList<WallpaperEngineItem> GetAvailableWallpapers(CancellationToken cancellationToken = default)
    {
        #if WINDOWS
        List<WallpaperEngineItem> result = [];
        HashSet<string> seenProjectIds = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> seenSources = new(StringComparer.OrdinalIgnoreCase);

        foreach (string root in GetWorkshopRoots()
            .Where(Directory.Exists)
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();

            IEnumerable<string> folders;

            try
            {
                folders = Directory.EnumerateDirectories(root)
                    .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
            catch (IOException)
            {
                continue;
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }
            catch (System.Security.SecurityException)
            {
                continue;
            }

            foreach (string folder in folders)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    string projectId = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder));

                    if (seenProjectIds.Contains(projectId)) continue;

                    string projectPath = Path.Combine(folder, "project.json");
                    string? type = null;
                    string? projectTitle = null;
                    string? declaredFile = null;
                    string? previewName = null;

                    if (File.Exists(projectPath))
                    {
                        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(projectPath));
                        JsonElement project = document.RootElement;

                        type = project.ReadStringProperty("type")?.ToLowerInvariant();
                        projectTitle = project.ReadStringProperty("title");
                        declaredFile = project.ReadStringProperty("file");
                        previewName = project.ReadStringProperty("preview");
                    }

                    string folderRoot = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
                    string? declaredPath = 
                        string.IsNullOrWhiteSpace(declaredFile) ? null : Path.GetFullPath(Path.Combine(folder, declaredFile));

                    if (declaredPath is not null && !declaredPath.StartsWith(folderRoot, StringComparison.OrdinalIgnoreCase)) declaredPath = null;

                    string? declaredPreview = 
                        string.IsNullOrWhiteSpace(previewName) ? null : Path.GetFullPath(Path.Combine(folder, previewName));

                    if (declaredPreview is not null 
                        && (!declaredPreview.StartsWith(folderRoot, StringComparison.OrdinalIgnoreCase) 
                            || !File.Exists(declaredPreview) 
                            || !declaredPreview.IsImage())) declaredPreview = null;

                    string? source = declaredPath is not null 
                                        && File.Exists(declaredPath) 
                                        && declaredPath.IsSupportedMedia() 
                                        && !declaredPath.IsPreviewAsset() ? declaredPath : null;

                    if (source is null)
                    {
                        string[] media = folder.EnumerateSupportedMedia(cancellationToken);
                        string[] contentMedia = media.Where(path => !path.IsPreviewAsset()).ToArray();
                        IReadOnlyList<string> candidates = contentMedia.Length > 0 ? contentMedia : media;

                        source =  candidates.SelectBestMedia(preferVideo: type != "image");
                    }

                    if (source is null) continue;

                    source = Path.GetFullPath(source);

                    if (!seenSources.Add(source)) continue;

                    seenProjectIds.Add(projectId);

                    bool isScenePreview = source.IsPreviewAsset() 
                        || declaredPreview is not null 
                        && string.Equals(source, declaredPreview, StringComparison.OrdinalIgnoreCase);

                    string? preview = 
                        declaredPreview ?? folder.FindTopLevelPreview(cancellationToken) ?? (source.IsImage() ? source : null);

                    result.Add(new WallpaperEngineItem(
                        string.IsNullOrWhiteSpace(projectTitle) ? projectId : projectTitle,
                        source,
                        IsVideo(source),
                        preview,
                        isScenePreview));
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (JsonException) { }
                catch (ArgumentException) { }
                catch (NotSupportedException) { }
                catch (InvalidOperationException) { }
                catch (System.Security.SecurityException) { }
            }
        }

        return result
            .OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(item => item.Source, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        #else
        return [];
        #endif
    }

    private static string? ReadStringProperty(this JsonElement element, string propertyName) 
        => element.ValueKind == JsonValueKind.Object 
        && element.TryGetProperty(propertyName, out JsonElement value) 
        && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

#if WINDOWS
    private static string[] EnumerateSupportedMedia(this string projectFolder, CancellationToken cancellationToken)
    {
        const int maxFilesPerDirectory = 256;
        const int maxSubdirectories = 32;
        const int maxTotalFiles = 512;

        List<string> media = new(capacity: 32);

        void AddFiles(string directory, int limit)
        {
            foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.TopDirectoryOnly).Take(limit))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (file.IsSupportedMedia()) media.Add(file);
                if (media.Count >= maxTotalFiles) return;
            }
        }

        AddFiles(projectFolder, maxFilesPerDirectory);

        if (media.Count >= maxTotalFiles) return media.ToArray();

        int visitedDirectories = 0;

        foreach (string directory in Directory.EnumerateDirectories(projectFolder, "*", SearchOption.TopDirectoryOnly))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (++visitedDirectories > maxSubdirectories) break;

            string name = Path.GetFileName(directory);

            if (name.Equals("node_modules", StringComparison.OrdinalIgnoreCase) 
                || name.Equals(".git", StringComparison.OrdinalIgnoreCase) 
                || name.Equals("cache", StringComparison.OrdinalIgnoreCase) 
                || name.Equals("temp", StringComparison.OrdinalIgnoreCase) 
                || name.Equals("logs", StringComparison.OrdinalIgnoreCase) 
                || ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) != 0)) continue;

            AddFiles(directory, 32);

            if (media.Count >= maxTotalFiles) break;
        }

        return media.ToArray();
    }

    private static string? FindTopLevelPreview(this string projectFolder, CancellationToken cancellationToken)
    {
        foreach (string file in Directory.EnumerateFiles(projectFolder, "*", SearchOption.TopDirectoryOnly).Take(256))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (Path.GetFileName(file).StartsWith("preview", StringComparison.OrdinalIgnoreCase) && file.IsImage()) return file;
        }

        return null;
    }
#endif

#if WINDOWS
    private static bool IsEngineProcessRunning() =>
        System.Diagnostics.Process.GetProcessesByName("wallpaper64").Length > 0 ||
        System.Diagnostics.Process.GetProcessesByName("wallpaperservice64").Length > 0;

    private static IEnumerable<string> GetEngineRoots()
    {
        string[] candidates =
        [
            .. GetSteamRoots().Select(root => Path.Combine(root, "steamapps", "common", "wallpaper_engine")),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Wallpaper Engine")
        ];

        return candidates;
    }

    private static IEnumerable<string> GetSteamRoots()
    {
        HashSet<string> roots = new(StringComparer.OrdinalIgnoreCase);
        string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        string programFiles64 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        foreach (string path in new[]
        {
            Path.Combine(programFiles, "Steam"),
            Path.Combine(programFiles64, "Steam"),
            Path.Combine(local, "Programs", "Steam")
        })

        if (Directory.Exists(path)) roots.Add(path);

        using (Microsoft.Win32.RegistryKey? user = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
        {
            string? steamPath = user?.GetValue("SteamPath") as string ?? user?.GetValue("InstallPath") as string;

            if (!string.IsNullOrWhiteSpace(steamPath) && Directory.Exists(steamPath)) roots.Add(steamPath);
        }

        using (Microsoft.Win32.RegistryKey? machine = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam"))
        {
            string? steamPath = machine?.GetValue("InstallPath") as string;

            if (!string.IsNullOrWhiteSpace(steamPath) && Directory.Exists(steamPath)) roots.Add(steamPath);
        }

        return roots;
    }

    private static IEnumerable<string> GetWorkshopRoots()
    {
        HashSet<string> steamRoots = new(GetSteamRoots(), StringComparer.OrdinalIgnoreCase);

        foreach (string root in steamRoots.ToArray())
        {
            string libraries = Path.Combine(root, "steamapps", "libraryfolders.vdf");

            if (!File.Exists(libraries)) continue;

            try
            {
                string text = File.ReadAllText(libraries);

                foreach (Match match in Regex.Matches(text, @"""path""\s+""([^""]+)""")) steamRoots.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        return steamRoots.Select(root => Path.Combine(root, "steamapps", "workshop", "content", "431960"));
    }
#endif

    private static bool IsPreviewAsset(this string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);

        return name.StartsWith("preview", StringComparison.OrdinalIgnoreCase) 
               || name.StartsWith("thumb", StringComparison.OrdinalIgnoreCase) 
               || name.StartsWith("thumbnail", StringComparison.OrdinalIgnoreCase) 
               || name.StartsWith("poster", StringComparison.OrdinalIgnoreCase);
    }

    private static string? SelectBestMedia(this IEnumerable<string> paths, bool preferVideo) =>  paths
        .OrderBy(path => preferVideo ? (path.IsVideo() ? 0 : 1) : (path.IsImage() ? 0 : 1))
        .ThenByDescending(path =>
        {
            try 
            { 
                return new FileInfo(path).Length; 
            }
            catch 
            { 
                return 0L; 
            }
        })
        .FirstOrDefault();

    private static bool IsSupportedMedia(this string path) => IsImage(path) || IsVideo(path);

    private static bool IsImage(this string path) =>
        new[] { ".jpg", ".jpeg", ".png", ".webp", ".bmp", ".gif" }.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
    
    private static bool IsVideo(this string path) =>
        new[] { ".mp4", ".webm", ".m4v", ".mov", ".mkv", ".avi", ".wmv", ".mpeg", ".mpg" }.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
}
