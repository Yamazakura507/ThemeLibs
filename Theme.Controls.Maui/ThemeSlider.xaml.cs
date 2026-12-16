using Theme.Controls.Maui.Drawables;
using Theme.Controls.Maui.Enums;

namespace Theme.Controls.Maui;

/// <summary>
/// Compact vector-drawn slider with tap and drag interaction.
/// </summary>
public sealed partial class ThemeSlider : ContentView
{
    /// <summary>
    /// Identifies the <see cref="Minimum"/> bindable property.
    /// </summary>
    public static readonly BindableProperty MinimumProperty = 
        BindableProperty.Create(nameof(Minimum), typeof(double), typeof(ThemeSlider), 0d, propertyChanged: Redraw);

    /// <summary>
    /// Identifies the <see cref="Maximum"/> bindable property.
    /// </summary>
    public static readonly BindableProperty MaximumProperty = 
        BindableProperty.Create(nameof(Maximum), typeof(double), typeof(ThemeSlider), 1d, propertyChanged: Redraw);

    /// <summary>
    /// Identifies the <see cref="Value"/> bindable property.
    /// </summary>
    public static readonly BindableProperty ValueProperty = 
        BindableProperty.Create(
            nameof(Value), 
            typeof(double), 
            typeof(ThemeSlider), 
            0d, 
            BindingMode.TwoWay, 
            coerceValue: Coerce, 
            propertyChanged: ValueChangedHandler);

    /// <summary>
    /// Identifies the <see cref="Variant"/> bindable property.
    /// </summary>
    public static readonly BindableProperty VariantProperty = 
        BindableProperty.Create(
            nameof(Variant), 
            typeof(ThemeControlVariant), 
            typeof(ThemeSlider), 
            ThemeControlVariant.Rounded, 
            propertyChanged: Redraw);

    /// <summary>
    /// Identifies the <see cref="AccentColor"/> bindable property.
    /// </summary>
    public static readonly BindableProperty AccentColorProperty = 
        BindableProperty.Create(
            nameof(AccentColor), 
            typeof(Color), 
            typeof(ThemeSlider), 
            Color.FromArgb("#7C8CFF"), 
            propertyChanged: Redraw);

    /// <summary>
    /// Identifies the <see cref="UnfilledTrackColor"/> bindable property.
    /// </summary>
    public static readonly BindableProperty UnfilledTrackColorProperty =
        BindableProperty.Create(
            nameof(UnfilledTrackColor),
            typeof(Color),
            typeof(ThemeSlider),
            Color.FromArgb("#43506A"),
            propertyChanged: Redraw);

    private double dragStartValue;

    /// <summary>
    /// Initializes the slider drawing surface and its tap and drag gesture recognizers.
    /// </summary>
    public ThemeSlider()
    {
        InitializeComponent();

        HeightRequest = 32;
        canvas.Drawable = new SliderDrawing(this);
        canvas.InputTransparent = true;
        PanGestureRecognizer pan = new ();
        pan.PanUpdated += OnPanUpdated;

        GestureRecognizers.Add(pan);

        TapGestureRecognizer tap = new ();

        tap.Tapped += (_, e) =>
        {
            Point? point = e.GetPosition(this);

            if (point.HasValue) SetFromX(point.Value.X);
        };

        GestureRecognizers.Add(tap);
        SemanticProperties.SetDescription(this, "Настраиваемый ползунок");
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
    /// Gets or sets the current value.
    /// </summary>
    public double Value 
    { 
        get => (double)GetValue(ValueProperty); 
        set => SetValue(ValueProperty, value); 
    }

    /// <summary>
    /// Gets or sets the visual style variant.
    /// </summary>
    public ThemeControlVariant Variant 
    { 
        get => (ThemeControlVariant)GetValue(VariantProperty); 
        set => SetValue(VariantProperty, value); 
    }

    /// <summary>
    /// Gets or sets the active track color.
    /// </summary>
    public Color AccentColor 
    { 
        get => (Color)GetValue(AccentColorProperty); 
        set => SetValue(AccentColorProperty, value); 
    }

    /// <summary>
    /// Gets or sets the color of the unfilled portion of the track.
    /// </summary>
    public Color UnfilledTrackColor
    {
        get => (Color)GetValue(UnfilledTrackColorProperty);
        set => SetValue(UnfilledTrackColorProperty, value);
    }

    /// <summary>
    /// Occurs when the selected value changes.
    /// </summary>
    public event EventHandler<ValueChangedEventArgs>? ValueChanged;

    /// <summary>
    /// Occurs when the user finishes dragging the slider thumb.
    /// </summary>
    public event EventHandler? DragCompleted;

    private static object Coerce(BindableObject bindable, object value)
    {
        ThemeSlider slider = (ThemeSlider)bindable;

        double minimum = slider.Minimum;
        double maximum = Math.Max(minimum, slider.Maximum);
        double candidate = (double)value;

        return Math.Clamp(double.IsFinite(candidate) ? candidate : minimum, minimum, maximum);
    }

    private static void Redraw(BindableObject bindable, object oldValue, object newValue)
    {
        ThemeSlider slider = (ThemeSlider)bindable;

        slider.CoerceValue(ValueProperty);
        slider.canvas?.Invalidate();
    }

    private static void ValueChangedHandler(BindableObject bindable, object oldValue, object newValue)
    {
        ThemeSlider slider = (ThemeSlider)bindable;

        slider.canvas?.Invalidate();

        if (oldValue is double oldNumber && newValue is double newNumber && oldNumber != newNumber)
            slider.ValueChanged?.Invoke(slider, new ValueChangedEventArgs(oldNumber, newNumber));
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (e.StatusType == GestureStatus.Started) dragStartValue = Value;
        else if (e.StatusType == GestureStatus.Running)
        {
            double range = Math.Max(0, Maximum - Minimum);
            Value = Math.Clamp(dragStartValue + range * e.TotalX / Math.Max(1, Width - 20), Minimum, Maximum);
        }
        else if (e.StatusType is GestureStatus.Completed or GestureStatus.Canceled)
        {
            DragCompleted?.Invoke(this, EventArgs.Empty);
        }
    }

    private void SetFromX(double x)
    {
        double ratio = Math.Clamp((x - 10) / Math.Max(1, Width - 20), 0, 1);
        double minimum = Minimum;
        double maximum = Math.Max(minimum, Maximum);
        Value = minimum + (maximum - minimum) * ratio;
    }
}
