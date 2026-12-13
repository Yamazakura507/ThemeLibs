namespace Theme.Maui.Controls;

/// <summary>
/// A reusable settings card with a theme-aware border, uppercase heading, and replaceable body content.
/// </summary>
public sealed partial class SettingsInfoCard : ContentView
{
    /// <summary>
    /// Identifies the <see cref="Title"/> bindable property.
    /// </summary>
    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(SettingsInfoCard), string.Empty);

    /// <summary>
    /// Identifies the <see cref="Body"/> bindable property.
    /// </summary>
    public static readonly BindableProperty BodyProperty =
        BindableProperty.Create(nameof(Body), typeof(View), typeof(SettingsInfoCard));

    /// <summary>
    /// Identifies the <see cref="ShowTitle"/> bindable property.
    /// </summary>
    public static readonly BindableProperty ShowTitleProperty =
        BindableProperty.Create(nameof(ShowTitle), typeof(bool), typeof(SettingsInfoCard), true);

    /// <summary>
    /// Initializes a settings card and its XAML layout.
    /// </summary>
    public SettingsInfoCard()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Gets or sets the section heading displayed above the body content.
    /// </summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// Gets or sets the view displayed inside the card below its heading.
    /// </summary>
    public View? Body
    {
        get => (View?)GetValue(BodyProperty);
        set => SetValue(BodyProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the card's heading is displayed.
    /// </summary>
    public bool ShowTitle
    {
        get => (bool)GetValue(ShowTitleProperty);
        set => SetValue(ShowTitleProperty, value);
    }
}
