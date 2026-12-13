using Microsoft.Maui.Controls.Shapes;

namespace Theme.Maui.Controls;

/// <summary>
/// A bounded framing editor shared by image, video, YouTube and Wallpaper Engine.
/// </summary>
public sealed partial class MediaFramingEditorView : ContentView
{
    private readonly RoundRectangleGeometry stageClip = new()
    {
        CornerRadius = new CornerRadius(18)
    };
    private View? preview;
    private double startX;
    private double startY;
    private double startScale = 1;
    private double padStartX;
    private double padStartY;
    private double scale = 1;
    private double offsetX;
    private double offsetY;
    private double previewHeight = 300;
    private bool syncingControls;

    /// <summary>
    /// Occurs when transform changed changes or is raised.
    /// </summary>
    public event Action<float, float, float, bool>? TransformChanged;

    /// <summary>
    /// Gets or sets the height of the media preview area, in device-independent units.
    /// </summary>
    public double PreviewHeight
    {
        get => previewHeight;
        set
        {
            previewHeight = Math.Clamp(double.IsFinite(value) ? value : 300, 180, 700);
            stage.HeightRequest = previewHeight;
            viewport.HeightRequest = previewHeight;
            mediaHost.HeightRequest = previewHeight;
            HeightRequest = previewHeight + 238;

            UpdateStageClip();
        }
    }

    /// <summary>
    /// Initializes the media framing preview and connects its pan and pinch gestures.
    /// </summary>
    public MediaFramingEditorView()
    {
        InitializeComponent();

        HorizontalOptions = LayoutOptions.Fill;
        VerticalOptions = LayoutOptions.Start;
        stage.HeightRequest = previewHeight;
        stage.Clip = stageClip;
        stage.SizeChanged += (_, _) => UpdateStageClip();

        viewport.BackgroundColor = Colors.Transparent;
        mediaHost.HeightRequest = previewHeight;

        global::Theme.Maui.Models.ThemeShadow.SetIsEnabled(cropGuide, false);
        global::Theme.Maui.Models.ThemeShadow.SetIsEnabled(markerCenter, false);

        zoomSlider.ValueChanged += OnControlValueChanged;
        xSlider.ValueChanged += OnControlValueChanged;
        ySlider.ValueChanged += OnControlValueChanged;
        zoomSlider.DragCompleted += OnControlDragCompleted;
        xSlider.DragCompleted += OnControlDragCompleted;
        ySlider.DragCompleted += OnControlDragCompleted;

        PanGestureRecognizer positionPadPan = new();
        positionPadPan.PanUpdated += OnPositionPadPanUpdated;

        positionPad.GestureRecognizers.Add(positionPadPan);

        positionPad.SizeChanged += (_, _) => SyncPositionPad();
        resetButton.Clicked += OnResetClicked;
        PanGestureRecognizer pan = new();
        pan.PanUpdated += OnPanUpdated;
        PinchGestureRecognizer pinch = new();
        pinch.PinchUpdated += OnPinchUpdated;
        TapGestureRecognizer doubleTap = new() { NumberOfTapsRequired = 2 };
        doubleTap.Tapped += (_, _) => SetScale(scale <= 1.05 ? 2 : 1);

        viewport.GestureRecognizers.Add(pan);
        viewport.GestureRecognizers.Add(pinch);
        viewport.GestureRecognizers.Add(doubleTap);

        viewport.SizeChanged += (_, _) => ApplyTransform();
        viewport.HandlerChanged += OnViewportHandlerChanged;

        SyncControls();

        PreviewHeight = previewHeight;
    }

    private void UpdateStageClip()
    {
        double width = stage.Width;
        double height = stage.Height;

        if (width <= 0 || height <= 0) return;

        stageClip.Rect = new Rect(0, 0, width, height);
    }

    /// <summary>
    /// Sets the view displayed inside the framing editor.
    /// </summary>
    public void SetPreview(View value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (!ReferenceEquals(mediaHost.Content, value)) mediaHost.Content = value;

        mediaHost.HorizontalOptions = LayoutOptions.Fill;
        mediaHost.VerticalOptions = LayoutOptions.Fill;
        mediaHost.HeightRequest = previewHeight;
        mediaHost.InputTransparent = true;
        preview = mediaHost;

        ApplyTransform();
    }

    /// <summary>
    /// Applies a scale and normalized position to the media framing editor.
    /// </summary>
    public void SetTransform(float newScale, float newX, float newY)
    {
        scale = Math.Clamp(float.IsFinite(newScale) ? newScale : 1f, 1d, 4d);
        offsetX = Math.Clamp(float.IsFinite(newX) ? newX : 0f, -1d, 1d);
        offsetY = Math.Clamp(float.IsFinite(newY) ? newY : 0f, -1d, 1d);

        ApplyTransform();
        SyncControls();
    }

    /// <summary>
    /// Moves the media framing viewport to the specified normalized position.
    /// </summary>
    public void SetPosition(double xPercent, double yPercent)
    {
        offsetX = Math.Clamp(xPercent / 50d - 1d, -1d, 1d);
        offsetY = Math.Clamp(yPercent / 50d - 1d, -1d, 1d);

        ApplyTransform();
        SyncControls();
        Raise(true);
    }

    /// <summary>
    /// Updates the media framing scale and optionally commits the change.
    /// </summary>
    public void SetScale(double value, bool commit = true)
    {
        scale = Math.Clamp(double.IsFinite(value) ? value : 1d, 1d, 4d);

        ApplyTransform();
        SyncControls();
        Raise(commit);
    }

