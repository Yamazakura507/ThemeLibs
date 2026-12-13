namespace Theme.Maui.Controls;

/// <summary>
/// A selectable effect tile whose dimensions, selected styling, and enabled indicator are driven by XAML.
/// </summary>
public sealed partial class EffectOptionCard : ContentView
{
    /// <summary>
    /// Identifies the <see cref="IconName"/> bindable property.
    /// </summary>
    public static readonly BindableProperty IconNameProperty =
        BindableProperty.Create(nameof(IconName), typeof(string), typeof(EffectOptionCard), string.Empty);

    /// <summary>
    /// Identifies the <see cref="Title"/> bindable property.
    /// </summary>
    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(EffectOptionCard), string.Empty, propertyChanged: OnAccessibilityChanged);

    /// <summary>
    /// Identifies the <see cref="IsSelected"/> bindable property.
    /// </summary>
    public static readonly BindableProperty IsSelectedProperty =
        BindableProperty.Create(nameof(IsSelected), typeof(bool), typeof(EffectOptionCard), false);

    /// <summary>
    /// Identifies the <see cref="IsEffectEnabled"/> bindable property.
    /// </summary>
    public static readonly BindableProperty IsEffectEnabledProperty =
        BindableProperty.Create(nameof(IsEffectEnabled), typeof(bool), typeof(EffectOptionCard), false);

    /// <summary>
    /// Initializes the effect tile and its XAML selection triggers.
    /// </summary>
    public EffectOptionCard()
    {
        InitializeComponent();
        UpdateAccessibilityDescription();
    }

    /// <summary>
    /// Gets or sets the name of the vector icon displayed by the effect.
    /// </summary>
    public string IconName
    {
        get => (string)GetValue(IconNameProperty);
        set => SetValue(IconNameProperty, value);
    }

    /// <summary>
    /// Gets or sets the effect name displayed below the icon.
    /// </summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// Gets or sets whether this effect tile represents the current selection.
    /// </summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the effect is enabled in the current theme.
    /// </summary>
    public bool IsEffectEnabled
    {
        get => (bool)GetValue(IsEffectEnabledProperty);
        set => SetValue(IsEffectEnabledProperty, value);
    }

    /// <summary>
    /// Occurs when the user activates the effect tile.
    /// </summary>
    public event EventHandler? Selected;

    private static void OnAccessibilityChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((EffectOptionCard)bindable).UpdateAccessibilityDescription();

    private void UpdateAccessibilityDescription()
    {
        if (Title is not null) SemanticProperties.SetDescription(this, Title);
    }

    private void OnTapped(object? sender, TappedEventArgs e) => Selected?.Invoke(this, EventArgs.Empty);
}
