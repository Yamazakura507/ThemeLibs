using System.Text.Json;
using ThemeCoreLib.Models;
using ThemeCoreLib.Enums;
using System.Diagnostics;

namespace Theme.Maui.Services;

/// <summary>
/// Persists the selected theme profile between launches.
/// </summary>
public sealed class ThemeSettingsStore
{
    private const string ThemeKey = "theme.settings.profile.v2";
    private static readonly Lazy<ThemeSettingsStore> lazy = new(() => new ThemeSettingsStore());
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    private readonly object persistenceSync = new();
    private CancellationTokenSource? pendingPersistence;
    private CancellationTokenSource? pendingStorageCleanup;
    private long persistenceVersion;
    private IDispatcherTimer? themeNotificationTimer;
    private ThemeProfile pendingNotification = ThemeProfile.Default;
    private bool notificationPending;

    /// <summary>
    /// Gets the application-wide theme settings store instance.
    /// </summary>
    public static ThemeSettingsStore Shared => lazy.Value;

    /// <summary>
    /// Gets or sets the current theme.
    /// </summary>
    public ThemeProfile CurrentTheme { get; private set; }

    /// <summary>
    /// Playback requested by the user in this app session; not persisted across launches.
    /// </summary>
    public bool AudioPlaybackRequested { get; private set; }

    /// <summary>
    /// Stores whether background audio playback has been requested by the user.
    /// </summary>
    public void SetAudioPlaybackRequested(bool requested) => AudioPlaybackRequested = requested;

    /// <summary>
    /// Occurs when the persisted theme profile changes.
    /// </summary>
    public event EventHandler<ThemeProfile>? ThemeChanged;

    private ThemeSettingsStore()
    {
        CurrentTheme = Load();

        ScheduleStorageCleanup();
    }

    /// <summary>
    /// Normalizes and persists the supplied profile. Sources from inactive background modes are not retained.
    /// </summary>
    public void Save(ThemeProfile profile, bool restoreSourceForBackgroundSwitch = true)
    {
        CurrentTheme = PrepareProfile(profile, restoreSourceForBackgroundSwitch);

        SchedulePersistence(CurrentTheme);
        ScheduleThemeChanged();
        ScheduleStorageCleanup();
    }

    /// <summary>
    /// Updates the in-memory theme and notifies active pages without writing to persistent storage.
    /// Use this for high-frequency editor previews, followed by <see cref="CommitPreview"/>.
    /// </summary>
    public void Preview(ThemeProfile profile, bool restoreSourceForBackgroundSwitch = true)
    {
        CurrentTheme = PrepareProfile(profile, restoreSourceForBackgroundSwitch);

        ScheduleThemeChanged();
    }

    /// <summary>
    /// Persists the latest previewed profile without broadcasting a duplicate theme change.
    /// </summary>
    public void CommitPreview()
    {
        SchedulePersistence(CurrentTheme);
        ScheduleStorageCleanup();
    }

    private void ScheduleThemeChanged()
    {
        if (!MainThread.IsMainThread)
        {
            MainThread.BeginInvokeOnMainThread(ScheduleThemeChanged);

            return;
        }

        pendingNotification = CurrentTheme;
        notificationPending = true;

        themeNotificationTimer ??= Application.Current?.Dispatcher.CreateTimer();

        if (themeNotificationTimer is null)
        {
            notificationPending = false;

            ThemeChanged?.Invoke(this, pendingNotification);

            return;
        }

        themeNotificationTimer.Interval = TimeSpan.FromMilliseconds(24);
        themeNotificationTimer.IsRepeating = false;
        themeNotificationTimer.Tick -= OnThemeNotificationTick;
        themeNotificationTimer.Tick += OnThemeNotificationTick;

        if (!themeNotificationTimer.IsRunning) themeNotificationTimer.Start();
    }

    private void OnThemeNotificationTick(object? sender, EventArgs e)
    {
        themeNotificationTimer?.Stop();

        if (!notificationPending) return;

        notificationPending = false;

        ThemeChanged?.Invoke(this, pendingNotification);
    }

    private Task SchedulePersistence(ThemeProfile profile)
    {
        CancellationTokenSource request = new();
        CancellationTokenSource? previous;
        long version;

        lock (persistenceSync)
        {
            version = ++persistenceVersion;
            previous = pendingPersistence;
            pendingPersistence = request;
        }

        try 
        { 
            previous?.Cancel(); 
        }
        catch (ObjectDisposedException) { }

        return PersistLatestAsync(profile, request, version);
    }

