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
public class ThemePage : ContentPage
{
    private readonly ThemePageShell themedShell;

    protected virtual bool SuppressBackgroundAudioPlayback => false;

    public static readonly BindableProperty ThemeProperty = BindableProperty.Create(
        nameof(Theme), typeof(ThemeProfile), typeof(ThemePage), ThemeProfile.Default,
        propertyChanged: OnThemeChanged);

    public static readonly BindableProperty ShowHeaderProperty = BindableProperty.Create(
        nameof(ShowHeader), typeof(bool), typeof(ThemePage), true,
        propertyChanged: OnShowHeaderChanged);

    public bool ShowHeader
    {
        get => (bool)GetValue(ShowHeaderProperty);
        set => SetValue(ShowHeaderProperty, value);
    }

    public ThemeProfile Theme
    {
        get => (ThemeProfile)GetValue(ThemeProperty);
        set => SetValue(ThemeProperty, value);
    }

    public View? Body
    {
        get => themedShell.Body;
        set => themedShell.Body = value;
    }

    public ThemePage()
    {
        themedShell = new ThemePageShell
        {
            SuppressBackgroundAudioPlayback = SuppressBackgroundAudioPlayback
        };

        Theme = ThemeSettingsStore.Shared.CurrentTheme;

        ThemeSettingsStore.Shared.SubscribeWeak(this, static (page, profile) => page.OnSharedThemeChanged(null, profile));
        Shell.SetNavBarIsVisible(this, false);

        base.Content = themedShell;
        PropertyChanged += OnPagePropertyChanged;

        themedShell.SetPageTitle(Title);
        _ = themedShell.ApplyThemeAsync(Theme);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        ThemeProfile saved = ThemeSettingsStore.Shared.CurrentTheme;

        if (Theme != saved) Theme = saved;

        themedShell.SetHeaderVisible(ShowHeader);
        themedShell.ResumeAudioIfRequested();
    }

    private static void OnThemeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ThemePage page = (ThemePage)bindable;

        if (newValue is ThemeProfile profile) _ = page.themedShell.ApplyThemeAsync(profile);
    }

    private static void OnShowHeaderChanged(BindableObject bindable, object oldValue, object newValue)
    {
        ThemePage page = (ThemePage)bindable;

        page.themedShell.SetHeaderVisible((bool)newValue);
    }

    private void OnSharedThemeChanged(object? sender, ThemeProfile profile)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            if (Theme != profile) Theme = profile;
        });
    }

    private void OnPagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == TitleProperty.PropertyName) themedShell.SetPageTitle(Title);
    }

    public void SetAudioVisualization(AudioTrackMetadata? track, AudioSpectrumTrack? spectrum, TimeSpan position, bool isPlaying) =>
        themedShell.SetAudioVisualization(track, spectrum, position, isPlaying);

    public Task ApplyThemeAsync(CancellationToken cancellationToken = default) => themedShell.ApplyThemeAsync(Theme, cancellationToken);

    protected void SaveTheme(ThemeProfile profile)
    {
        ThemeSettingsStore.Shared.Save(profile);

        Theme = ThemeSettingsStore.Shared.CurrentTheme;
    }

    protected async Task GoBackAsync()
    {
        if (Shell.Current is not null) await Shell.Current.GoToAsync("..");
    }

    protected void LoadSavedTheme() => Theme = ThemeSettingsStore.Shared.CurrentTheme;
}