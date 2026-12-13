using Microsoft.Maui.Controls.Shapes;

namespace Theme.Maui.Controls;

/// <summary>
/// A bounded framing editor shared by image, video, YouTube and Wallpaper Engine.
/// </summary>
public sealed partial class MediaFramingEditorView : ContentView
{
    private readonly Grid viewport = new();
    private readonly Grid stage = new();
    private readonly ContentView mediaHost = new();
    private readonly Grid positionPad = new();
    private readonly Border positionHandle = new();
    private readonly RoundRectangleGeometry stageClip = new()
    {
        CornerRadius = new CornerRadius(18)
    };
    private readonly Slider zoomSlider = new() { Minimum = 100, Maximum = 400, Value = 100 };
    private readonly Slider xSlider = new() { Minimum = 0, Maximum = 100, Value = 50 };
    private readonly Slider ySlider = new() { Minimum = 0, Maximum = 100, Value = 50 };
    private readonly Label zoomValue = new() { WidthRequest = 46, HorizontalTextAlignment = TextAlignment.End };
    private readonly Label xValue = new() { WidthRequest = 46, HorizontalTextAlignment = TextAlignment.End };
    private readonly Label yValue = new() { WidthRequest = 46, HorizontalTextAlignment = TextAlignment.End };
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

        stage.SetDynamicResource(VisualElement.BackgroundColorProperty, "Theme.Colors.SurfaceElevated");

        viewport.HorizontalOptions = LayoutOptions.Fill;
        viewport.VerticalOptions = LayoutOptions.Fill;
        viewport.BackgroundColor = Colors.Transparent;

        stage.Children.Add(viewport);

        Border cropGuide = new()
        {
            Margin = new Thickness(34, 24),
            Stroke = new SolidColorBrush(Color.FromRgba(255, 255, 255, 0.78)),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            Background = new SolidColorBrush(Colors.Transparent),
            InputTransparent = true
        };

        global::Theme.Maui.Models.ThemeShadow.SetIsEnabled(cropGuide, false);
        stage.Children.Add(cropGuide);

        Grid marker = new()
        {
            WidthRequest = 38,
            HeightRequest = 38,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true
        };