    private void PersistImmediately(ThemeProfile profile)
    {
        string json = JsonSerializer.Serialize(profile, JsonOptions);
        CancellationTokenSource? previous = null;

        try
        {
            lock (persistenceSync)
            {
                ++persistenceVersion;
                previous = pendingPersistence;
                pendingPersistence = null;

                Preferences.Default.Set(ThemeKey, json);
            }
        }
        finally
        {
            try
            {
                previous?.Cancel();
            }
            catch (ObjectDisposedException) { }
        }
    }

    private async Task PersistLatestAsync(ThemeProfile profile, CancellationTokenSource request, long version)
    {
        CancellationToken token = request.Token;

        try
        {
            await Task.Delay(180, token).ConfigureAwait(false);

            string json = await Task.Run(() => JsonSerializer.Serialize(profile, JsonOptions), token).ConfigureAwait(false);

            token.ThrowIfCancellationRequested();

            lock (persistenceSync)
            {
                if (version != persistenceVersion || !ReferenceEquals(pendingPersistence, request)) return;

                Preferences.Default.Set(ThemeKey, json);
            }
        }
        catch (OperationCanceledException)
        {
            // A newer profile superseded this persistence request.
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Theme settings persistence: {exception.Message}");
        }
        finally
        {
            lock (persistenceSync)
            {
                if (ReferenceEquals(pendingPersistence, request)) pendingPersistence = null;
            }

            request.Dispose();
        }
    }

    private void ScheduleStorageCleanup()
    {
        CancellationTokenSource request = new();
        CancellationTokenSource? previous;

        lock (persistenceSync)
        {
            previous = pendingStorageCleanup;
            pendingStorageCleanup = request;
        }

        try
        {
            previous?.Cancel();
        }
        catch (ObjectDisposedException) { }

        _ = CleanupUnusedStorageAsync(request);
    }

    private async Task CleanupUnusedStorageAsync(CancellationTokenSource request)
    {
        CancellationToken token = request.Token;

        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(500), token).ConfigureAwait(false);

            ThemeStorageService storage = ThemeStorageService.Shared;

            const int maxAttempts = 16;

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                token.ThrowIfCancellationRequested();

                ThemeProfile snapshot = CurrentTheme;
                IReadOnlyList<string> unusedFiles = storage.GetUnreferencedFiles(GetReferencedMediaPaths(snapshot));

                if (unusedFiles.Count == 0) return;

                bool deletionPending = false;

                foreach (string path in unusedFiles)
                {
                    token.ThrowIfCancellationRequested();

                    if (IsMediaPathReferenced(CurrentTheme, path)) continue;
                    if (!storage.TryDeleteManagedFile(path)) deletionPending = true;
                }

                if (!deletionPending) return;

