using Microsoft.Maui.Controls.Shapes;

namespace Theme.Maui.Controls;

/// <summary>
/// Compact icon-card selector used in place of native combo boxes.
/// </summary>
public sealed partial class IconChoiceGroup : ContentView
{
    private readonly List<SettingsTabItem> tabs = [];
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
            int normalized = value >= 0 && value < tabs.Count ? value : -1;

            if (selectedIndex == normalized) return;

            selectedIndex = normalized;
            UpdateVisuals();
        }
    }

    /// <summary>
    /// Initializes the icon choice group and prepares its selectable items.
    /// </summary>
    /// <param name="optionTitles">Display labels for the selectable options.</param>
    /// <param name="optionIcons">Vector icon names corresponding to each option title.</param>
    /// <param name="columns">Number of columns used to calculate the width of vertical option cards.</param>
    /// <param name="compactHorizontal">Uses a compact horizontal icon-and-title layout when enabled.</param>
    public IconChoiceGroup(string[] optionTitles, string[] optionIcons, int columns = 4, bool compactHorizontal = false)
    {
        ArgumentNullException.ThrowIfNull(optionTitles);
        ArgumentNullException.ThrowIfNull(optionIcons);

        if (optionTitles.Length == 0 || optionTitles.Length != optionIcons.Length) throw new ArgumentException("Для каждого пункта требуется подпись и иконка.");
        if (columns <= 0) throw new ArgumentOutOfRangeException(nameof(columns));

        InitializeComponent();

        for (int i = 0; i < optionTitles.Length; i++)
        {
            int index = i;
            SettingsTabItem tab = new()
            {
                Key = index.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Title = optionTitles[i],
                IconName = optionIcons[i],
                ContentOrientation = compactHorizontal ? StackOrientation.Horizontal : StackOrientation.Vertical,
                ContentSpacing = compactHorizontal ? 7 : 5,
                IconSize = compactHorizontal ? 18 : 23,
                TitleFontSize = compactHorizontal ? 11 : 9,
                TitleAlignment = compactHorizontal ? TextAlignment.Start : TextAlignment.Center,
                WidthRequest = compactHorizontal ? -1 : Math.Clamp(320d / columns, 56d, 120d),
                HeightRequest = compactHorizontal ? 40 : 66,
                Margin = compactHorizontal ? new Thickness(0, 0, 7, 0) : new Thickness(0, 0, 6, 6),
                Padding = compactHorizontal ? new Thickness(12, 9) : new Thickness(5, 6),
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                AutomationId = $"IconChoiceGroup-Option-{index}"
            };
            tab.Selected += (_, _) =>
            {
                SelectedIndex = index;

                SelectionChanged?.Invoke(index);
            };

            tabs.Add(tab);
            OptionsLayout.Children.Add(tab);
        }

        AutomationId = "IconChoiceGroup";

        UpdateVisuals();
    }

    private void UpdateVisuals()
    {
        for (int i = 0; i < tabs.Count; i++) tabs[i].IsSelected = i == selectedIndex;
    }
}
