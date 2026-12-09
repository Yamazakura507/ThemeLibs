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

    public static ThemeSettingsStore Shared => lazy.Value;

    public ThemeProfile CurrentTheme { get; private set; }

    /// <summary>
    /// Playback requested by the user in this app session; not persisted across launches.
    /// </summary>
    public bool AudioPlaybackRequested { get; private set; }

    public void SetAudioPlaybackRequested(bool requested) => AudioPlaybackRequested = requested;

    public event EventHandler<ThemeProfile>? ThemeChanged;

    private ThemeSettingsStore() => CurrentTheme = Load();

    public void Save(ThemeProfile profile, bool restoreSourceForBackgroundSwitch = true)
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
        CurrentTheme = (next with { BackgroundSources = sources }).Normalize();

        Preferences.Default.Set(ThemeKey, JsonSerializer.Serialize(CurrentTheme, JsonOptions));
        ThemeChanged?.Invoke(this, CurrentTheme);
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