        marker.Children.Add(new BoxView
        {
            WidthRequest = 34, 
            HeightRequest = 1, 
            Color = Colors.White,
            HorizontalOptions = LayoutOptions.Center, 
            VerticalOptions = LayoutOptions.Center
        });
        marker.Children.Add(new BoxView
        {
            WidthRequest = 1, 
            HeightRequest = 34, 
            Color = Colors.White,
            HorizontalOptions = LayoutOptions.Center, 
            VerticalOptions = LayoutOptions.Center
        });
        Border markerCenter = new()
        {
            WidthRequest = 13,
            HeightRequest = 13,
            Stroke = Colors.White,
            StrokeThickness = 1.5,
            Background = new SolidColorBrush(Colors.Transparent),
            StrokeShape = new Ellipse(),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
        global::Theme.Maui.Models.ThemeShadow.SetIsEnabled(markerCenter, false);
        marker.Children.Add(markerCenter);
        stage.Children.Add(marker);

        Label stageTitle = new()
        {
            Text = "ПРЕДПРОСМОТР · ОБЛАСТЬ КАДРИРОВАНИЯ",
            FontSize = 8,
            CharacterSpacing = 1,
            Margin = new Thickness(12, 9),
            HorizontalOptions = LayoutOptions.Start,
            VerticalOptions = LayoutOptions.Start,
            InputTransparent = true
        };

        stageTitle.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Text");
        stage.Children.Add(stageTitle);

        Label stageHint = new()
        {
            Text = "Перетаскивайте медиа внутри рамки · колесо мыши / два пальца — масштаб",
            FontSize = 9,
            HorizontalOptions = LayoutOptions.Fill,
            HorizontalTextAlignment = TextAlignment.Center,
            Margin = new Thickness(8, 7, 8, 0),
            InputTransparent = true
        };

        stageHint.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Muted");
        zoomValue.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Text");
        xValue.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Text");
        yValue.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Text");

        zoomSlider.ValueChanged += OnControlValueChanged;
        xSlider.ValueChanged += OnControlValueChanged;
        ySlider.ValueChanged += OnControlValueChanged;
        zoomSlider.DragCompleted += OnControlDragCompleted;
        xSlider.DragCompleted += OnControlDragCompleted;
        ySlider.DragCompleted += OnControlDragCompleted;

        Grid controls = new()
        {
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Auto)
            },
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(new GridLength(132))
            },
            ColumnSpacing = 10,
            RowSpacing = 3,
            Padding = new Thickness(10, 7)
        };
        Label controlsTitle = new()
        {
            Text = "ПОЗИЦИОНИРОВАНИЕ И МАСШТАБ",
            FontSize = 9,
            CharacterSpacing = 1.1,
            FontAttributes = FontAttributes.Bold
        };

        controlsTitle.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Muted");
        controls.Add(controlsTitle, 0, 0);
        Grid.SetColumnSpan(controlsTitle, 2);
        controls.Add(CreateSliderRow("Масштаб", zoomSlider, zoomValue), 0, 1);
        controls.Add(CreateSliderRow("По X", xSlider, xValue), 0, 2);
        controls.Add(CreateSliderRow("По Y", ySlider, yValue), 0, 3);

        Label positionTitle = new()
        {
            Text = "ПОЗИЦИЯ XY",
            FontSize = 8,
            CharacterSpacing = 0.8,
            HorizontalOptions = LayoutOptions.Center
        };

        positionTitle.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Muted");

        positionPad.HeightRequest = 104;
        positionPad.HorizontalOptions = LayoutOptions.Fill;
        positionPad.VerticalOptions = LayoutOptions.Center;
        positionPad.BackgroundColor = Colors.Transparent;

        Border positionPadFrame = new()
        {
            Padding = 6,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 9 },
            BackgroundColor = Colors.Transparent,
            InputTransparent = true
        };
        positionPadFrame.SetDynamicResource(Border.BackgroundProperty, "Theme.Brushes.Surface");
        positionPadFrame.SetDynamicResource(Border.StrokeProperty, "Theme.Colors.Border");
        positionPad.Children.Add(positionPadFrame);
        positionPad.Children.Add(new BoxView
        {
            HeightRequest = 1,
            Color = Color.FromRgba(255, 255, 255, 0.32),
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Center,
            InputTransparent = true
        });
        positionPad.Children.Add(new BoxView
        {
            WidthRequest = 1,
            Color = Color.FromRgba(255, 255, 255, 0.32),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Fill,
            InputTransparent = true
        });

        positionHandle.WidthRequest = 18;
        positionHandle.HeightRequest = 18;
        positionHandle.Padding = 0;
        positionHandle.StrokeThickness = 1.5;
        positionHandle.StrokeShape = new Ellipse();
        positionHandle.HorizontalOptions = LayoutOptions.Center;
        positionHandle.VerticalOptions = LayoutOptions.Center;
        positionHandle.InputTransparent = true;

        positionHandle.SetDynamicResource(VisualElement.BackgroundColorProperty, "Theme.Colors.Accent");
        positionHandle.SetDynamicResource(Border.StrokeProperty, "Theme.Colors.Text");
        positionPad.Children.Add(positionHandle);

        PanGestureRecognizer positionPadPan = new();
        positionPadPan.PanUpdated += OnPositionPadPanUpdated;

        positionPad.GestureRecognizers.Add(positionPadPan);

        positionPad.SizeChanged += (_, _) => SyncPositionPad();

        VerticalStackLayout positionPanel = new()
        {
            Spacing = 3,
            VerticalOptions = LayoutOptions.Center
        };

        positionPanel.Children.Add(positionTitle);
        positionPanel.Children.Add(positionPad);
        controls.Add(positionPanel, 1, 1);
        Grid.SetRowSpan(positionPanel, 3);

        Button reset = new()
        {
            Text = "Сбросить позицию и масштаб",
            FontSize = 10,
            HeightRequest = 32,
            Padding = new Thickness(12, 4),
            HorizontalOptions = LayoutOptions.End,
            CornerRadius = 9
        };

        reset.SetDynamicResource(Button.TextColorProperty, "Theme.Colors.Text");
        reset.SetDynamicResource(Button.BackgroundColorProperty, "Theme.Colors.SurfaceElevated");

        reset.Clicked += (_, _) =>
        {
            SetTransform(1, 0, 0);
            Raise(true);
        };
        Content = new VerticalStackLayout
        {
            Spacing = 0,
            Children = { stage, stageHint, controls, reset }
        };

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

    private static View CreateSliderRow(string title, Slider slider, Label value)
    {
        Grid row = new()
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(74)),
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(new GridLength(46))
            },
            ColumnSpacing = 7,
            VerticalOptions = LayoutOptions.Center
        };
        Label label = new() 
        { 
            Text = title, 
            FontSize = 10, 
            VerticalOptions = LayoutOptions.Center 
        };

        label.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Text");
        row.Add(label, 0, 0);
        row.Add(slider, 1, 0);

        value.VerticalOptions = LayoutOptions.Center;
        value.FontSize = 10;

        row.Add(value, 2, 0);

        return row;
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

        if (!viewport.Children.Contains(mediaHost)) viewport.Children.Add(mediaHost);

        Grid.SetRow(mediaHost, 0);
        Grid.SetColumn(mediaHost, 0);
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
