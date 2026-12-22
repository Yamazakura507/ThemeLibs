using System.ComponentModel;
using ColorAnalysisLib.Models;
using ThemeCoreLib.Models;
using ThemeAudio.Maui.Models;
using Theme.Maui.Controls;
using Theme.Maui.Services;

namespace Theme.Maui.Pages;

/// <summary>
/// Base page with the shared themed backdrop, header, media layer and styled content host.
/// </summary>
[ContentProperty(nameof(Body))]
public partial class ThemePage : ContentPage
{
    private readonly ThemePageShell themedShell;
    private bool isPageAppearing;

    /// <summary>
    /// Indicates whether this page should skip initialization of its background media layer.
    /// </summary>
    protected virtual bool SuppressThemeMedia => false;

    /// <summary>
    /// Indicates whether the background audio player should remain disabled.
    /// </summary>
    protected virtual bool SuppressBackgroundAudioPlayback => false;

    /// <summary>
    /// Identifies the bindable property associated with Theme.
    /// </summary>
    public static readonly BindableProperty ThemeProperty = BindableProperty.Create(
        nameof(Theme), typeof(ThemeProfile), typeof(ThemePage), ThemeProfile.Default,
        propertyChanged: OnThemeChanged);

    /// <summary>
    /// Identifies the bindable property associated with ShowHeader.
    /// </summary>
    public static readonly BindableProperty ShowHeaderProperty = BindableProperty.Create(
        nameof(ShowHeader), typeof(bool), typeof(ThemePage), true,
        propertyChanged: OnShowHeaderChanged);

    /// <summary>
    /// Gets or sets whether the shared page header and its audio player are visible.
    /// </summary>
    public bool ShowHeader
    {
        get => (bool)GetValue(ShowHeaderProperty);
        set => SetValue(ShowHeaderProperty, value);
    }

    /// <summary>
    /// Gets or sets the theme profile applied to this page's background and media layer.
    /// </summary>
    public ThemeProfile Theme
    {
        get => (ThemeProfile)GetValue(ThemeProperty);
        set => SetValue(ThemeProperty, value);
    }

    /// <summary>
    /// Gets or sets the content displayed above the shared themed background.
    /// </summary>
    public View? Body
    {
        get => themedShell.Body;
        set => themedShell.Body = value;
    }

    /// <summary>
    /// Initializes the shared themed shell, restores the current profile, and subscribes to theme changes.
    /// </summary>
    public ThemePage()
    {
        InitializeComponent();

        themedShell = new ThemePageShell
        {
            SuppressBackgroundAudioPlayback = SuppressBackgroundAudioPlayback
        };

        Theme = SuppressThemeMedia ? ThemeProfile.Default : ThemeSettingsStore.Shared.CurrentTheme;

        ThemeSettingsStore.Shared.SubscribeWeak(this, static (page, profile) => page.OnSharedThemeChanged(null, profile));
        Shell.SetNavBarIsVisible(this, false);

        base.Content = themedShell;
        PropertyChanged += OnPagePropertyChanged;

        themedShell.SetPageTitle(Title);

        if (SuppressThemeMedia) themedShell.UseExternalBackground();
    }

    /// <summary>
    /// Refreshes the page state and synchronizes it with the current application settings when the page becomes visible.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();

        isPageAppearing = true;
        ThemeProfile saved = ThemeSettingsStore.Shared.CurrentTheme;
        bool profileChanged = Theme != saved;

        if (SuppressThemeMedia)
        {
            themedShell.UseExternalBackground();
        }
        else if (profileChanged)
        {
            Theme = saved;
        }
        else
        {
            _ = themedShell.ApplyThemeAsync(Theme);
        }

        themedShell.SetHeaderVisible(ShowHeader);

        ThemeTextSettingsApplier.ApplyToTree(this, saved.Text);

        if (!SuppressThemeMedia) themedShell.ResumeAudioIfRequested();
    }

    /// <summary>
    /// Stops applying background resources to a page after it leaves the visible navigation stack.
    /// </summary>
    protected override void OnDisappearing()
    {
        isPageAppearing = false;

        base.OnDisappearing();
    }

    private static void OnThemeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ThemePage page = (ThemePage)bindable;

        if (page.SuppressThemeMedia)
        {
            page.themedShell.UseExternalBackground();
        }
        else if (page.isPageAppearing && newValue is ThemeProfile profile)
        {
            _ = page.themedShell.ApplyThemeAsync(profile);
        }
    }

    private static void OnShowHeaderChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ThemePage page = (ThemePage)bindable;

        page.themedShell.SetHeaderVisible((bool)newValue);
    }

    private void OnSharedThemeChanged(object? sender, ThemeProfile profile)
    {
        void ApplyProfile()
        {
            if (Theme != profile) Theme = profile;
        }

        if (MainThread.IsMainThread) ApplyProfile();
        else MainThread.BeginInvokeOnMainThread(ApplyProfile);
    }

    private void OnPagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == TitleProperty.PropertyName) themedShell.SetPageTitle(Title);
    }

    /// <summary>
    /// Publishes the current track, spectrum, playback position, and playback state to the audio player.
    /// </summary>
    public void SetAudioVisualization(AudioTrackMetadata? track, AudioSpectrumTrack? spectrum, TimeSpan position, bool isPlaying) =>
        themedShell.SetAudioVisualization(track, spectrum, position, isPlaying);

    /// <summary>
    /// Places the supplied application-owned backdrop directly behind this page's content.
    /// </summary>
    public void SetExternalBackground(View? background)
    {
        themedShell.SetExternalBackground(background);
        BackgroundColor = Colors.Transparent;

        if (background is null && isPageAppearing && !SuppressThemeMedia)
            _ = themedShell.ApplyThemeAsync(Theme);
    }

    /// <summary>
    /// Applies the supplied theme profile to the page background and media layer.
    /// </summary>
    public Task ApplyThemeAsync(CancellationToken cancellationToken = default) => themedShell.ApplyThemeAsync(Theme, cancellationToken);

    /// <summary>
    /// Persists the supplied theme profile and updates the page with the normalized stored profile.
    /// </summary>
    protected void SaveTheme(ThemeProfile profile)
    {
        ThemeSettingsStore.Shared.Save(profile);

        Theme = ThemeSettingsStore.Shared.CurrentTheme;
    }

    /// <summary>
    /// Navigates back to the previous Shell route when a Shell is available.
    /// </summary>
    protected async Task GoBackAsync()
    {
        if (Shell.Current is not null) await Shell.Current.GoToAsync("..");
    }

    /// <summary>
    /// Loads the current persisted theme profile into this page.
    /// </summary>
    protected void LoadSavedTheme() => Theme = ThemeSettingsStore.Shared.CurrentTheme;
}
