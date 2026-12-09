using Microsoft.Maui.Controls.Shapes;
using Theme.Controls.Maui.Enums;

namespace Theme.Controls.Maui;

public sealed class ThemeCheckBox : ContentView
{
    public static readonly BindableProperty IsCheckedProperty = 
        BindableProperty.Create(
            nameof(IsChecked),
            typeof(bool),
            typeof(ThemeCheckBox),
            false,
            BindingMode.TwoWay,
            propertyChanged:Refresh);
    public static readonly BindableProperty TextProperty = 
        BindableProperty.Create(
            nameof(Text),
            typeof(string),
            typeof(ThemeCheckBox),
            string.Empty,
            propertyChanged:Refresh);
    public static readonly BindableProperty VariantProperty = 
        BindableProperty.Create(
            nameof(Variant),
            typeof(ThemeControlVariant),
            typeof(ThemeCheckBox),
            ThemeControlVariant.Rounded,
            propertyChanged:Refresh);

    readonly Border box;
    readonly Label mark, label;

    public ThemeCheckBox()
    {
        mark = new Label
        {
            Text = "✓",
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            HorizontalTextAlignment = TextAlignment.Center,
            VerticalTextAlignment = TextAlignment.Center
        };
        label = new Label
        {
            FontSize = 13,
            VerticalTextAlignment = TextAlignment.Center
        };
        box = new Border
        {
            WidthRequest = 22,
            HeightRequest = 22,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle 
            {
                CornerRadius = 6
            },
            Padding = 0,
            Content = mark
        };
        
        Content = new HorizontalStackLayout
        {
            Spacing = 9,
            Children = { box, label }
        };

        TapGestureRecognizer tap = new ();
        
        tap.Tapped += (_,_) => IsChecked = !IsChecked;

        GestureRecognizers.Add(tap);
        Update();
    }

    public bool IsChecked
    { 
        get => (bool)GetValue(IsCheckedProperty); 
        set => SetValue(IsCheckedProperty, value);
    }

    public string Text
    { 
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public ThemeControlVariant Variant
    {
        get => (ThemeControlVariant)GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    public event EventHandler<bool>? CheckedChanged;

    static void Refresh(BindableObject b,object o,object n)
    {
        ThemeCheckBox c = (ThemeCheckBox)b;
        
        c.Update();
        
        if(o is bool a && n is bool v && a != v) c.CheckedChanged?.Invoke(c, v);
    }

    void Update()
    {
        if(label is null) return;
        
        label.Text = Text;
        mark.Text = IsChecked ? "✓" : "";
        
        box.Background = IsChecked  ? new SolidColorBrush(Color.FromArgb("#287C8CFF")) : Brush.Transparent;
        box.Stroke = Variant == ThemeControlVariant.Glass ? Color.FromArgb("#7C8CFF") : Color.FromArgb("#66758D");
        mark.TextColor = Color.FromArgb("#AAB8FF");
    }
}