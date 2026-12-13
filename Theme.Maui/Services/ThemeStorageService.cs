using System.Diagnostics;
using System.Text.Json;
using Theme.Maui.Models;

namespace Theme.Maui.Services;

/// <summary>
/// App-managed storage root for imported theme media and user assets.
/// </summary>
public sealed class ThemeStorageService
{
    private const string RootKey = "theme.storage.root.v1";
    private const string ImportedFilesKey = "theme.storage.imported-files.v1";
    private static readonly Lazy<ThemeStorageService> lazy = new(() => new ThemeStorageService());
    private readonly object importedFilesSync = new();
    private readonly HashSet<string> importedFiles = new(StringComparer.OrdinalIgnoreCase);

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
        LoadImportedFiles();
    }

    /// <summary>
    /// Moves the current storage contents to a new root, updates theme references,
    /// and removes the old directory after the migration has been committed.
    /// </summary>
    public async Task SetRootAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string oldRoot = Path.GetFullPath(CurrentRoot);
        string newRoot = Path.GetFullPath(path.Trim());

        if (PathsEqual(oldRoot, newRoot)) return;

        if (PathsEqual(oldRoot, Path.GetPathRoot(oldRoot) ?? oldRoot))
            throw new InvalidOperationException("Нельзя перемещать хранилище, если в качестве старой папки выбран корень диска.");

        if (IsSameOrNestedPath(oldRoot, newRoot) || IsSameOrNestedPath(newRoot, oldRoot))
            throw new InvalidOperationException("Новая папка хранилища не должна находиться внутри старой папки или содержать её.");

        Directory.CreateDirectory(newRoot);

        string probe = Path.Combine(newRoot, $".theme-check-{Guid.NewGuid():N}.tmp");

        try
        {
            await File.WriteAllTextAsync(probe, "ok", cancellationToken);
        }
        finally
        {
            try
            {
                if (File.Exists(probe)) File.Delete(probe);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        cancellationToken.ThrowIfCancellationRequested();

        DirectoryTree tree = ReadDirectoryTree(oldRoot);
        Dictionary<string, string> directoryMap = new(StringComparer.OrdinalIgnoreCase)
        {
            [oldRoot] = newRoot
        };
        Dictionary<string, string> movedFiles = new(StringComparer.OrdinalIgnoreCase);
        List<(string Source, string Destination)> moveJournal = [];

        try
        {
            foreach (string sourceDirectory in tree.Directories.OrderBy(directory => GetPathDepth(Path.GetRelativePath(oldRoot, directory))))
            {
                cancellationToken.ThrowIfCancellationRequested();

                string parent = Path.GetDirectoryName(sourceDirectory) ?? oldRoot;
                string mappedParent = directoryMap[parent];
                string desired = Path.Combine(mappedParent, Path.GetFileName(sourceDirectory));
                string destinationDirectory = GetAvailableDirectoryPath(desired);

                Directory.CreateDirectory(destinationDirectory);

                directoryMap[sourceDirectory] = destinationDirectory;
            }

            foreach (string sourceFile in tree.Files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                string sourceDirectory = Path.GetDirectoryName(sourceFile) ?? oldRoot;
                string mappedDirectory = directoryMap[sourceDirectory];
                string desired = Path.Combine(mappedDirectory, Path.GetFileName(sourceFile));
                string destinationFile = GetAvailableFilePath(desired);

                File.Move(sourceFile, destinationFile);
                moveJournal.Add((sourceFile, destinationFile));

                movedFiles[sourceFile] = destinationFile;
            }
        }
        catch
        {
            RollBackMoves(moveJournal);
            throw;
        }

        HashSet<string> previousImports;

        lock (importedFilesSync)
        {
            previousImports = new HashSet<string>(importedFiles, StringComparer.OrdinalIgnoreCase);
        }

        try
        {
            HashSet<string> updatedImports = new(StringComparer.OrdinalIgnoreCase);

            foreach (string importedPath in previousImports)
            {
                if (movedFiles.TryGetValue(importedPath, out string? movedPath)) updatedImports.Add(movedPath);
                else if (!IsSameOrNestedPath(oldRoot, importedPath)) updatedImports.Add(importedPath);
            }

            lock (importedFilesSync)
            {
                importedFiles.Clear();
                importedFiles.UnionWith(updatedImports);
                PersistImportedFilesLocked();
            }

            CurrentRoot = newRoot;

            Preferences.Default.Set(RootKey, CurrentRoot);
            await ThemeSettingsStore.Shared.RemapStoragePathsAsync(movedFiles).ConfigureAwait(false);
        }
        catch
        {
            CurrentRoot = oldRoot;

            try
            {
                Preferences.Default.Set(RootKey, oldRoot);
            }
            catch (Exception exception)
            {
                Debug.WriteLine($"Theme storage root rollback: {exception.Message}");
            }

            lock (importedFilesSync)
            {
                importedFiles.Clear();
                importedFiles.UnionWith(previousImports);

                try
                {
                    PersistImportedFilesLocked();
                }
                catch (Exception exception)
                {
                    Debug.WriteLine($"Theme storage manifest rollback: {exception.Message}");
                }
            }

            try
            {
                Dictionary<string, string> reverseMap = movedFiles.ToDictionary(
                    pair => pair.Value,
                    pair => pair.Key,
                    StringComparer.OrdinalIgnoreCase);

                await ThemeSettingsStore.Shared.RemapStoragePathsAsync(reverseMap).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                Debug.WriteLine($"Theme profile path rollback: {exception.Message}");
            }

            RollBackMoves(moveJournal);
            throw;
        }

        try
        {
            if (Directory.Exists(oldRoot)) Directory.Delete(oldRoot, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"Ресурсы перенесены в новую папку, но старую папку не удалось удалить: {oldRoot}", exception);
        }
    }

    /// <summary>
    /// Restores the theme storage directory to its application default, migrating its contents.
    /// </summary>
    public async Task ResetToDefaultAsync(CancellationToken cancellationToken = default)
    {
        await SetRootAsync(DefaultRoot, cancellationToken).ConfigureAwait(false);
        Preferences.Default.Remove(RootKey);
    }

    private static DirectoryTree ReadDirectoryTree(string root)
    {
        List<string> directories = [];
        List<string> files = [];
        Stack<string> pending = new();

        pending.Push(root);

        while (pending.TryPop(out string? current))
        {
            foreach (string entry in Directory.EnumerateFileSystemEntries(current))
            {
                FileAttributes attributes = File.GetAttributes(entry);

                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    throw new IOException($"Хранилище содержит ссылку или reparse point, перенос которого не поддерживается: {entry}");

                if ((attributes & FileAttributes.Directory) != 0)
                {
                    directories.Add(entry);
                    pending.Push(entry);
                }
                else
                {
                    files.Add(entry);
                }
            }
        }

        return new DirectoryTree(directories, files);
    }

    private static int GetPathDepth(string relativePath) =>
        relativePath.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries).Length;

    private static string GetAvailableDirectoryPath(string desiredPath)
    {
        if (!File.Exists(desiredPath)) return desiredPath;

        string parent = Path.GetDirectoryName(desiredPath) ?? throw new IOException("Не удалось определить родительскую папку.");
        string name = Path.GetFileName(desiredPath);
        int index = 2;

        string candidate;

        do
        {
            candidate = Path.Combine(parent, $"{name} ({index++})");
        }
        while (File.Exists(candidate) || Directory.Exists(candidate));

        return candidate;
    }

    private static string GetAvailableFilePath(string desiredPath)
    {
        if (!File.Exists(desiredPath) && !Directory.Exists(desiredPath)) return desiredPath;

        string parent = Path.GetDirectoryName(desiredPath) ?? throw new IOException("Не удалось определить родительскую папку.");
        string name = Path.GetFileNameWithoutExtension(desiredPath);
        string extension = Path.GetExtension(desiredPath);
        int index = 2;
        string candidate;

        do
        {
            candidate = Path.Combine(parent, $"{name} ({index++}){extension}");
        }
        while (File.Exists(candidate) || Directory.Exists(candidate));

        return candidate;
    }

    private static void RollBackMoves(IReadOnlyList<(string Source, string Destination)> journal)
    {
        for (int index = journal.Count - 1; index >= 0; index--)
        {
            (string source, string destination) = journal[index];

            try
            {
                if (!File.Exists(destination)) continue;

                Directory.CreateDirectory(Path.GetDirectoryName(source)!);
                File.Move(destination, source);
            }
            catch (Exception exception)
            {
                Debug.WriteLine($"Theme storage move rollback failed for '{destination}': {exception.Message}");
            }
        }
    }

    private static bool IsSameOrNestedPath(string parent, string candidate)
    {
        string relative = Path.GetRelativePath(parent, candidate);

        return relative == "."
            || (!Path.IsPathRooted(relative)
                && relative != ".."
                && !relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !relative.StartsWith($"..{Path.AltDirectorySeparatorChar}", StringComparison.Ordinal));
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

            await output.FlushAsync(cancellationToken);
            RegisterManagedFile(destination);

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
    /// Registers existing source files from a profile as app-managed imports.
    /// This migrates references created before the import manifest was introduced.
    /// </summary>
    public void RegisterManagedFiles(IEnumerable<string?> paths)
    {
        ArgumentNullException.ThrowIfNull(paths);

        foreach (string? path in paths)
        {
            if (string.IsNullOrWhiteSpace(path)) continue;

            try
            {
                RegisterManagedFile(path);
            }
            catch (Exception exception)
            {
                Debug.WriteLine($"Theme storage manifest migration: {exception.Message}");
            }
        }
    }

    /// <summary>
    /// Returns imported files that are no longer referenced by the active theme.
    /// For the app-private default root, untracked legacy files are also considered managed.
    /// For a user-selected folder, only files recorded in the import manifest can be deleted.
    /// </summary>
    public IReadOnlyList<string> GetUnreferencedFiles(IEnumerable<string?> referencedPaths)
    {
        ArgumentNullException.ThrowIfNull(referencedPaths);

        string root = Path.GetFullPath(CurrentRoot);

        if (!Directory.Exists(root)) return [];

        HashSet<string> references = new(StringComparer.OrdinalIgnoreCase);

        foreach (string? source in referencedPaths)
        {
            if (TryResolveManagedPath(source, root, out string fullPath))
                references.Add(fullPath);
        }

        string[] candidates;

        if (PathsEqual(root, Path.GetFullPath(DefaultRoot)))
        {
            candidates = Directory.EnumerateFiles(root, "*", SearchOption.TopDirectoryOnly).Select(Path.GetFullPath).ToArray();
        }
        else
        {
            lock (importedFilesSync)
            {
                candidates = importedFiles.ToArray();
            }
        }

        List<string> unused = [];

        foreach (string candidate in candidates)
        {
            if (!TryResolveManagedPath(candidate, root, out string fullPath)
                || !IsDirectChild(root, fullPath)
                || references.Contains(fullPath)
                || !File.Exists(fullPath)) continue;

            try
            {
                FileAttributes attributes = File.GetAttributes(fullPath);

                if ((attributes & (FileAttributes.Hidden | FileAttributes.ReparsePoint)) != 0) continue;
            }
            catch (IOException)
            {
                continue;
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }

            unused.Add(fullPath);
        }

        return unused;
    }

    /// <summary>
    /// Deletes a file only when it is a regular file directly managed by the configured theme-storage root.
    /// Returns false when the file could not be deleted.
    /// </summary>
    public bool TryDeleteManagedFile(string path)
    {
        string root = Path.GetFullPath(CurrentRoot);

        if (!TryResolveManagedPath(path, root, out string fullPath) || !IsDirectChild(root, fullPath)) return false;

        bool isTracked;

        lock (importedFilesSync)
        {
            isTracked = importedFiles.Contains(fullPath);
        }

        if (!isTracked && !PathsEqual(root, Path.GetFullPath(DefaultRoot))) return false;

        try
        {
            if (File.Exists(fullPath))
            {
                FileAttributes attributes = File.GetAttributes(fullPath);

                if ((attributes & (FileAttributes.Directory | FileAttributes.ReparsePoint)) != 0) return false;

                File.Delete(fullPath);

                if (File.Exists(fullPath)) return false;
            }

            if (isTracked) UnregisterManagedFile(fullPath);

            return true;
        }
        catch (IOException exception)
        {
            Debug.WriteLine($"Theme storage cleanup (I/O): {exception.Message}");

            return false;
        }
        catch (UnauthorizedAccessException exception)
        {
            Debug.WriteLine($"Theme storage cleanup (access): {exception.Message}");

            return false;
        }
    }

    private void RegisterManagedFile(string path)
    {
        string root = Path.GetFullPath(CurrentRoot);

        if (!TryResolveManagedPath(path, root, out string fullPath)
            || !IsDirectChild(root, fullPath)
            || !File.Exists(fullPath)) return;

        FileAttributes attributes = File.GetAttributes(fullPath);

        if ((attributes & (FileAttributes.Hidden | FileAttributes.ReparsePoint)) != 0) return;

        lock (importedFilesSync)
        {
            if (!importedFiles.Add(fullPath)) return;

            PersistImportedFilesLocked();
        }
    }

    private void UnregisterManagedFile(string path)
    {
        lock (importedFilesSync)
        {
            if (!importedFiles.Remove(path)) return;

            try
            {
                PersistImportedFilesLocked();
            }
            catch (Exception exception)
            {
                Debug.WriteLine($"Theme storage manifest update: {exception.Message}");
            }
        }
    }

    private void LoadImportedFiles()
    {
        try
        {
            string? json = Preferences.Default.Get<string?>(ImportedFilesKey, null);

            if (string.IsNullOrWhiteSpace(json)) return;

            string[]? paths = JsonSerializer.Deserialize<string[]>(json);

            if (paths is null) return;

            lock (importedFilesSync)
            {
                foreach (string path in paths)
                {
                    if (string.IsNullOrWhiteSpace(path)) continue;

                    try
                    {
                        importedFiles.Add(Path.GetFullPath(path));
                    }
                    catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException)
                    {
                        // Ignore malformed entries from an older manifest.
                    }
                }
            }
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Theme storage manifest load: {exception.Message}");
        }
    }

    private void PersistImportedFilesLocked() => Preferences.Default.Set(ImportedFilesKey, JsonSerializer.Serialize(importedFiles));

    private static bool PathsEqual(string left, string right) =>
        StringComparer.OrdinalIgnoreCase.Equals(Path.TrimEndingDirectorySeparator(left), Path.TrimEndingDirectorySeparator(right));

    private static bool IsDirectChild(string root, string candidate) => PathsEqual(Path.GetDirectoryName(candidate) ?? string.Empty, root);

    private static bool TryResolveManagedPath(string? path, string root, out string fullPath)
    {
        fullPath = string.Empty;

        if (string.IsNullOrWhiteSpace(path) || (Uri.TryCreate(path, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https")) return false;

        try
        {
            string candidate = Path.GetFullPath(path);
            string relative = Path.GetRelativePath(root, candidate);

            if (relative == "."
                || Path.IsPathRooted(relative)
                || relative == ".."
                || relative.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                || relative.StartsWith($"..{Path.AltDirectorySeparatorChar}", StringComparison.Ordinal)) return false;

            fullPath = candidate;

            return true;
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException)
        {
            return false;
        }
    }

    /// <summary>
    /// Returns the number of files currently managed by theme storage.
    /// </summary>
    public int GetFileCount() => Directory.Exists(CurrentRoot) ? Directory.EnumerateFiles(CurrentRoot, "*", SearchOption.AllDirectories).Count() : 0;
}
