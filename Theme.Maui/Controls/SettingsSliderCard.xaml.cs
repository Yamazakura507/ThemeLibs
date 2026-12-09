using Theme.Controls.Maui;
using Theme.Controls.Maui.Enums;

namespace Theme.Maui.Controls;

/// <summary>
/// A card with a title, a range hint and a <see cref="ThemeSlider"/>. The layout lives in <c>SettingsSliderCard.xaml</c>.
/// </summary>
public partial class SettingsSliderCard : Border
{
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(SettingsSliderCard), string.Empty,
        propertyChanged: static (bindable, _, value) =>
        {
            SettingsSliderCard card = (SettingsSliderCard)bindable;

            card.TitleLabel.Text = (string)value;
            
            SemanticProperties.SetDescription(card.ValueSlider, (string)value);
        });

    /// <summary>
    /// Short description of the value range, for example <c>0–100 %</c>.
    /// </summary>
    public static readonly BindableProperty RangeHintProperty = BindableProperty.Create(
        nameof(RangeHint), typeof(string), typeof(SettingsSliderCard), string.Empty,
        propertyChanged: static (bindable, _, value) => ((SettingsSliderCard)bindable).HintLabel.Text = (string)value);

    public static readonly BindableProperty MinimumProperty = BindableProperty.Create(
        nameof(Minimum), typeof(double), typeof(SettingsSliderCard), 0d,
        propertyChanged: static (bindable, _, _) => ((SettingsSliderCard)bindable).ApplyRange());

    public static readonly BindableProperty MaximumProperty = BindableProperty.Create(
        nameof(Maximum), typeof(double), typeof(SettingsSliderCard), 1d,
        propertyChanged: static (bindable, _, _) => ((SettingsSliderCard)bindable).ApplyRange());

    public static readonly BindableProperty ValueProperty = BindableProperty.Create(
        nameof(Value), typeof(double), typeof(SettingsSliderCard), 0d, BindingMode.TwoWay,
        propertyChanged: static (bindable, _, value) => ((SettingsSliderCard)bindable).ValueSlider.Value = (double)value);

    public static readonly BindableProperty VariantProperty = BindableProperty.Create(
        nameof(Variant), typeof(ThemeControlVariant), typeof(SettingsSliderCard), ThemeControlVariant.Rounded,
        propertyChanged: static (bindable, _, value) => ((SettingsSliderCard)bindable).ValueSlider.Variant = (ThemeControlVariant)value);

    public SettingsSliderCard()
    {
        InitializeComponent();

        ApplyRange();
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string RangeHint
    {
        get => (string)GetValue(RangeHintProperty);
        set => SetValue(RangeHintProperty, value);
    }

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public ThemeControlVariant Variant
    {
        get => (ThemeControlVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>
    /// Raised whenever <see cref="Value"/> changes, whether by the user or from code.
    /// </summary>
    public event EventHandler<ValueChangedEventArgs>? ValueChanged;

    private void ApplyRange()
    {
        if (ValueSlider is null) return;

        ValueSlider.Minimum = Minimum;
        ValueSlider.Maximum = Maximum;
        ValueSlider.Value = Value;
    }

    private void OnSliderValueChanged(object? sender, ValueChangedEventArgs e)
    {
        if (Math.Abs(Value - e.NewValue) > 1e-9) Value = e.NewValue;

        ValueChanged?.Invoke(this, e);
    }
}
