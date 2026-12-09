using Theme.Controls.Maui.Drawables;
using Theme.Controls.Maui.Enums;

namespace Theme.Controls.Maui;

/// <summary>
/// Compact vector-drawn slider with tap and drag interaction.
/// </summary>
public sealed class ThemeSlider : ContentView
{
    public static readonly BindableProperty MinimumProperty = 
        BindableProperty.Create(nameof(Minimum), typeof(double), typeof(ThemeSlider), 0d, propertyChanged: Redraw);
    public static readonly BindableProperty MaximumProperty = 
        BindableProperty.Create(nameof(Maximum), typeof(double), typeof(ThemeSlider), 1d, propertyChanged: Redraw);
    public static readonly BindableProperty ValueProperty = 
        BindableProperty.Create(
            nameof(Value), 
            typeof(double), 
            typeof(ThemeSlider), 
            0d, 
            BindingMode.TwoWay, 
            coerceValue: Coerce, 
            propertyChanged: ValueChangedHandler);
    public static readonly BindableProperty VariantProperty = 
        BindableProperty.Create(
            nameof(Variant), 
            typeof(ThemeControlVariant), 
            typeof(ThemeSlider), 
            ThemeControlVariant.Rounded, 
            propertyChanged: Redraw);
    public static readonly BindableProperty AccentColorProperty = 
        BindableProperty.Create(
            nameof(AccentColor), 
            typeof(Color), 
            typeof(ThemeSlider), 
            Color.FromArgb("#7C8CFF"), 
            propertyChanged: Redraw);

    private readonly GraphicsView canvas;
    private double dragStartValue;

    public ThemeSlider()
    {
        HeightRequest = 32;
        canvas = new GraphicsView { Drawable = new SliderDrawing(this), InputTransparent = true };
        Content = canvas;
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
    public Color AccentColor 
    { 
        get => (Color)GetValue(AccentColorProperty); 
        set => SetValue(AccentColorProperty, value); 
    }

    public event EventHandler<ValueChangedEventArgs>? ValueChanged;

    private static object Coerce(BindableObject bindable, object value)
    {
        ThemeSlider slider = (ThemeSlider)bindable;

        return Math.Clamp((double)value, slider.Minimum, Math.Max(slider.Minimum, slider.Maximum));
    }

    private static void Redraw(BindableObject bindable, object oldValue, object newValue) => ((ThemeSlider)bindable).canvas?.Invalidate();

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
    }

    private void SetFromX(double x)
    {
        double ratio = Math.Clamp((x - 10) / Math.Max(1, Width - 20), 0, 1);
        Value = Minimum + (Maximum - Minimum) * ratio;
    }
}
