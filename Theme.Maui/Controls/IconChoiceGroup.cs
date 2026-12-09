using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;

namespace Theme.Maui.Controls;

/// <summary>
/// Compact icon-card selector used in place of native combo boxes.
/// </summary>
public sealed class IconChoiceGroup : ContentView
{
    private readonly string[] titles;
    private readonly string[] icons;
    private readonly List<Border> cards = [];
    private int selectedIndex = -1;

    public event Action<int>? SelectionChanged;

    public int SelectedIndex
    {
        get => selectedIndex;
        set
        {
            int normalized = value >= 0 && value < titles.Length ? value : -1;

            if (selectedIndex == normalized) return;

            selectedIndex = normalized;

            UpdateVisuals();
        }
    }

    public IconChoiceGroup(string[] optionTitles, string[] optionIcons, int columns = 4)
    {
        ArgumentNullException.ThrowIfNull(optionTitles);
        ArgumentNullException.ThrowIfNull(optionIcons);

        if (optionTitles.Length == 0 || optionTitles.Length != optionIcons.Length) throw new ArgumentException("Для каждого пункта требуется подпись и иконка.");

        titles = optionTitles.ToArray();
        icons = optionIcons.ToArray();
        FlexLayout layout = new()
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start,
            AlignItems = FlexAlignItems.Start
        };

        for (int i = 0; i < titles.Length; i++)
        {
            int index = i;

            VerticalStackLayout content = new()
            {
                Spacing = 5,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };

            SettingsIconView icon = new(icons[i]) 
            { 
                WidthRequest = 23, 
                HeightRequest = 23 
            };
            Label label = new()
            {
                Text = titles[i],
                FontSize = 9,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalOptions = LayoutOptions.Center,
                LineBreakMode = LineBreakMode.TailTruncation
            };

            label.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Text");
            content.Children.Add(icon);
            content.Children.Add(label);

            Border card = new()
            {
                WidthRequest = 78,
                HeightRequest = 66,
                Margin = new Thickness(0, 0, 6, 6),
                Padding = new Thickness(5, 6),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = content
            };

            card.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() =>
                {
                    SelectedIndex = index;
                    SelectionChanged?.Invoke(index);
                })
            });

            cards.Add(card);
            layout.Children.Add(card);
        }

        Content = layout;
        AutomationId = "IconChoiceGroup";

        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            bool selected = i == selectedIndex;

            cards[i].SetDynamicResource(Border.BackgroundProperty, selected ? "Theme.Brushes.SurfaceSelected" : "Theme.Brushes.Surface");
            cards[i].SetDynamicResource(Border.StrokeProperty, selected ? "Theme.Colors.Accent" : "Theme.Colors.Border");
        }
    }
}
