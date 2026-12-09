using Theme.Controls.Maui;
using Theme.Controls.Maui.Enums;
using Theme.Maui.Controls;
using Theme.Maui.Services;
using ThemeCoreLib.Models;

namespace Theme.Maui.Pages.Settings;

/// <summary>
/// Theme-aware interface and typography settings. The layout lives in <c>InterfaceSettingsPage.xaml</c>;
/// this class only loads the profile into the controls and saves changes back.
/// </summary>
public sealed partial class InterfaceSettingsPage : ThemePage
{
    /// <summary>
    /// Stays true until the first LoadValues() has finished, so that handlers fired while XAML is still being
    /// built (and before the controls they touch exist) do nothing and never save a half-initialised profile.
    /// </summary>
    private bool loading = true;

    public InterfaceSettingsPage()
    {
        LoadSavedTheme();

        InitializeComponent();

        SelectTab(effects: true);
        LoadValues();
    }

    public void RefreshFromStore()
    {
        LoadSavedTheme();
        LoadValues();
    }

    private IEnumerable<ThemeCheckBox> CheckBoxes => [BoldCheck, ItalicCheck, UnderlineCheck, StrikeCheck, ShakeCheck];

    private void SelectTab(bool effects)
    {
        EffectsTab.IsVisible = effects;
        TextTab.IsVisible = !effects;

        EffectsTabButton.Opacity = effects ? 1 : 0.65;
        EffectsTabButton.FontAttributes = effects ? FontAttributes.Bold : FontAttributes.None;
        TextTabButton.Opacity = effects ? 0.65 : 1;
        TextTabButton.FontAttributes = effects ? FontAttributes.None : FontAttributes.Bold;
    }

    private void OnEffectsTabClicked(object? sender, EventArgs e) => SelectTab(effects: true);

    private void OnTextTabClicked(object? sender, EventArgs e) => SelectTab(effects: false);

    private void OnControlVariantChanged(object? sender, EventArgs e)
    {
        if (loading) return;

        ApplyVariant();
        Apply();
    }

    private void OnInterfaceToggleChanged(object? sender, bool isChecked) => Apply();

    private void OnInterfaceSliderChanged(object? sender, ValueChangedEventArgs e) => Apply();

    private void OnTextToggleChanged(object? sender, bool isChecked) => OnTextChanged();

    private void OnTextSliderChanged(object? sender, ValueChangedEventArgs e) => OnTextChanged();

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
        CandyStrengthCard.Value = interfaceSettings.CandyStrength;
        GlassOpacityCard.Value = interfaceSettings.GlassOpacity;
        DepthStrengthCard.Value = interfaceSettings.DepthStrength;
        CornerRadiusCard.Value = interfaceSettings.CornerRadius;
        ControlVariantPicker.SelectedIndex = interfaceSettings.ControlVariant;

        ApplyVariant();

        ThemeTextSettings textSettings = Theme.Text.Normalize();

        TextSizeSlider.Value = textSettings.FontSize;
        BoldCheck.IsChecked = textSettings.IsBold;
        ItalicCheck.IsChecked = textSettings.IsItalic;
        UnderlineCheck.IsChecked = textSettings.IsUnderlined;
        StrikeCheck.IsChecked = textSettings.IsStrikethrough;
        ShakeCheck.IsChecked = textSettings.ShakeEnabled;
        ShakeIntensitySlider.Value = textSettings.ShakeIntensity;

        UpdateTextPreview();

        loading = false;
    }

    private void ApplyVariant()
    {
        ThemeControlVariant variant = (ThemeControlVariant)Math.Clamp(ControlVariantPicker.SelectedIndex < 0 ? 1 : ControlVariantPicker.SelectedIndex, 0, 3);

        foreach (SettingsToggleCard card in new[] { CandyCard, GlassCard, DepthCard }) card.Variant = variant;
        foreach (SettingsSliderCard card in new[] { CandyStrengthCard, GlassOpacityCard, DepthStrengthCard, CornerRadiusCard }) card.Variant = variant;
        foreach (ThemeCheckBox check in CheckBoxes) check.Variant = variant;

        TextSizeSlider.Variant = variant;
        ShakeIntensitySlider.Variant = variant;
    }

    private void UpdateTextPreview()
    {
        if (PreviewLabel is null) return;

        PreviewLabel.FontSize = TextSizeSlider.Value;
        PreviewLabel.FontAttributes = (BoldCheck.IsChecked ? FontAttributes.Bold : FontAttributes.None) | (ItalicCheck.IsChecked ? FontAttributes.Italic : FontAttributes.None);
        PreviewLabel.TextDecorations = (UnderlineCheck.IsChecked ? TextDecorations.Underline : TextDecorations.None) | (StrikeCheck.IsChecked ? TextDecorations.Strikethrough : TextDecorations.None);

        this.AbortAnimation("TextPreviewShake");

        PreviewLabel.TranslationX = 0;

        if (ShakeCheck.IsChecked)
        {
            Animation animation = new(v => PreviewLabel.TranslationX = Math.Sin(v * Math.PI * 8) * ShakeIntensitySlider.Value * 4, 0, 1);

            animation.Commit(this, "TextPreviewShake", 16, 650, Easing.Linear, repeat: () => ShakeCheck.IsChecked);
        }
    }

    private void SaveText()
    {
        if (loading) return;

        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;
        ThemeTextSettings settings = current.Text with
        {
            FontSize = TextSizeSlider.Value,
            IsBold = BoldCheck.IsChecked,
            IsItalic = ItalicCheck.IsChecked,
            IsUnderlined = UnderlineCheck.IsChecked,
            IsStrikethrough = StrikeCheck.IsChecked,
            ShakeEnabled = ShakeCheck.IsChecked,
            ShakeIntensity = (float)ShakeIntensitySlider.Value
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
            CornerRadius = (float)CornerRadiusCard.Value,
            ControlVariant = Math.Clamp(ControlVariantPicker.SelectedIndex, 0, 3)
        };

        ThemeSettingsStore.Shared.Save(current with { Interface = settings });

        Theme = ThemeSettingsStore.Shared.CurrentTheme;
        StatusLabel.Text = "Настройки интерфейса применены.";
    }
}
