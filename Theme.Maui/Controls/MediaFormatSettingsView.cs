using Microsoft.Maui.Controls.Shapes;
using Theme.Maui.Services;

namespace Theme.Maui.Controls;

/// <summary>
/// Compact media-format card with a configurable allow-list of file extensions.
/// </summary>
public sealed class MediaFormatSettingsView : Border
{
    private readonly Label summary;

    public event EventHandler? EditRequested;
    public event Action<string>? SummaryChanged;

    public string SummaryText => summary.Text ?? string.Empty;

    public void RequestEdit() => EditRequested?.Invoke(this, EventArgs.Empty);

    public MediaFormatSettingsView(string title, string icon, IEnumerable<string> extensions)
    {
        Padding = new Thickness(12, 10);
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = 16 };

        SettingsVisuals.ApplySurface(this);

        summary = new Label
        {
            FontSize = 10,
            LineBreakMode = LineBreakMode.TailTruncation,
            VerticalOptions = LayoutOptions.Center
        };

        SettingsVisuals.ApplyMuted(summary);

        Grid layout = new()
        {
            ColumnDefinitions = new ColumnDefinitionCollection { new(36), new(GridLength.Star) },
            ColumnSpacing = 10
        };
        Border iconPlate = new()
        {
            WidthRequest = 34,
            HeightRequest = 34,
            Padding = 7,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 11 },
            Content = new SettingsIconView(icon, Color.FromArgb("#B8C6E2"))
        };

        SettingsVisuals.ApplySurface(iconPlate, elevated: true);

        VerticalStackLayout labels = new() 
        { 
            Spacing = 2, 
            VerticalOptions = LayoutOptions.Center 
        };

        labels.Children.Add(new Label { Text = title, FontSize = 12, FontAttributes = FontAttributes.Bold });
        labels.Children.Add(summary);
        layout.Add(iconPlate, 0, 0);
        layout.Add(labels, 1, 0);

        Content = layout;

        GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(RequestEdit)
        });

        SetExtensions(extensions);
    }

    public void SetExtensions(IEnumerable<string> extensions)
    {
        string[] values = extensions
            .Select(value => value.Trim().TrimStart('.').ToLowerInvariant())
            .Where(value => value.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        summary.Text = values.Length == 0 ? "Форматы не заданы" : string.Join("  ·  ", values.Select(value => "." + value));

        SummaryChanged?.Invoke(summary.Text);
    }
}
