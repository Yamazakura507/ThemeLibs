namespace Theme.Maui.Controls;

/// <summary>
/// A reusable theme-aware tab item with XAML-driven selection visuals and configurable content orientation.
/// </summary>
public sealed partial class SettingsTabItem : Border
{
    /// <summary>
    /// Identifies the <see cref="Key"/> bindable property.
    /// </summary>
    public static readonly BindableProperty KeyProperty =
        BindableProperty.Create(nameof(Key), typeof(string), typeof(SettingsTabItem), string.Empty);

    /// <summary>
    /// Identifies the <see cref="Title"/> bindable property.
    /// </summary>
    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(SettingsTabItem), string.Empty, propertyChanged: OnMetadataChanged);

    /// <summary>
    /// Identifies the <see cref="IconName"/> bindable property.
    /// </summary>
    public static readonly BindableProperty IconNameProperty =
        BindableProperty.Create(nameof(IconName), typeof(string), typeof(SettingsTabItem), string.Empty);

    /// <summary>
    /// Identifies the <see cref="IsSelected"/> bindable property.
    /// </summary>
    public static readonly BindableProperty IsSelectedProperty =
        BindableProperty.Create(nameof(IsSelected), typeof(bool), typeof(SettingsTabItem), false, propertyChanged: OnIsSelectedChanged);

    /// <summary>
    /// Identifies the <see cref="ContentOrientation"/> bindable property.
    /// </summary>
    public static readonly BindableProperty ContentOrientationProperty =
        BindableProperty.Create(nameof(ContentOrientation), typeof(StackOrientation), typeof(SettingsTabItem), StackOrientation.Horizontal);

    /// <summary>
    /// Identifies the <see cref="ContentSpacing"/> bindable property.
    /// </summary>
    public static readonly BindableProperty ContentSpacingProperty =
        BindableProperty.Create(nameof(ContentSpacing), typeof(double), typeof(SettingsTabItem), 7d);

    /// <summary>
    /// Identifies the <see cref="IconSize"/> bindable property.
    /// </summary>
    public static readonly BindableProperty IconSizeProperty =
        BindableProperty.Create(nameof(IconSize), typeof(double), typeof(SettingsTabItem), 18d);

    /// <summary>
    /// Identifies the <see cref="TitleFontSize"/> bindable property.
    /// </summary>
    public static readonly BindableProperty TitleFontSizeProperty =
        BindableProperty.Create(nameof(TitleFontSize), typeof(double), typeof(SettingsTabItem), 11d);

    /// <summary>
    /// Identifies the <see cref="TitleAlignment"/> bindable property.
    /// </summary>
    public static readonly BindableProperty TitleAlignmentProperty =
        BindableProperty.Create(nameof(TitleAlignment), typeof(TextAlignment), typeof(SettingsTabItem), TextAlignment.Start);

    /// <summary>
    /// Initializes a tab item and its XAML selection triggers.
    /// </summary>
    public SettingsTabItem()
    {
        InitializeComponent();

        SemanticProperties.SetHint(this, "Открыть раздел настроек");
        UpdateAccessibilityDescription();
        UpdateSelectionResources();
    }

    /// <summary>
    /// Gets or sets the stable key identifying the tab.
    /// </summary>
    public string Key
    {
        get => (string)GetValue(KeyProperty);
        set => SetValue(KeyProperty, value);
    }

    /// <summary>
    /// Gets or sets the tab title.
    /// </summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// Gets or sets the name of the vector icon displayed by the tab.
    /// </summary>
    public string IconName
    {
        get => (string)GetValue(IconNameProperty);
        set => SetValue(IconNameProperty, value);
    }

    /// <summary>
    /// Gets or sets whether this tab is currently selected.
    /// </summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the icon and title are arranged horizontally or vertically.
    /// </summary>
    public StackOrientation ContentOrientation
    {
        get => (StackOrientation)GetValue(ContentOrientationProperty);
        set => SetValue(ContentOrientationProperty, value);
    }

    /// <summary>
    /// Gets or sets the spacing between the icon and title.
    /// </summary>
    public double ContentSpacing
    {
        get => (double)GetValue(ContentSpacingProperty);
        set => SetValue(ContentSpacingProperty, value);
    }

    /// <summary>
    /// Gets or sets the width and height of the tab icon.
    /// </summary>
    public double IconSize
    {
        get => (double)GetValue(IconSizeProperty);
        set => SetValue(IconSizeProperty, value);
    }

    /// <summary>
    /// Gets or sets the font size of the tab title.
    /// </summary>
    public double TitleFontSize
    {
        get => (double)GetValue(TitleFontSizeProperty);
        set => SetValue(TitleFontSizeProperty, value);
    }

    /// <summary>
    /// Gets or sets the horizontal alignment of the tab title.
    /// </summary>
    public TextAlignment TitleAlignment
    {
        get => (TextAlignment)GetValue(TitleAlignmentProperty);
        set => SetValue(TitleAlignmentProperty, value);
    }

    /// <summary>
    /// Occurs when the user activates the tab.
    /// </summary>
    public event EventHandler? Selected;

    private static void OnIsSelectedChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((SettingsTabItem)bindable).UpdateSelectionResources();

    private void UpdateSelectionResources()
    {
        if (TabIcon is null || TabTitle is null) return;

        if (IsSelected)
        {
            SetDynamicResource(BackgroundProperty, "Theme.Brushes.SurfaceSelected");
            SetDynamicResource(StrokeProperty, "Theme.Colors.Accent");
            TabIcon.SetDynamicResource(SettingsIconView.IconColorProperty, "Theme.Colors.Accent");
            TabTitle.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Accent");

            return;
        }

        SetDynamicResource(BackgroundProperty, "Theme.Brushes.Surface");
        SetDynamicResource(StrokeProperty, "Theme.Colors.Border");
        TabIcon.RemoveDynamicResource(SettingsIconView.IconColorProperty);

        TabIcon.IconColor = Color.FromArgb("#B8C6E2");

        TabTitle.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Text");
    }

    private static void OnMetadataChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((SettingsTabItem)bindable).UpdateAccessibilityDescription();

    private void UpdateAccessibilityDescription() => SemanticProperties.SetDescription(this, Title);

    private void OnTapped(object? sender, TappedEventArgs e) => Selected?.Invoke(this, EventArgs.Empty);
}
