namespace Theme.Maui.Services;

/// <summary>
/// App-managed storage root for imported theme media and user assets.
/// </summary>
public sealed class ThemeStorageService
{
    private const string RootKey = "theme.storage.root.v1";
    private static readonly Lazy<ThemeStorageService> lazy = new(() => new ThemeStorageService());

    /// <summary>
    /// Gets the application-wide theme storage service instance.
    /// </summary>
    public static ThemeStorageService Shared => lazy.Value;

    /// <summary>
    /// Gets the default application data directory used for imported theme assets.
    /// </summary>
    public string DefaultRoot => Path.Combine(FileSystem.AppDataDirectory, "ThemeStudio");

    /// <summary>
    /// Gets or sets the current root.
    /// </summary>
    public string CurrentRoot { get; private set; }

    private ThemeStorageService()
    {
        string selected = Preferences.Default.Get(RootKey, DefaultRoot);
        CurrentRoot = Directory.Exists(selected) ? selected : DefaultRoot;

        Directory.CreateDirectory(CurrentRoot);
    }

    /// <summary>
    /// Changes the root directory used by the theme storage service.
    /// </summary>
    public async Task SetRootAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string fullPath = Path.GetFullPath(path.Trim());

        Directory.CreateDirectory(fullPath);

        string probe = Path.Combine(fullPath, $".theme-check-{Guid.NewGuid():N}.tmp");

        await File.WriteAllTextAsync(probe, "ok", cancellationToken);

        File.Delete(probe);

        CurrentRoot = fullPath;

        Preferences.Default.Set(RootKey, CurrentRoot);
    }

    /// <summary>
    /// Restores the theme storage directory to its application default.
    /// </summary>
    public void ResetToDefault()
    {
        CurrentRoot = DefaultRoot;

        Directory.CreateDirectory(CurrentRoot);
        Preferences.Default.Remove(RootKey);
    }

    /// <summary>
    /// Copies the selected media file into theme storage and returns the imported file path.
    /// </summary>
    public async Task<string> ImportFileAsync(FileResult file, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        Directory.CreateDirectory(CurrentRoot);

        string originalName = Path.GetFileName(file.FileName);

        if (string.IsNullOrWhiteSpace(originalName)) originalName = $"Импорт-{Guid.NewGuid():N}.bin";

        string baseName = Path.GetFileNameWithoutExtension(originalName);
        string extension = Path.GetExtension(originalName);
        string name = originalName;
        int duplicateIndex = 2;

        while (File.Exists(Path.Combine(CurrentRoot, name)))
        {
            name = $"{baseName} ({duplicateIndex}){extension}";
            duplicateIndex++;
        }

        string destination = Path.Combine(CurrentRoot, name);
        bool created = false;

        try
        {
            await using Stream input = await file.OpenReadAsync();
            await using FileStream output = new(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
            created = true;
            byte[] buffer = new byte[81920];
            long total = 0;
            int read;

            while ((read = await input.ReadAsync(buffer, cancellationToken)) > 0)
            {
                total += read;

                if (total > 256L * 1024 * 1024) throw new InvalidDataException("Файл превышает ограничение 256 МБ.");

                await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }

            return destination;
        }
        catch
        {
            if (created)
            {
                try 
                { 
                    File.Delete(destination); 
                } 
                catch (IOException) { } 
                catch (UnauthorizedAccessException) { }
            }

            throw;
        }
    }

    /// <summary>
    /// Returns the combined size of files currently managed by theme storage.
    /// </summary>
    public long GetStorageSize()
    {
        if (!Directory.Exists(CurrentRoot)) return 0;

        return Directory.EnumerateFiles(CurrentRoot, "*", SearchOption.AllDirectories).Select(path => new FileInfo(path).Length).Sum();
    }

    /// <summary>
    /// Returns the number of files currently managed by theme storage.
    /// </summary>
    public int GetFileCount() => Directory.Exists(CurrentRoot) ? Directory.EnumerateFiles(CurrentRoot, "*", SearchOption.AllDirectories).Count() : 0;
}
