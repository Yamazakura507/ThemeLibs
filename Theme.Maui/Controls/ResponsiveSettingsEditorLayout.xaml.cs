namespace Theme.Maui.Controls;

/// <summary>
/// Hosts a preview and its settings in two columns on wide screens and a vertical stack on compact screens.
/// The visual structure and slots are declared in XAML; code-behind only switches responsive grid state.
/// </summary>
public sealed partial class ResponsiveSettingsEditorLayout : ContentView
{
    private bool isCompact;

    /// <summary>
    /// Initializes the responsive preview/settings layout.
    /// </summary>
    public ResponsiveSettingsEditorLayout()
    {
        InitializeComponent();

        HorizontalOptions = LayoutOptions.Center;
    }

    /// <summary>
    /// Gets or sets the preview content.
    /// </summary>
    public View? PreviewContent
    {
        get => PreviewHost.Content;
        set => PreviewHost.Content = value;
    }

    /// <summary>
    /// Gets or sets the settings content.
    /// </summary>
    public View? SettingsContent
    {
        get => SettingsHost.Content;
        set => SettingsHost.Content = value;
    }

    /// <summary>
    /// Updates the column/row arrangement when the available width crosses the compact breakpoint.
    /// </summary>
    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        if (width <= 0) return;

        bool compact = width < 860;

        if (compact == isCompact) return;

        isCompact = compact;

        if (compact)
        {
            LayoutRoot.ColumnDefinitions[0].Width = GridLength.Star;
            LayoutRoot.ColumnDefinitions[1].Width = new GridLength(0);
            LayoutRoot.RowDefinitions[0].Height = GridLength.Auto;
            LayoutRoot.RowDefinitions[1].Height = GridLength.Auto;

            Grid.SetRow(PreviewHost, 0);
            Grid.SetColumn(PreviewHost, 0);
            Grid.SetRow(SettingsHost, 1);
            Grid.SetColumn(SettingsHost, 0);
        }
        else
        {
            LayoutRoot.ColumnDefinitions[0].Width = new GridLength(1.15, GridUnitType.Star);
            LayoutRoot.ColumnDefinitions[1].Width = new GridLength(0.95, GridUnitType.Star);
            LayoutRoot.RowDefinitions[0].Height = GridLength.Auto;
            LayoutRoot.RowDefinitions[1].Height = new GridLength(0);

            Grid.SetRow(PreviewHost, 0);
            Grid.SetColumn(PreviewHost, 0);
            Grid.SetRow(SettingsHost, 0);
            Grid.SetColumn(SettingsHost, 1);
        }
    }
}
