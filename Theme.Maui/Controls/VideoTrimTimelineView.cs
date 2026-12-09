using Theme.Maui.Models.Drawables;

namespace Theme.Maui.Controls;

/// <summary>
/// Compact draggable video in/out timeline similar to a non-linear editor.
/// </summary>
public sealed class VideoTrimTimelineView : ContentView
{
    private readonly GraphicsView canvas;
    private readonly TimelineDrawable drawable = new();
    private bool draggingStart;

    public event Action<float, float>? RangeChanged;

    public float MaximumSeconds
    {
        get => drawable.MaximumSeconds;
        set 
        { 
            drawable.MaximumSeconds = Math.Max(1f, value); 

            canvas.Invalidate(); 
        }
    }

    public float StartSeconds
    {
        get => drawable.StartSeconds;
        set 
        { 
            drawable.StartSeconds = Math.Clamp(value, 0f, MaximumSeconds); 
            
            canvas.Invalidate(); 
        }
    }

    public float EndSeconds
    {
        get => drawable.EndSeconds;
        set 
        { 
            drawable.EndSeconds = Math.Clamp(value, 0f, MaximumSeconds); 
            
            canvas.Invalidate(); 
        }
    }

    public VideoTrimTimelineView()
    {
        canvas = new GraphicsView 
        { 
            Drawable = drawable, 
            HeightRequest = 74, 
            HorizontalOptions = LayoutOptions.Fill 
        };
        Content = canvas;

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