    private void OnControlValueChanged(object? sender, ValueChangedEventArgs e)
    {
        if (syncingControls) return;

        scale = Math.Clamp(zoomSlider.Value / 100d, 1d, 4d);
        offsetX = Math.Clamp(xSlider.Value / 50d - 1d, -1d, 1d);
        offsetY = Math.Clamp(ySlider.Value / 50d - 1d, -1d, 1d);

        ApplyTransform();
        SyncValueLabels();
        Raise(false);
    }

    private void OnControlDragCompleted(object? sender, EventArgs e) => Raise(true);

    private void OnResetClicked(object? sender, EventArgs e)
    {
        SetTransform(1, 0, 0);
        Raise(true);
    }

    private void SyncControls()
    {
        syncingControls = true;

        try
        {
            zoomSlider.Value = Math.Clamp(scale * 100d, 100d, 400d);
            xSlider.Value = Math.Clamp((offsetX + 1d) * 50d, 0d, 100d);
            ySlider.Value = Math.Clamp((offsetY + 1d) * 50d, 0d, 100d);

            SyncValueLabels();
            SyncPositionPad();
        }
        finally 
        { 
            syncingControls = false; 
        }
    }

    private void SyncValueLabels()
    {
        zoomValue.Text = $"{scale * 100:0}%";
        xValue.Text = $"{(offsetX + 1) * 50:0}%";
        yValue.Text = $"{(offsetY + 1) * 50:0}%";
    }

    private void SyncPositionPad()
    {
        double travelX = Math.Max(0, positionPad.Width / 2d - positionHandle.WidthRequest / 2d - 6d);
        double travelY = Math.Max(0, positionPad.Height / 2d - positionHandle.HeightRequest / 2d - 6d);

        positionHandle.TranslationX = offsetX * travelX;
        positionHandle.TranslationY = offsetY * travelY;
    }

    private void OnPositionPadPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (e.StatusType == GestureStatus.Started)
        {
            padStartX = offsetX;
            padStartY = offsetY;

            return;
        }

        if (e.StatusType == GestureStatus.Running)
        {
            double travelX = Math.Max(1, positionPad.Width / 2d - positionHandle.WidthRequest / 2d - 6d);
            double travelY = Math.Max(1, positionPad.Height / 2d - positionHandle.HeightRequest / 2d - 6d);

            offsetX = Math.Clamp(padStartX + e.TotalX / travelX, -1d, 1d);
            offsetY = Math.Clamp(padStartY + e.TotalY / travelY, -1d, 1d);

            ApplyTransform();
            SyncControls();
            Raise(false);
        }
        else if (e.StatusType == GestureStatus.Completed)
        {
            Raise(true);
        }
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (preview is null) return;
        if (e.StatusType == GestureStatus.Started)
        {
            startX = preview.TranslationX;
            startY = preview.TranslationY;

            return;
        }
        if (e.StatusType == GestureStatus.Running)
        {
            double maxX = Math.Max(24, viewport.Width * Math.Min(0.9, (scale - 1d) * 0.5 + 0.18));
            double maxY = Math.Max(24, viewport.Height * Math.Min(0.9, (scale - 1d) * 0.5 + 0.18));
            preview.TranslationX = Math.Clamp(startX + e.TotalX, -maxX, maxX);
            preview.TranslationY = Math.Clamp(startY + e.TotalY, -maxY, maxY);
            offsetX = viewport.Width <= 0 ? 0 : Math.Clamp(preview.TranslationX / viewport.Width, -1d, 1d);
            offsetY = viewport.Height <= 0 ? 0 : Math.Clamp(preview.TranslationY / viewport.Height, -1d, 1d);

            SyncControls();
            Raise(false);
        }
        else if (e.StatusType == GestureStatus.Completed) Raise(true);
    }

    private void OnPinchUpdated(object? sender, PinchGestureUpdatedEventArgs e)
    {
        if (e.Status == GestureStatus.Started) startScale = scale;
        else if (e.Status == GestureStatus.Running) SetScale(startScale * e.Scale, false);
        else if (e.Status == GestureStatus.Completed) Raise(true);
    }

    private void ApplyTransform()
    {
        if (preview is null) return;

        preview.Scale = scale;
        preview.TranslationX = offsetX * Math.Max(1, viewport.Width);
        preview.TranslationY = offsetY * Math.Max(1, viewport.Height);

        SyncPositionPad();
    }

    private void Raise(bool final) => TransformChanged?.Invoke((float)scale, (float)offsetX, (float)offsetY, final);

    private void OnViewportHandlerChanged(object? sender, EventArgs e)
    {
        #if WINDOWS
        if (viewport.Handler?.PlatformView is Microsoft.UI.Xaml.FrameworkElement element)
        {
            element.IsTabStop = true;
            element.PointerWheelChanged += (_, args) =>
            {
                int delta = args.GetCurrentPoint(element).Properties.MouseWheelDelta;

                if (delta == 0) return;

                SetScale(scale * (delta > 0 ? 1.12 : 1 / 1.12));

                args.Handled = true;
            };
            element.KeyDown += (_, args) =>
            {
                int code = (int)args.Key;

                if (args.Key == Windows.System.VirtualKey.Add || code == 187) SetScale(scale * 1.15);
                else if (args.Key == Windows.System.VirtualKey.Subtract || code == 189) SetScale(scale / 1.15);
            };
        }
        #endif
    }
}
