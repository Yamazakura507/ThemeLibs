using Theme.Controls.Maui;
using Theme.Controls.Maui.Enums;

namespace Theme.Maui.Controls;

/// <summary>
/// Presents a themed toggle with a title and explanatory text; its visual tree and property bindings are defined in XAML.
/// </summary>
public partial class SettingsToggleCard : Border
{
    /// <summary>
    /// Identifies the bindable property associated with Title.
    /// </summary>
    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(SettingsToggleCard), string.Empty);

    /// <summary>
    /// Identifies the bindable property associated with Description.
    /// </summary>
    public static readonly BindableProperty DescriptionProperty =
        BindableProperty.Create(nameof(Description), typeof(string), typeof(SettingsToggleCard), string.Empty);

    /// <summary>
    /// Text next to the check box. It names the action ("Enable"), the card title already names the setting.
    /// </summary>
    public static readonly BindableProperty ToggleTextProperty =
        BindableProperty.Create(nameof(ToggleText), typeof(string), typeof(SettingsToggleCard), string.Empty);

    /// <summary>
    /// Identifies the bindable property associated with IsChecked.
    /// </summary>
    public static readonly BindableProperty IsCheckedProperty =
        BindableProperty.Create(nameof(IsChecked), typeof(bool), typeof(SettingsToggleCard), false, BindingMode.TwoWay);

    /// <summary>
    /// Identifies the bindable property associated with Variant.
    /// </summary>
    public static readonly BindableProperty VariantProperty =
        BindableProperty.Create(nameof(Variant), typeof(ThemeControlVariant), typeof(SettingsToggleCard), ThemeControlVariant.Rounded);

    /// <summary>
    /// Initializes the settings toggle card and its XAML bindings.
    /// </summary>
    public SettingsToggleCard()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Gets or sets the title displayed at the top of the setting card.
    /// </summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// Gets or sets the explanatory text displayed below the title.
    /// </summary>
    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>
    /// Gets or sets the action label displayed next to the checkbox.
    /// </summary>
    public string ToggleText
    {
        get => (string)GetValue(ToggleTextProperty);
        set => SetValue(ToggleTextProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the setting is enabled.
    /// </summary>
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>
    /// Gets or sets the visual style applied to the embedded checkbox.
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
