using Theme.Maui.Models.Drawables;

namespace Theme.Maui.Controls;

/// <summary>
/// Compact vertical touch slider for direct media zoom control.
/// </summary>
public sealed partial class VerticalZoomControl : GraphicsView
{
    private readonly ZoomDrawable drawable = new();
    private double value = 1d;

    /// <summary>
    /// Identifies the bindable property associated with TrackColor.
    /// </summary>
    public static readonly BindableProperty TrackColorProperty = BindableProperty.Create(
        nameof(TrackColor), typeof(Color), typeof(VerticalZoomControl), Color.FromArgb("#263552"),
        propertyChanged: OnPalettePropertyChanged);

    /// <summary>
    /// Identifies the bindable property associated with ProgressColor.
    /// </summary>
    public static readonly BindableProperty ProgressColorProperty = BindableProperty.Create(
        nameof(ProgressColor), typeof(Color), typeof(VerticalZoomControl), Color.FromArgb("#806DFF"),
        propertyChanged: OnPalettePropertyChanged);

    /// <summary>
    /// Identifies the bindable property associated with ThumbColor.
    /// </summary>
    public static readonly BindableProperty ThumbColorProperty = BindableProperty.Create(
        nameof(ThumbColor), typeof(Color), typeof(VerticalZoomControl), Color.FromArgb("#A9A1FF"),
        propertyChanged: OnPalettePropertyChanged);

    /// <summary>
    /// Identifies the bindable property associated with ThumbStrokeColor.
    /// </summary>
    public static readonly BindableProperty ThumbStrokeColorProperty = BindableProperty.Create(
        nameof(ThumbStrokeColor), typeof(Color), typeof(VerticalZoomControl), Color.FromArgb("#E8E8FF"),
        propertyChanged: OnPalettePropertyChanged);

    /// <summary>
    /// Occurs when scale changed changes or is raised.
    /// </summary>
    public event Action<double, bool>? ScaleChanged;

    /// <summary>
    /// Gets the track color value.
    /// </summary>
    public Color TrackColor 
    { 
        get => (Color)GetValue(TrackColorProperty); 
        set => SetValue(TrackColorProperty, value); 
    }

    /// <summary>
    /// Gets the progress color value.
    /// </summary>
    public Color ProgressColor 
    {
        get => (Color)GetValue(ProgressColorProperty); 
        set => SetValue(ProgressColorProperty, value); 
    }

    /// <summary>
    /// Gets the thumb color value.
    /// </summary>
    public Color ThumbColor 
    { 
        get => (Color)GetValue(ThumbColorProperty); 
        set => SetValue(ThumbColorProperty, value); 
    }

    /// <summary>
    /// Gets the thumb stroke color value.
    /// </summary>
    public Color ThumbStrokeColor 
    { 
        get => (Color)GetValue(ThumbStrokeColorProperty); 
        set => SetValue(ThumbStrokeColorProperty, value); 
    }

    private static void OnPalettePropertyChanged(BindableObject bindable, object oldValue, object newValue)
    {
        VerticalZoomControl control = (VerticalZoomControl)bindable;

        control.drawable.TrackColor = control.TrackColor;
        control.drawable.ProgressColor = control.ProgressColor;
        control.drawable.ThumbColor = control.ThumbColor;
        control.drawable.ThumbStrokeColor = control.ThumbStrokeColor;

        control.Invalidate();
    }

    /// <summary>
    /// Gets the value value.
    /// </summary>
    public double Value
    {
        get => value;
        set
        {
            this.value = Math.Clamp(double.IsFinite(value) ? value : 1d, 1d, 4d);
            drawable.Value = this.value;

            Invalidate();
        }
    }

    /// <summary>
    /// Executes the vertical zoom control operation.
    /// </summary>
    public VerticalZoomControl()
    {
        InitializeComponent();

        WidthRequest = 34;
        MinimumWidthRequest = 34;
        HorizontalOptions = LayoutOptions.Center;
        VerticalOptions = LayoutOptions.Fill;
        Drawable = drawable;

        SetDynamicResource(TrackColorProperty, "Theme.Colors.Border");
        SetDynamicResource(ProgressColorProperty, "Theme.Colors.Accent");
        SetDynamicResource(ThumbColorProperty, "Theme.Colors.SurfaceElevated");
        SetDynamicResource(ThumbStrokeColorProperty, "Theme.Colors.Text");

        StartInteraction += OnInteraction;
        DragInteraction += OnInteraction;
        EndInteraction += OnEndInteraction;

        AutomationId = "MediaVerticalZoom";
    }

    private void OnInteraction(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0) return;

        UpdateFromY(e.Touches[0].Y, false);
    }

    private void OnEndInteraction(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length > 0) UpdateFromY(e.Touches[0].Y, true);
        else ScaleChanged?.Invoke(Value, true);
    }

    private void UpdateFromY(float y, bool final)
    {
        double ratio = 1d - Math.Clamp(y / Math.Max(1f, (float)Height), 0d, 1d);
        Value = 1d + ratio * 3d;

        ScaleChanged?.Invoke(Value, final);
    }
}
