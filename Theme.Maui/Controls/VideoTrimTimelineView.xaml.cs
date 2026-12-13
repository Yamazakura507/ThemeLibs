using Theme.Maui.Models.Drawables;

namespace Theme.Maui.Controls;

/// <summary>
/// Compact draggable video in/out timeline similar to a non-linear editor.
/// </summary>
public sealed partial class VideoTrimTimelineView : ContentView
{
    private readonly TimelineDrawable drawable = new();
    private bool draggingStart;

    /// <summary>
    /// Occurs when either trim boundary changes; the event provides the start and end times in seconds.
    /// </summary>
    public event Action<float, float>? RangeChanged;

    /// <summary>
    /// Gets or sets the maximum timeline duration, in seconds.
    /// </summary>
    public float MaximumSeconds
    {
        get => drawable.MaximumSeconds;
        set 
        { 
            drawable.MaximumSeconds = Math.Max(1f, value); 

            canvas.Invalidate(); 
        }
    }

    /// <summary>
    /// Gets or sets the selected trim start time, in seconds.
    /// </summary>
    public float StartSeconds
    {
        get => drawable.StartSeconds;
        set 
        { 
            drawable.StartSeconds = Math.Clamp(value, 0f, MaximumSeconds); 
            
            canvas.Invalidate(); 
        }
    }

    /// <summary>
    /// Gets or sets the selected trim end time, in seconds; zero represents the end of the media.
    /// </summary>
    public float EndSeconds
    {
        get => drawable.EndSeconds;
        set 
        { 
            drawable.EndSeconds = Math.Clamp(value, 0f, MaximumSeconds); 
            
            canvas.Invalidate(); 
        }
    }

    /// <summary>
    /// Initializes the timeline drawable and subscribes to touch and drag input.
    /// </summary>
    public VideoTrimTimelineView()
    {
        InitializeComponent();

        canvas.Drawable = drawable;

        canvas.StartInteraction += OnTouchStart;
        canvas.DragInteraction += OnTouchDrag;
    }

    private void OnTouchStart(object? sender, TouchEventArgs e)
    {
        if (!e.Touches.Any()) return;

        float x = e.Touches[0].X;
        float left = 18f;
        float width = Math.Max(1f, (float)canvas.Width - 36f);
        float startX = left + StartSeconds / MaximumSeconds * width;
        float endTime = EndSeconds <= 0 ? MaximumSeconds : EndSeconds;
        float endX = left + endTime / MaximumSeconds * width;
        draggingStart = Math.Abs(x - startX) < Math.Abs(x - endX);

        UpdateMarker(x, left, width);
    }

    private void OnTouchDrag(object? sender, TouchEventArgs e)
    {
        if (!e.Touches.Any()) return;

        float x = e.Touches[0].X;
        float left = 18f;
        float width = Math.Max(1f, (float)canvas.Width - 36f);

        UpdateMarker(x, left, width);
    }

    private void UpdateMarker(float x, float left, float width)
    {
        float seconds = Math.Clamp((x - left) / width * MaximumSeconds, 0f, MaximumSeconds);

        if (draggingStart) StartSeconds = Math.Min(seconds, Math.Max(0, (EndSeconds <= 0 ? MaximumSeconds : EndSeconds) - 0.25f));
        else EndSeconds = seconds >= MaximumSeconds - 0.25f ? 0f : Math.Max(seconds, StartSeconds + 0.25f);

        canvas.Invalidate();
        RangeChanged?.Invoke(StartSeconds, EndSeconds);
    }
}
