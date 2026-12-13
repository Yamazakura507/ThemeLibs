using Theme.Controls.Maui;
using Theme.Controls.Maui.Enums;

namespace Theme.Maui.Controls;

/// <summary>
/// Presents a themed slider with a title and optional range hint; its visual tree and property bindings are defined in XAML.
/// </summary>
public partial class SettingsSliderCard : Border
{
    /// <summary>
    /// Identifies the bindable property associated with Title.
    /// </summary>
    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(SettingsSliderCard), string.Empty);

    /// <summary>
    /// Short description of the value range, for example <c>0–100 %</c>.
    /// </summary>
    public static readonly BindableProperty RangeHintProperty =
        BindableProperty.Create(nameof(RangeHint), typeof(string), typeof(SettingsSliderCard), string.Empty);

    /// <summary>
    /// Identifies the bindable property associated with Minimum.
    /// </summary>
    public static readonly BindableProperty MinimumProperty =
        BindableProperty.Create(nameof(Minimum), typeof(double), typeof(SettingsSliderCard), 0d);

    /// <summary>
    /// Identifies the bindable property associated with Maximum.
    /// </summary>
    public static readonly BindableProperty MaximumProperty =
        BindableProperty.Create(nameof(Maximum), typeof(double), typeof(SettingsSliderCard), 1d);

    /// <summary>
    /// Identifies the bindable property associated with Value.
    /// </summary>
    public static readonly BindableProperty ValueProperty =
        BindableProperty.Create(nameof(Value), typeof(double), typeof(SettingsSliderCard), 0d, BindingMode.TwoWay);

    /// <summary>
    /// Identifies the bindable property associated with Variant.
    /// </summary>
    public static readonly BindableProperty VariantProperty =
        BindableProperty.Create(nameof(Variant), typeof(ThemeControlVariant), typeof(SettingsSliderCard), ThemeControlVariant.Rounded);

    /// <summary>
    /// Initializes the slider card and its XAML bindings.
    /// </summary>
    public SettingsSliderCard()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Gets or sets the title displayed above the slider.
    /// </summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// Gets or sets the short description of the selectable range.
    /// </summary>
    public string RangeHint
    {
        get => (string)GetValue(RangeHintProperty);
        set => SetValue(RangeHintProperty, value);
    }

    /// <summary>
    /// Gets or sets the lower bound of the selectable slider range.
    /// </summary>
    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>
    /// Gets or sets the upper bound of the selectable slider range.
    /// </summary>
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>
    /// Gets or sets the selected slider value.
    /// </summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// Gets or sets the visual style applied to the embedded slider.
    /// </summary>
    public ThemeControlVariant Variant
    {
        get => (ThemeControlVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>
    /// Raised whenever <see cref="Value"/> changes, whether by the user or from code.
    /// </summary>
    public event EventHandler<ValueChangedEventArgs>? ValueChanged;

    private void OnSliderValueChanged(object? sender, ValueChangedEventArgs e)
    {
        if (Math.Abs(Value - e.NewValue) > 1e-9) Value = e.NewValue;

        ValueChanged?.Invoke(this, e);
    }
}
