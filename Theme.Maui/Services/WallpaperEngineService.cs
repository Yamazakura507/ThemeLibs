using System.Text.Json;
using System.Text.RegularExpressions;

namespace Theme.Maui.Services;

public sealed record WallpaperEngineItem(string Name, string Source, bool IsVideo, string? Preview, bool IsScenePreview = false);

/// <summary>
/// Discovers accessible Wallpaper Engine video/image wallpapers; scene and web projects require the original renderer.
/// </summary>
public static class WallpaperEngineService
{
    private const string AndroidCompanionPackage = "io.wallpaperengine.weclient";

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

    public static IReadOnlyList<WallpaperEngineItem> GetAvailableWallpapers()
    {
        #if WINDOWS
        List<WallpaperEngineItem> result = [];

        foreach (string root in GetWorkshopRoots().Where(Directory.Exists))
        {
            IEnumerable<string> folders;
            try 
            { 
                folders = Directory.EnumerateDirectories(root).ToArray(); 
            }
            catch (IOException) 
            { 
                continue; 
            }
            catch (UnauthorizedAccessException) 
            { 
                continue; 
            }

            foreach (string folder in folders)
            {
                try
                {
                    string projectPath = Path.Combine(folder, "project.json");
                    string? type = null;
                    string? projectTitle = null;
                    string? declaredFile = null;

                    if (File.Exists(projectPath))
                    {
                        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(projectPath));
                        JsonElement project = document.RootElement;

                        if (project.TryGetProperty("type", out JsonElement typeElement)) type = typeElement.GetString()?.ToLowerInvariant();
                        if (project.TryGetProperty("title", out JsonElement titleElement)) projectTitle = titleElement.GetString();
                        if (project.TryGetProperty("file", out JsonElement fileElement)) declaredFile = fileElement.GetString();
                    }

                    string folderRoot = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
                    string? declaredPath = 
                        string.IsNullOrWhiteSpace(declaredFile) ? null : Path.GetFullPath(Path.Combine(folder, declaredFile));
                    if (declaredPath is not null && !declaredPath.StartsWith(folderRoot, StringComparison.OrdinalIgnoreCase)) declaredPath = null;

                    string? previewName = null;
                    string projectFile = Path.Combine(folder, "project.json");

                    if (File.Exists(projectFile))
                    {
                        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(projectFile));

                        if (document.RootElement.TryGetProperty("preview", out JsonElement previewElement)) previewName = previewElement.GetString();
                    }

                    string? declaredPreview = 
                        string.IsNullOrWhiteSpace(previewName) ? null : Path.GetFullPath(Path.Combine(folder, previewName));

                    if (declaredPreview is not null 
                        && (!declaredPreview.StartsWith(folderRoot, StringComparison.OrdinalIgnoreCase) 
                        || !File.Exists(declaredPreview) 
                        || !IsSupportedMedia(declaredPreview))) declaredPreview = null;

                    string[] media = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Where(IsSupportedMedia).ToArray();

                    string[] contentMedia = media.Where(path => !IsPreviewAsset(path)).ToArray();
                    IReadOnlyList<string> sourceCandidates = contentMedia.Length > 0 ? contentMedia : media;

                    bool isScenePreview = false;

                    string? source;
                    if (declaredPath is not null 
                        && File.Exists(declaredPath) 
                        && IsSupportedMedia(declaredPath) 
                        && !IsPreviewAsset(declaredPath)) source = declaredPath;
                    else if (type is "scene" or "web" or "video") source = SelectBestMedia(sourceCandidates, preferVideo: true);
                    else if (type == "image") source = SelectBestMedia(sourceCandidates, preferVideo: false);
                    else source = SelectBestMedia(sourceCandidates, preferVideo: true);

                    if (source is null) continue;

                    isScenePreview = IsPreviewAsset(source) 
                        || declaredPreview is not null 
                        && string.Equals(source, declaredPreview, StringComparison.OrdinalIgnoreCase);

                    string? preview = declaredPreview ?? 
                        Directory.EnumerateFiles(folder, "*", SearchOption.TopDirectoryOnly).FirstOrDefault(path =>
                                Path.GetFileName(path).StartsWith("preview", StringComparison.OrdinalIgnoreCase) && IsImage(path))
                        ?? (IsImage(source) ? source : null);

                    result.Add(new WallpaperEngineItem(
                        string.IsNullOrWhiteSpace(projectTitle) ? Path.GetFileName(folder) : projectTitle,
                        source,
                        IsVideo(source),
                        preview,
                        isScenePreview));

                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (JsonException) { }
            }
        }
        return result;
        #else
        return [];
        #endif
    }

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

    private static bool IsPreviewAsset(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);

        return name.StartsWith("preview", StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("thumb", StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("thumbnail", StringComparison.OrdinalIgnoreCase) ||
               name.StartsWith("poster", StringComparison.OrdinalIgnoreCase);
    }

    private static string? SelectBestMedia(IEnumerable<string> paths, bool preferVideo) =>  paths
        .OrderBy(path => preferVideo ? (IsVideo(path) ? 0 : 1) : (IsImage(path) ? 0 : 1))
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

    private static bool IsSupportedMedia(string path) => IsImage(path) || IsVideo(path);

    private static bool IsImage(string path) =>
        new[] { ".jpg", ".jpeg", ".png", ".webp", ".bmp", ".gif" }.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
    private static bool IsVideo(string path) =>
        new[] { ".mp4", ".webm", ".m4v", ".mov", ".mkv", ".avi", ".wmv", ".mpeg", ".mpg" }.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
}
