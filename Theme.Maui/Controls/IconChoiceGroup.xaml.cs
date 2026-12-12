using Microsoft.Maui.Controls.Shapes;

namespace Theme.Maui.Controls;

/// <summary>
/// Compact icon-card selector used in place of native combo boxes.
/// </summary>
public sealed partial class IconChoiceGroup : ContentView
{
    private readonly string[] titles;
    private readonly string[] icons;
    private readonly List<Border> cards = [];
    private int selectedIndex = -1;

    /// <summary>
    /// Occurs after the user selects an option.
    /// </summary>
    public event Action<int>? SelectionChanged;

    /// <summary>
    /// Gets or sets the selected option index, or -1 when no option is selected.
    /// </summary>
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

    /// <summary>
    /// Executes the icon choice group operation.
    /// </summary>
    public IconChoiceGroup(string[] optionTitles, string[] optionIcons, int columns = 4, bool compactHorizontal = false)
    {
        ArgumentNullException.ThrowIfNull(optionTitles);
        ArgumentNullException.ThrowIfNull(optionIcons);

        if (optionTitles.Length == 0 || optionTitles.Length != optionIcons.Length) throw new ArgumentException("Для каждого пункта требуется подпись и иконка.");
        if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));

        InitializeComponent();

        titles = optionTitles.ToArray();
        icons = optionIcons.ToArray();
        FlexLayout layout = OptionsLayout;

        for (int i = 0; i < titles.Length; i++)
        {
            int index = i;
            View content;
            double cardWidth;
            double cardHeight;
            Thickness cardMargin;
            Thickness cardPadding;

            SettingsIconView icon = new(icons[i])
            {
                WidthRequest = compactHorizontal ? 18 : 23,
                HeightRequest = compactHorizontal ? 18 : 23
            };
            Label label = new()
            {
                Text = titles[i],
                FontSize = compactHorizontal ? 11 : 9,
                HorizontalTextAlignment = compactHorizontal ? TextAlignment.Start : TextAlignment.Center,
                VerticalOptions = LayoutOptions.Center,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 1
            };

            label.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Text");

            if (compactHorizontal)
            {
                HorizontalStackLayout row = new()
                {
                    Spacing = 7,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                };

                row.Children.Add(icon);
                row.Children.Add(label);

                content = row;
                cardWidth = -1;
                cardHeight = 40;
                cardMargin = new Thickness(0, 0, 7, 0);
                cardPadding = new Thickness(12, 9);
            }
            else
            {
                VerticalStackLayout column = new()
                {
                    Spacing = 5,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                };
                column.Children.Add(icon);
                column.Children.Add(label);
                content = column;
                cardWidth = Math.Clamp(320d / columns, 56d, 120d);
                cardHeight = 66;
                cardMargin = new Thickness(0, 0, 6, 6);
                cardPadding = new Thickness(5, 6);
            }

            Border card = new()
            {
                WidthRequest = cardWidth,
                HeightRequest = cardHeight,
                Margin = cardMargin,
                Padding = cardPadding,
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                Content = content
            };

            global::Theme.Maui.Models.ThemeShadow.SetIsEnabled(card, false);
            card.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() =>
                {
                    SelectedIndex = index;
                    SelectionChanged?.Invoke(index);
                })
            });
            SemanticProperties.SetDescription(card, titles[i]);
            SemanticProperties.SetHint(card, "Activate to select this option.");
            cards.Add(card);
            layout.Children.Add(card);
        }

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
