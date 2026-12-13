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

    private ThemeSettingsStore() => CurrentTheme = Load();

    /// <summary>
    /// Normalizes and persists the supplied theme profile, optionally restoring the source associated with its background kind.
    /// </summary>
    public void Save(ThemeProfile profile, bool restoreSourceForBackgroundSwitch = true)
    {
        CurrentTheme = PrepareProfile(profile, restoreSourceForBackgroundSwitch);

        SchedulePersistence(CurrentTheme);
        ScheduleThemeChanged();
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
    public void CommitPreview() => SchedulePersistence(CurrentTheme);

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

    private void SchedulePersistence(ThemeProfile profile)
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

        _ = PersistLatestAsync(profile, request, version);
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
            }

            Preferences.Default.Set(ThemeKey, json);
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

    private ThemeProfile PrepareProfile(ThemeProfile profile, bool restoreSourceForBackgroundSwitch)
    {
        ThemeProfile previous = CurrentTheme;
        ThemeProfile next = profile ?? ThemeProfile.Default;

        if (previous.BackgroundKind is ThemeBackgroundKind.Video or ThemeBackgroundKind.YouTube)
            next = next with { LastVideoKind = previous.BackgroundKind };

        if (next.BackgroundKind is ThemeBackgroundKind.Video or ThemeBackgroundKind.YouTube)
            next = next with { LastVideoKind = next.BackgroundKind };

        ThemeBackgroundSources sources = next.BackgroundSources ?? previous.BackgroundSources ?? new ThemeBackgroundSources();

        if (restoreSourceForBackgroundSwitch) sources = sources.Set(previous.BackgroundKind, previous.Source);
        if (restoreSourceForBackgroundSwitch
            && previous.BackgroundKind != next.BackgroundKind
            && string.Equals(next.Source, previous.Source, StringComparison.Ordinal))
        {
            next = next with { Source = sources.Get(next.BackgroundKind) };
        }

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

            return string.IsNullOrWhiteSpace(json)
                ? ThemeProfile.Default
                : (JsonSerializer.Deserialize<ThemeProfile>(json, JsonOptions) ?? ThemeProfile.Default).Normalize();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Theme settings load: {exception.Message}");

            return ThemeProfile.Default;
        }
    }
}
