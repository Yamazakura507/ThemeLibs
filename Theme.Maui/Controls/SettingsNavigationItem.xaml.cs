namespace Theme.Maui.Controls;

/// <summary>
/// A reusable navigation card for the settings workspace.
/// </summary>
public sealed partial class SettingsNavigationItem : Border
{
    /// <summary>
    /// Identifies the <see cref="Key"/> bindable property.
    /// </summary>
    public static readonly BindableProperty KeyProperty =
        BindableProperty.Create(nameof(Key), typeof(string), typeof(SettingsNavigationItem), string.Empty);

    /// <summary>
    /// Identifies the <see cref="IconName"/> bindable property.
    /// </summary>
    public static readonly BindableProperty IconNameProperty =
        BindableProperty.Create(nameof(IconName), typeof(string), typeof(SettingsNavigationItem), string.Empty);

    /// <summary>
    /// Identifies the <see cref="Title"/> bindable property.
    /// </summary>
    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(SettingsNavigationItem), string.Empty, propertyChanged: OnMetadataChanged);

    /// <summary>
    /// Identifies the <see cref="Description"/> bindable property.
    /// </summary>
    public static readonly BindableProperty DescriptionProperty =
        BindableProperty.Create(nameof(Description), typeof(string), typeof(SettingsNavigationItem), string.Empty, propertyChanged: OnMetadataChanged);

    /// <summary>
    /// Initializes the navigation item and its XAML layout.
    /// </summary>
    public SettingsNavigationItem()
    {
        InitializeComponent();

        SemanticProperties.SetHint(HitTarget, "Открыть раздел настроек");
        UpdateAccessibilityDescription();
    }

    /// <summary>
    /// Gets or sets the stable key identifying the navigation section.
    /// </summary>
    public string Key
    {
        get => (string)GetValue(KeyProperty);
        set => SetValue(KeyProperty, value);
    }

    /// <summary>
    /// Gets or sets the name of the vector icon displayed by the item.
    /// </summary>
    public string IconName
    {
        get => (string)GetValue(IconNameProperty);
        set => SetValue(IconNameProperty, value);
    }

    /// <summary>
    /// Gets or sets the navigation title.
    /// </summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// Gets or sets the explanatory text displayed below the title.
    /// </summary>
    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>
    /// Occurs when the user activates the navigation item.
    /// </summary>
    public event EventHandler? Selected;

    /// <summary>
    /// Gets the XAML grid containing the icon and text content.
    /// </summary>
    internal Grid ContentGrid => LayoutGrid;

    /// <summary>
    /// Gets the border hosting the navigation icon.
    /// </summary>
    internal Border IconSurface => IconHost;

    /// <summary>
    /// Gets the stack containing the navigation title and description.
    /// </summary>
    internal VerticalStackLayout Labels => TextContent;

    private static void OnMetadataChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((SettingsNavigationItem)bindable).UpdateAccessibilityDescription();

    private void UpdateAccessibilityDescription()
    {
        if (HitTarget is null) return;

        string description = string.IsNullOrWhiteSpace(Description) ? Title : $"{Title}. {Description}";

        SemanticProperties.SetDescription(HitTarget, description);
    }

    private void OnHitTargetClicked(object? sender, EventArgs e) => Selected?.Invoke(this, EventArgs.Empty);
}
