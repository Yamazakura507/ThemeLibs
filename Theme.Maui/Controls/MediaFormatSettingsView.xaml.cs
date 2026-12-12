using Microsoft.Maui.Controls.Shapes;
using Theme.Maui.Services;

namespace Theme.Maui.Controls;

/// <summary>
/// Compact, tappable media-format card with a configurable extension allow-list.
/// </summary>
public sealed partial class MediaFormatSettingsView : Border
{
    private Label summary = null!;

    /// <summary>
    /// Occurs when the card requests editing of its accepted formats.
    /// </summary>
    public event EventHandler? EditRequested;
    /// <summary>
    /// Occurs after the displayed extension summary changes.
    /// </summary>
    public event Action<string>? SummaryChanged;

    /// <summary>
    /// Gets the currently displayed extension summary.
    /// </summary>
    public string SummaryText => summary.Text ?? string.Empty;

    /// <summary>
    /// Raises the <see cref="EditRequested"/> event.
    /// </summary>
    public void RequestEdit() => EditRequested?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Creates a media-format card.
    /// </summary>
    /// <param name="title">Card title.</param>
    /// <param name="icon">Name of the settings icon to render.</param>
    /// <param name="extensions">Allowed file extensions.</param>
    public MediaFormatSettingsView(string title, string icon, IEnumerable<string> extensions)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(icon);
        ArgumentNullException.ThrowIfNull(extensions);

        InitializeComponent();

        summary = SummaryLabel;
        TitleLabel.Text = title;
        IconPlate.Content = new SettingsIconView(icon, Color.FromArgb("#B8C6E2"));
        Padding = new Thickness(12, 10);
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = 16 };

        SettingsVisuals.ApplySurface(this);
        SettingsVisuals.ApplyMuted(summary);
        SettingsVisuals.ApplySurface(IconPlate, elevated: true);

        GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(RequestEdit)
        });

        SetExtensions(extensions);
    }

    /// <summary>
    /// Replaces the accepted extensions and refreshes the summary.
    /// </summary>
    /// <param name="extensions">File extensions, with or without a leading period.</param>
    public void SetExtensions(IEnumerable<string> extensions)
    {
        ArgumentNullException.ThrowIfNull(extensions);
        string[] values = extensions
            .Where(static value => !string.IsNullOrWhiteSpace(value))
            .Select(static value => value.Trim().TrimStart('.').ToLowerInvariant())
            .Where(static value => value.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        summary.Text = values.Length == 0 ? "Форматы не заданы" : string.Join("  ·  ", values.Select(value => "." + value));

        SummaryChanged?.Invoke(summary.Text);
    }
}
