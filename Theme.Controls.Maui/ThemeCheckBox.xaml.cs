using Theme.Controls.Maui.Enums;

namespace Theme.Controls.Maui;

/// <summary>
/// Accessible, theme-aware checkbox composed from XAML and bindable state.
/// </summary>
public sealed partial class ThemeCheckBox : ContentView
{
    /// <summary>
    /// Identifies the <see cref="IsChecked"/> bindable property.
    /// </summary>
    public static readonly BindableProperty IsCheckedProperty =
        BindableProperty.Create(
            nameof(IsChecked),
            typeof(bool),
            typeof(ThemeCheckBox),
            false,
            BindingMode.TwoWay,
            propertyChanged: Refresh);

    /// <summary>
    /// Identifies the <see cref="Text"/> bindable property.
    /// </summary>
    public static readonly BindableProperty TextProperty =
        BindableProperty.Create(
            nameof(Text),
            typeof(string),
            typeof(ThemeCheckBox),
            string.Empty,
            propertyChanged: Refresh);

    /// <summary>
    /// Identifies the <see cref="Variant"/> bindable property.
    /// </summary>
    public static readonly BindableProperty VariantProperty =
        BindableProperty.Create(
            nameof(Variant),
            typeof(ThemeControlVariant),
            typeof(ThemeCheckBox),
            ThemeControlVariant.Rounded,
            propertyChanged: Refresh);

    /// <summary>
    /// Initializes the checkbox.
    /// </summary>
    public ThemeCheckBox()
    {
        InitializeComponent();

        TapGestureRecognizer tap = new();
        tap.Tapped += (_, _) => IsChecked = !IsChecked;

        GestureRecognizers.Add(tap);
        Update();
    }

    /// <summary>
    /// Gets or sets whether the checkbox is checked.
    /// </summary>
    public bool IsChecked
    {
        get => (bool)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>
    /// Gets or sets the text displayed next to the checkbox.
    /// </summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>
    /// Gets or sets the visual style variant.
    /// </summary>
    public ThemeControlVariant Variant
    {
        get => (ThemeControlVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>
    /// Occurs when the checked state changes.
    /// </summary>
    public event EventHandler<bool>? CheckedChanged;

    /// <summary>
    /// Refreshes the checkbox colors and visual treatment after shared theme resources change.
    /// </summary>
    public void RefreshAppearance() => Update();

    private static void Refresh(BindableObject bindable, object oldValue, object newValue)
    {
        ThemeCheckBox checkBox = (ThemeCheckBox)bindable;

        checkBox.Update();

        if (oldValue is bool oldChecked && newValue is bool newChecked && oldChecked != newChecked) checkBox.CheckedChanged?.Invoke(checkBox, newChecked);
    }

    private void Update()
    {
        if (label is null) return;

        label.Text = Text;

        SemanticProperties.SetDescription(this, string.IsNullOrWhiteSpace(Text)
            ? (IsChecked ? "Checked" : "Not checked")
            : $"{Text}: {(IsChecked ? "checked" : "not checked")}");
        SemanticProperties.SetHint(this, "Activate to change the checked state.");

        mark.Text = IsChecked ? "✓" : string.Empty;

        Color accent = GetThemeColor("Theme.Colors.Accent", Color.FromArgb("#8B7CFF"));
        Color border = GetThemeColor("Theme.Colors.ControlBorder", accent);
        Color controlText = GetThemeColor("Theme.Colors.ControlText", Colors.White);

        switch (Variant)
        {
            case ThemeControlVariant.Minimal:
                box.Background = IsChecked
                    ? new SolidColorBrush(accent.WithAlpha(0.16f))
                    : Brush.Transparent;
                box.Stroke = accent.WithAlpha(0.58f);
                mark.TextColor = accent;
                break;
            case ThemeControlVariant.Glass:
                box.Background = IsChecked
                    ? new SolidColorBrush(Colors.White.WithAlpha(0.16f))
                    : Brush.Transparent;
                box.Stroke = Colors.White.WithAlpha(0.62f);
                mark.TextColor = Colors.White;
                break;
            case ThemeControlVariant.Candy:
                box.Background = IsChecked
                    ? Application.Current?.Resources.TryGetValue("Theme.Brushes.Control", out object? candyBrush) == true && candyBrush is Brush brush
                        ? brush
                        : new SolidColorBrush(accent.WithAlpha(0.3f))
                    : Brush.Transparent;
                box.Stroke = Colors.White.WithAlpha(0.72f);
                mark.TextColor = controlText;
                break;
            default:
                box.Background = IsChecked
                    ? new SolidColorBrush(accent.WithAlpha(0.22f))
                    : Brush.Transparent;
                box.Stroke = border;
                mark.TextColor = controlText;
                break;
        }

        label.TextColor = GetThemeColor("Theme.Colors.Text", Color.FromArgb("#F4F7FF"));
    }

    private static Color GetThemeColor(string key, Color fallback) => 
        Application.Current?.Resources.TryGetValue(key, out object? value) == true && value is Color color ? color : fallback;
}
