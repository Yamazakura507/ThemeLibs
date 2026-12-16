using Theme.Controls.Maui;

namespace Theme.Maui.Controls;

/// <summary>
/// A reusable numeric slider with a title and a live formatted value readout.
/// </summary>
public sealed partial class SettingsValueSlider : ContentView
{
    /// <summary>
    /// Identifies the <see cref="Title"/> bindable property.
    /// </summary>
    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(SettingsValueSlider), string.Empty);

    /// <summary>
    /// Identifies the <see cref="Minimum"/> bindable property.
    /// </summary>
    public static readonly BindableProperty MinimumProperty =
        BindableProperty.Create(nameof(Minimum), typeof(double), typeof(SettingsValueSlider), 0d);

    /// <summary>
    /// Identifies the <see cref="Maximum"/> bindable property.
    /// </summary>
    public static readonly BindableProperty MaximumProperty =
        BindableProperty.Create(nameof(Maximum), typeof(double), typeof(SettingsValueSlider), 1d);

    /// <summary>
    /// Identifies the <see cref="Value"/> bindable property.
    /// </summary>
    public static readonly BindableProperty ValueProperty =
        BindableProperty.Create(nameof(Value), typeof(double), typeof(SettingsValueSlider), 0d, BindingMode.TwoWay,
            propertyChanged: OnValueChanged);

    /// <summary>
    /// Identifies the <see cref="MinimumTrackColor"/> bindable property.
    /// </summary>
    public static readonly BindableProperty MinimumTrackColorProperty =
        BindableProperty.Create(nameof(MinimumTrackColor), typeof(Color), typeof(SettingsValueSlider), null,
            propertyChanged: OnMinimumTrackColorChanged);

    /// <summary>
    /// Identifies the <see cref="RoundToInteger"/> bindable property.
    /// </summary>
    public static readonly BindableProperty RoundToIntegerProperty =
        BindableProperty.Create(nameof(RoundToInteger), typeof(bool), typeof(SettingsValueSlider), false,
            propertyChanged: OnValueFormatChanged);

    /// <summary>
    /// Identifies the <see cref="ValueFormat"/> bindable property.
    /// </summary>
    public static readonly BindableProperty ValueFormatProperty =
        BindableProperty.Create(nameof(ValueFormat), typeof(string), typeof(SettingsValueSlider), "0.0",
            propertyChanged: OnValueFormatChanged);

    /// <summary>
    /// Initializes a numeric settings slider and its XAML layout.
    /// </summary>
    public SettingsValueSlider()
    {
        InitializeComponent();

        UpdateValueText();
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
    /// Gets or sets the lower selectable value.
    /// </summary>
    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    /// <summary>
    /// Gets or sets the upper selectable value.
    /// </summary>
    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    /// <summary>
    /// Gets or sets the current numeric value.
    /// </summary>
    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    /// <summary>
    /// Gets or sets the color of the filled portion of the slider track.
    /// A null value uses the current theme accent color.
    /// </summary>
    public Color? MinimumTrackColor
    {
        get => (Color?)GetValue(MinimumTrackColorProperty);
        set => SetValue(MinimumTrackColorProperty, value);
    }

    /// <summary>
    /// Gets or sets the standard .NET numeric format string used by the value readout.
    /// </summary>
    public string ValueFormat
    {
        get => (string)GetValue(ValueFormatProperty);
        set => SetValue(ValueFormatProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the readout displays the value rounded to the nearest integer.
    /// </summary>
    public bool RoundToInteger
    {
        get => (bool)GetValue(RoundToIntegerProperty);
        set => SetValue(RoundToIntegerProperty, value);
    }

    /// <summary>
    /// Occurs when the user changes the slider value.
    /// </summary>
    public event EventHandler<ValueChangedEventArgs>? ValueChanged;

    private static void OnValueChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((SettingsValueSlider)bindable).UpdateValueText();

    private static void OnMinimumTrackColorChanged(BindableObject bindable, object oldValue, object newValue)
    {
        SettingsValueSlider control = (SettingsValueSlider)bindable;

        if (control.SliderControl is null) return;
        if (newValue is Color color) control.SliderControl.AccentColor = color;
        else control.SliderControl.SetDynamicResource(ThemeSlider.AccentColorProperty, "Theme.Colors.Accent");
    }

    private static void OnValueFormatChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((SettingsValueSlider)bindable).UpdateValueText();

    private void UpdateValueText()
    {
        if (ValueLabel is null) return;

        double displayValue = RoundToInteger ? Math.Round(Value) : Value;
        ValueLabel.Text = displayValue.ToString(ValueFormat);
    }

    private void OnSliderValueChanged(object? sender, ValueChangedEventArgs e) => ValueChanged?.Invoke(this, e);
}
