using System.Globalization;

namespace Theme.Maui.Controls;

/// <summary>
/// A titled slider with a live value read-out. The layout lives in <c>SettingsSliderRow.xaml</c>;
/// this class only maps the bindable properties onto it and keeps the value text in sync.
/// </summary>
public partial class SettingsSliderRow : ContentView
{
    /// <summary>
    /// Identifies the bindable property associated with Title.
    /// </summary>
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(SettingsSliderRow), string.Empty,
        propertyChanged: static (bindable, _, value) => ((SettingsSliderRow)bindable).TitleLabel.Text = (string)value);

    /// <summary>
    /// Identifies the bindable property associated with Minimum.
    /// </summary>
    public static readonly BindableProperty MinimumProperty = BindableProperty.Create(
        nameof(Minimum), typeof(double), typeof(SettingsSliderRow), 0d,
        propertyChanged: static (bindable, _, _) => ((SettingsSliderRow)bindable).ApplyRange());

    /// <summary>
    /// Identifies the bindable property associated with Maximum.
    /// </summary>
    public static readonly BindableProperty MaximumProperty = BindableProperty.Create(
        nameof(Maximum), typeof(double), typeof(SettingsSliderRow), 1d,
        propertyChanged: static (bindable, _, _) => ((SettingsSliderRow)bindable).ApplyRange());

    /// <summary>
    /// Identifies the bindable property associated with Value.
    /// </summary>
    public static readonly BindableProperty ValueProperty = BindableProperty.Create(
        nameof(Value), typeof(double), typeof(SettingsSliderRow), 0d, BindingMode.TwoWay,
        propertyChanged: static (bindable, oldValue, newValue) => ((SettingsSliderRow)bindable).OnValueChanged((double)oldValue, (double)newValue));

    /// <summary>
    /// Standard .NET numeric format of the value read-out, for example <c>0.0</c> or <c>P0</c>.
    /// </summary>
    public static readonly BindableProperty ValueFormatProperty = BindableProperty.Create(
        nameof(ValueFormat), typeof(string), typeof(SettingsSliderRow), "0.0",
        propertyChanged: static (bindable, _, _) => ((SettingsSliderRow)bindable).UpdateValueText());

    /// <summary>
    /// Identifies the bindable property associated with ValueTextColor.
    /// </summary>
    public static readonly BindableProperty ValueTextColorProperty = BindableProperty.Create(
        nameof(ValueTextColor), typeof(Color), typeof(SettingsSliderRow), null,
        propertyChanged: static (bindable, _, value) =>
        {
            if (value is Color color) ((SettingsSliderRow)bindable).ValueLabel.TextColor = color;
        });

    private bool syncing;

    /// <summary>
    /// Sets ings slider row.
    /// </summary>
    public SettingsSliderRow()
    {
        InitializeComponent();

        ApplyRange();
        UpdateValueText();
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
    /// Gets the minimum value.
    /// </summary>
    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>
    /// Gets the maximum value.
    /// </summary>
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>
    /// Gets the value value.
    /// </summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// Gets the value format value.
    /// </summary>
    public string ValueFormat
    {
        get => (string)GetValue(ValueFormatProperty);
        set => SetValue(ValueFormatProperty, value);
    }

    /// <summary>
    /// Gets the value text color value.
    /// </summary>
    public Color? ValueTextColor
    {
        get => (Color?)GetValue(ValueTextColorProperty);
        set => SetValue(ValueTextColorProperty, value);
    }

    /// <summary>
    /// Raised whenever <see cref="Value"/> changes, whether by the user or from code.
    /// </summary>
    public event EventHandler<ValueChangedEventArgs>? ValueChanged;

    private void ApplyRange()
    {
        if (ValueSlider is null) return;

        double minimum = Minimum;
        double maximum = Math.Max(Maximum, minimum + 0.0001);

        syncing = true;

        try
        {
            if (minimum >= ValueSlider.Maximum)
            {
                ValueSlider.Maximum = maximum;
                ValueSlider.Minimum = minimum;
            }
            else
            {
                ValueSlider.Minimum = minimum;
                ValueSlider.Maximum = maximum;
            }
        }
        finally
        {
            syncing = false;
        }

        double clamped = Math.Clamp(Value, minimum, maximum);

        if (Math.Abs(clamped - Value) > 1e-9) Value = clamped;
        else SetSlider(clamped);
    }

    private void OnValueChanged(double oldValue, double newValue)
    {
        if (ValueSlider is not null && Math.Abs(ValueSlider.Value - newValue) > 1e-9)
            SetSlider(Math.Clamp(newValue, ValueSlider.Minimum, ValueSlider.Maximum));

        UpdateValueText();

        ValueChanged?.Invoke(this, new ValueChangedEventArgs(oldValue, newValue));
    }

    private void OnSliderValueChanged(object? sender, ValueChangedEventArgs e)
    {
        if (syncing) return;

        Value = e.NewValue;
    }

    private void SetSlider(double value)
    {
        if (ValueSlider is null || Math.Abs(ValueSlider.Value - value) <= 1e-9) return;

        syncing = true;

        try
        {
            ValueSlider.Value = value;
        }
        finally
        {
            syncing = false;
        }
    }

    private void UpdateValueText()
    {
        if (ValueLabel is null) return;

        ValueLabel.Text = ((float)Value).ToString(ValueFormat, CultureInfo.CurrentCulture);
    }
}
