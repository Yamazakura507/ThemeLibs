using Theme.Maui.Controls;
using Theme.Maui.Services;
using ThemeCoreLib.Models;

namespace Theme.Maui.Pages.Settings;

/// <summary>
/// Theme-aware interface and typography settings.
/// </summary>
public sealed partial class InterfaceSettingsPage : ThemePage
{
    /// <summary>
    /// Disables the detached theme shell because the parent settings page owns theme application.
    /// </summary>
    protected override bool SuppressThemeMedia => true;

    /// <summary>
    /// Prevents the detached shell from creating a second background audio player.
    /// </summary>
    protected override bool SuppressBackgroundAudioPlayback => true;

    private bool loading = true;
    private IDispatcherTimer? textSaveTimer;

    /// <summary>
    /// Creates the interface and text settings page.
    /// </summary>
    public InterfaceSettingsPage()
    {
        LoadSavedTheme();

        InitializeComponent();

        ConfigureNavigationIcons();
        SelectTab(effects: true);
        LoadValues();
    }

    /// <summary>
    /// Reloads the page controls from the current persisted theme settings.
    /// </summary>
    public void RefreshFromStore()
    {
        LoadSavedTheme();
        LoadValues();
    }

    private void ConfigureNavigationIcons()
    {
        EffectsTabContent.Children.Insert(0, new SettingsIconView("effects"));
        TextTabContent.Children.Insert(0, new SettingsIconView("text"));
        EffectsTabButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() => SelectTab(effects: true))
        });
        TextTabButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() => SelectTab(effects: false))
        });
    }

    private void SelectTab(bool effects)
    {
        EffectsTab.IsVisible = effects;
        TextTab.IsVisible = !effects;

        SettingsVisuals.ApplySurface(EffectsTabButton, selected: effects);
        SettingsVisuals.ApplySurface(TextTabButton, selected: !effects);

        EffectsTabText.FontAttributes = effects ? FontAttributes.Bold : FontAttributes.None;
        TextTabText.FontAttributes = effects ? FontAttributes.None : FontAttributes.Bold;

        EffectsTabText.SetDynamicResource(Label.TextColorProperty, effects ? "Theme.Colors.Accent" : "Theme.Colors.Text");
        TextTabText.SetDynamicResource(Label.TextColorProperty, effects ? "Theme.Colors.Text" : "Theme.Colors.Accent");
    }

    private void OnInterfaceToggleChanged(object? sender, bool isChecked)
    {
        UpdateEffectSliderVisibility();
        Apply();
    }

    private void OnInterfaceSliderChanged(object? sender, ValueChangedEventArgs e) => Apply();

    private void UpdateEffectSliderVisibility()
    {
        CandyStrengthCard.IsVisible = CandyCard.IsChecked;
        GlassOpacityCard.IsVisible = GlassCard.IsChecked;
        DepthStrengthCard.IsVisible = DepthCard.IsChecked;
    }

    private void OnTextToggleChanged(object? sender, bool isChecked) => OnTextChanged();

    private void OnTextSliderChanged(object? sender, ValueChangedEventArgs e)
    {
        if (loading) return;

        UpdateTextPreview();
        ScheduleTextSave();
    }

    private void OnFontFamilyChanged(object? sender, EventArgs e) => OnTextChanged();

    private void ScheduleTextSave()
    {
        textSaveTimer ??= Dispatcher.CreateTimer();

        textSaveTimer.Stop();

        textSaveTimer.Interval = TimeSpan.FromMilliseconds(180);
        textSaveTimer.IsRepeating = false;
        textSaveTimer.Tick -= OnTextSaveTimerTick;
        textSaveTimer.Tick += OnTextSaveTimerTick;

        textSaveTimer.Start();
    }

    private void OnTextSaveTimerTick(object? sender, EventArgs e)
    {
        textSaveTimer?.Stop();
        SaveText();
    }

    private void OnTextChanged()
    {
        if (loading) return;

        UpdateTextPreview();
        SaveText();
    }

    private void LoadValues()
    {
        loading = true;
        ThemeInterfaceSettings interfaceSettings = Theme.Interface.Normalize();
        CandyCard.IsChecked = interfaceSettings.CandyEnabled;
        GlassCard.IsChecked = interfaceSettings.GlassEnabled;
        DepthCard.IsChecked = interfaceSettings.DepthEnabled;

        UpdateEffectSliderVisibility();

        CandyStrengthCard.Value = interfaceSettings.CandyStrength;
        GlassOpacityCard.Value = interfaceSettings.GlassOpacity;
        DepthStrengthCard.Value = interfaceSettings.DepthStrength;
        CornerRadiusCard.Value = interfaceSettings.CornerRadius;
        ThemeTextSettings textSettings = Theme.Text.Normalize();
        TextSizeSlider.Value = textSettings.FontSize;
        FontFamilyPicker.SelectedIndex = textSettings.FontFamily switch
        {
            "Serif" => 1,
            "Monospace" => 2,
            _ => 0
        };
        BoldCheck.IsChecked = textSettings.IsBold;
        ItalicCheck.IsChecked = textSettings.IsItalic;
        UnderlineCheck.IsChecked = textSettings.IsUnderlined;
        StrikeCheck.IsChecked = textSettings.IsStrikethrough;

        UpdateTextPreview();

        loading = false;
    }

    private void UpdateTextPreview()
    {
        if (PreviewLabel is null) return;

        ThemeTextSettingsApplier.ApplyToLabel(
            PreviewLabel,
            new ThemeTextSettings
            {
                FontSize = Math.Clamp(TextSizeSlider.Value, 12d, 20d),
                FontFamily = FontFamilyPicker.SelectedIndex switch
                {
                    1 => "Serif",
                    2 => "Monospace",
                    _ => "System"
                },
                IsBold = BoldCheck.IsChecked,
                IsItalic = ItalicCheck.IsChecked,
                IsUnderlined = UnderlineCheck.IsChecked,
                IsStrikethrough = StrikeCheck.IsChecked
            });
    }

    private void SaveText()
    {
        if (loading) return;

        textSaveTimer?.Stop();

        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;
        string fontFamily = FontFamilyPicker.SelectedIndex switch
        {
            1 => "Serif",
            2 => "Monospace",
            _ => "System"
        };
        ThemeTextSettings settings = current.Text with
        {
            FontSize = Math.Clamp(TextSizeSlider.Value, 12d, 20d),
            FontFamily = fontFamily,
            IsBold = BoldCheck.IsChecked,
            IsItalic = ItalicCheck.IsChecked,
            IsUnderlined = UnderlineCheck.IsChecked,
            IsStrikethrough = StrikeCheck.IsChecked
        };

        ThemeSettingsStore.Shared.Save(current with { Text = settings });
    }

    private void Apply()
    {
        if (loading) return;

        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;
        ThemeInterfaceSettings settings = current.Interface with
        {
            CandyEnabled = CandyCard.IsChecked,
            GlassEnabled = GlassCard.IsChecked,
            DepthEnabled = DepthCard.IsChecked,
            CandyStrength = (float)CandyStrengthCard.Value,
            GlassOpacity = (float)GlassOpacityCard.Value,
            DepthStrength = (float)DepthStrengthCard.Value,
            CornerRadius = (float)CornerRadiusCard.Value
        };

        ThemeSettingsStore.Shared.Save(current with { Interface = settings });

        Theme = ThemeSettingsStore.Shared.CurrentTheme;
        StatusLabel.Text = "Настройки интерфейса применены.";
    }
}