                await Task.Delay(TimeSpan.FromMilliseconds(250), token).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // A newer profile change will run cleanup against the latest set of references.
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Theme storage cleanup: {exception}");
        }
        finally
        {
            lock (persistenceSync)
            {
                if (ReferenceEquals(pendingStorageCleanup, request)) pendingStorageCleanup = null;
            }

            request.Dispose();
        }
    }

    private static IEnumerable<string?> GetReferencedMediaPaths(ThemeProfile profile)
    {
        yield return profile.Source;

        ThemeBackgroundSources sources = profile.BackgroundSources ?? new ThemeBackgroundSources();

        yield return sources.Image;
        yield return sources.Video;
        yield return sources.YouTube;
        yield return sources.Audio;
        yield return sources.WallpaperEngine;
    }

    private static bool IsMediaPathReferenced(ThemeProfile profile, string candidate)
    {
        string fullCandidate;

        try
        {
            fullCandidate = Path.GetFullPath(candidate);
        }
        catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException)
        {
            return false;
        }

        foreach (string? source in GetReferencedMediaPaths(profile))
        {
            if (string.IsNullOrWhiteSpace(source)) continue;

            try
            {
                if (StringComparer.OrdinalIgnoreCase.Equals(Path.GetFullPath(source), fullCandidate)) return true;
            }
            catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException)
            {
                // URI sources and malformed paths are not local files in theme storage.
            }
        }

        return false;
    }

    /// <summary>
    /// Rewrites every persisted media path that was moved to a different storage root.
    /// Changes are persisted before the caller removes the previous directory.
    /// </summary>
    public Task RemapStoragePathsAsync(IReadOnlyDictionary<string, string> movedFiles)
    {
        ArgumentNullException.ThrowIfNull(movedFiles);

        if (movedFiles.Count == 0) return Task.CompletedTask;

        string? Remap(string? source)
        {
            if (string.IsNullOrWhiteSpace(source)) return source;

            try
            {
                return movedFiles.TryGetValue(Path.GetFullPath(source), out string? movedPath) ? movedPath : source;
            }
            catch (Exception exception) when (exception is ArgumentException or IOException or NotSupportedException)
            {
                return source;
            }
        }

        ThemeProfile current = CurrentTheme;
        ThemeBackgroundSources sources = current.BackgroundSources ?? new ThemeBackgroundSources();

        ThemeProfile updated = current with
        {
            Source = Remap(current.Source),
            BackgroundSources = sources with
            {
                Image = Remap(sources.Image),
                Video = Remap(sources.Video),
                YouTube = Remap(sources.YouTube),
                Audio = Remap(sources.Audio),
                WallpaperEngine = Remap(sources.WallpaperEngine)
            }
        };

        CurrentTheme = PrepareProfile(updated, restoreSourceForBackgroundSwitch: false);

        PersistImmediately(CurrentTheme);
        ScheduleThemeChanged();
        ScheduleStorageCleanup();

        return Task.CompletedTask;
    }

    private ThemeProfile PrepareProfile(ThemeProfile profile, bool restoreSourceForBackgroundSwitch)
    {
        ThemeProfile previous = CurrentTheme;
        ThemeProfile next = profile ?? ThemeProfile.Default;
        bool backgroundKindChanged = previous.BackgroundKind != next.BackgroundKind;

        if (previous.BackgroundKind is ThemeBackgroundKind.Video or ThemeBackgroundKind.YouTube) next = next with { LastVideoKind = previous.BackgroundKind };
        if (next.BackgroundKind is ThemeBackgroundKind.Video or ThemeBackgroundKind.YouTube) next = next with { LastVideoKind = next.BackgroundKind };
        if (next.BackgroundKind is not (ThemeBackgroundKind.Image
            or ThemeBackgroundKind.Video
            or ThemeBackgroundKind.YouTube
            or ThemeBackgroundKind.Audio
            or ThemeBackgroundKind.WallpaperEngine)) next = next with { Source = null };

        ThemeBackgroundSources sources = 
            backgroundKindChanged ? new () : next.BackgroundSources ?? previous.BackgroundSources ?? new ();

        if (!backgroundKindChanged && restoreSourceForBackgroundSwitch) sources = sources.Set(previous.BackgroundKind, previous.Source);

        sources = sources.Set(next.BackgroundKind, next.Source);

        return (next with { BackgroundSources = sources }).Normalize();
    }

    /// <summary>
    /// Subscribes <paramref name="handler"/> to <see cref="ThemeChanged"/> without keeping <paramref name="owner"/> alive.
    /// The store is a process-wide singleton, so a plain <c>+=</c> from a page would keep every page ever created
    /// (with its media players, web views and visual tree) reachable forever and re-apply the theme to all of them.
    /// Pass a <c>static</c> lambda as the handler so that it does not capture the owner.
    /// </summary>
    public void SubscribeWeak<TOwner>(TOwner owner, Action<TOwner, ThemeProfile> handler) where TOwner : class
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(handler);

        WeakReference<TOwner> reference = new(owner);
        EventHandler<ThemeProfile>? forwarder = null;

        forwarder = (_, profile) =>
        {
            if (reference.TryGetTarget(out TOwner? target)) handler(target, profile);
            else ThemeChanged -= forwarder;
        };

        ThemeChanged += forwarder;
    }

    private static ThemeProfile Load()
    {
        try
        {
            string? json = Preferences.Default.Get<string?>(ThemeKey, null);

            ThemeProfile profile = string.IsNullOrWhiteSpace(json)
                ? ThemeProfile.Default
                : (JsonSerializer.Deserialize<ThemeProfile>(json, JsonOptions) ?? ThemeProfile.Default).Normalize();

            try
            {
                ThemeStorageService.Shared.RegisterManagedFiles(GetReferencedMediaPaths(profile));
            }
            catch (Exception storageException)
            {
                Debug.WriteLine($"Theme storage profile migration: {storageException.Message}");
            }

            ThemeBackgroundSources sources = new();
            string? activeSource = profile.BackgroundKind is ThemeBackgroundKind.Image
                or ThemeBackgroundKind.Video
                or ThemeBackgroundKind.YouTube
                or ThemeBackgroundKind.Audio
                or ThemeBackgroundKind.WallpaperEngine ? profile.Source ?? profile.BackgroundSources.Get(profile.BackgroundKind) : null;

            if (!string.IsNullOrWhiteSpace(activeSource)) sources = sources.Set(profile.BackgroundKind, activeSource);

            return (profile with
            {
                Source = activeSource,
                BackgroundSources = sources
            }).Normalize();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Theme settings load: {exception.Message}");

            return ThemeProfile.Default;
        }
    }
}
