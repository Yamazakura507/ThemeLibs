using Theme.Controls.Maui;
using Theme.Controls.Maui.Enums;

namespace Theme.Maui.Controls;

/// <summary>
/// A card with a title, a description and a <see cref="ThemeCheckBox"/>. The layout lives in <c>SettingsToggleCard.xaml</c>.
/// </summary>
public partial class SettingsToggleCard : Border
{
    /// <summary>
    /// Identifies the bindable property associated with Title.
    /// </summary>
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(SettingsToggleCard), string.Empty,
        propertyChanged: static (bindable, _, value) => ((SettingsToggleCard)bindable).TitleLabel.Text = (string)value);

    /// <summary>
    /// Identifies the bindable property associated with Description.
    /// </summary>
    public static readonly BindableProperty DescriptionProperty = BindableProperty.Create(
        nameof(Description), typeof(string), typeof(SettingsToggleCard), string.Empty,
        propertyChanged: static (bindable, _, value) => ((SettingsToggleCard)bindable).DescriptionLabel.Text = (string)value);

    /// <summary>
    /// Text next to the check box. It names the action ("Enable"), the card title already names the setting.
    /// </summary>
    public static readonly BindableProperty ToggleTextProperty = BindableProperty.Create(
        nameof(ToggleText), typeof(string), typeof(SettingsToggleCard), string.Empty,
        propertyChanged: static (bindable, _, value) => ((SettingsToggleCard)bindable).Toggle.Text = (string)value);

    /// <summary>
    /// Identifies the bindable property associated with IsChecked.
    /// </summary>
    public static readonly BindableProperty IsCheckedProperty = BindableProperty.Create(
        nameof(IsChecked), typeof(bool), typeof(SettingsToggleCard), false, BindingMode.TwoWay,
        propertyChanged: static (bindable, _, value) => ((SettingsToggleCard)bindable).Toggle.IsChecked = (bool)value);

    /// <summary>
    /// Identifies the bindable property associated with Variant.
    /// </summary>
    public static readonly BindableProperty VariantProperty = BindableProperty.Create(
        nameof(Variant), typeof(ThemeControlVariant), typeof(SettingsToggleCard), ThemeControlVariant.Rounded,
        propertyChanged: static (bindable, _, value) => ((SettingsToggleCard)bindable).Toggle.Variant = (ThemeControlVariant)value);

    /// <summary>
    /// Sets ings toggle card.
    /// </summary>
    public SettingsToggleCard()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Gets the title value.
    /// </summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// Gets the description value.
    /// </summary>
    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>
    /// Gets the toggle text value.
    /// </summary>
    public string ToggleText
    {
        get => (string)GetValue(ToggleTextProperty);
        set => SetValue(ToggleTextProperty, value);
    }

    /// <summary>
    /// Gets the is checked value.
    /// </summary>
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>
    /// Gets the variant value.
    /// </summary>
    public ThemeControlVariant Variant
    {
        get => (ThemeControlVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>
    /// Raised whenever <see cref="IsChecked"/> changes, whether by the user or from code.
    /// </summary>
    public event EventHandler<bool>? CheckedChanged;

    private void OnToggleChanged(object? sender, bool isChecked)
    {
        if (IsChecked != isChecked) IsChecked = isChecked;

        CheckedChanged?.Invoke(this, isChecked);
    }
}
