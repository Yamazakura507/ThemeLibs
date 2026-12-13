using Theme.Maui.Models.Drawables;

namespace Theme.Maui.Controls;

/// <summary>
/// Renders scalable vector icons used by settings navigation, tabs, and effect cards.
/// </summary>
public sealed partial class SettingsIconView : GraphicsView
{
    /// <summary>
    /// Identifies the <see cref="IconName"/> bindable property.
    /// </summary>
    public static readonly BindableProperty IconNameProperty =
        BindableProperty.Create(nameof(IconName), typeof(string), typeof(SettingsIconView), string.Empty, propertyChanged: OnAppearanceChanged);

    /// <summary>
    /// Identifies the <see cref="IconColor"/> bindable property.
    /// </summary>
    public static readonly BindableProperty IconColorProperty =
        BindableProperty.Create(nameof(IconColor), typeof(Color), typeof(SettingsIconView), Color.FromArgb("#9AA8C7"), propertyChanged: OnAppearanceChanged);

    /// <summary>
    /// Initializes an icon view with its default appearance.
    /// </summary>
    public SettingsIconView()
    {
        InitializeComponent();

        UpdateDrawable();

        WidthRequest = 24;
        HeightRequest = 24;
        InputTransparent = true;
    }

    /// <summary>
    /// Initializes an icon view with the specified icon and optional color.
    /// </summary>
    /// <param name="name">Name of the icon glyph to render.</param>
    /// <param name="color">Optional icon color. The default muted theme color is used when omitted.</param>
    public SettingsIconView(string name, Color? color = null) : this()
    {
        IconName = name;

        if (color is not null) IconColor = color;
    }

    /// <summary>
    /// Gets or sets the name of the vector icon glyph.
    /// </summary>
    public string IconName
    {
        get => (string)GetValue(IconNameProperty);
        set => SetValue(IconNameProperty, value);
    }

    /// <summary>
    /// Gets or sets the icon color.
    /// </summary>
    public Color IconColor
    {
        get => (Color)GetValue(IconColorProperty);
        set => SetValue(IconColorProperty, value);
    }

    private static void OnAppearanceChanged(BindableObject bindable, object oldValue, object newValue) => ((SettingsIconView)bindable).UpdateDrawable();

    private void UpdateDrawable() => Drawable = new SettingsIconDrawable(IconName, IconColor);
}
