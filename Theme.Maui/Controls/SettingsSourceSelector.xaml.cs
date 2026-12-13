namespace Theme.Maui.Controls;

/// <summary>
/// A reusable media-source selector with an optional file-format settings row.
/// </summary>
public sealed partial class SettingsSourceSelector : ContentView
{
    /// <summary>
    /// Identifies the <see cref="FileName"/> bindable property.
    /// </summary>
    public static readonly BindableProperty FileNameProperty =
        BindableProperty.Create(nameof(FileName), typeof(string), typeof(SettingsSourceSelector), string.Empty);

    /// <summary>
    /// Identifies the <see cref="FileIcon"/> bindable property.
    /// </summary>
    public static readonly BindableProperty FileIconProperty =
        BindableProperty.Create(nameof(FileIcon), typeof(string), typeof(SettingsSourceSelector), "add_media.png");

    /// <summary>
    /// Identifies the <see cref="FormatSummary"/> bindable property.
    /// </summary>
    public static readonly BindableProperty FormatSummaryProperty =
        BindableProperty.Create(nameof(FormatSummary), typeof(string), typeof(SettingsSourceSelector), string.Empty);

    /// <summary>
    /// Identifies the <see cref="HasFormatSettings"/> bindable property.
    /// </summary>
    public static readonly BindableProperty HasFormatSettingsProperty =
        BindableProperty.Create(nameof(HasFormatSettings), typeof(bool), typeof(SettingsSourceSelector), false);

    /// <summary>
    /// Initializes the media-source selector and its XAML layout.
    /// </summary>
    public SettingsSourceSelector()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Gets or sets the file name or display text shown in the selector.
    /// </summary>
    public string FileName
    {
        get => (string)GetValue(FileNameProperty);
        set => SetValue(FileNameProperty, value);
    }

    /// <summary>
    /// Gets or sets the packaged image used as the selector icon.
    /// </summary>
    public string FileIcon
    {
        get => (string)GetValue(FileIconProperty);
        set => SetValue(FileIconProperty, value);
    }

    /// <summary>
    /// Gets or sets the human-readable summary of the accepted file formats.
    /// </summary>
    public string FormatSummary
    {
        get => (string)GetValue(FormatSummaryProperty);
        set => SetValue(FormatSummaryProperty, value);
    }

    /// <summary>
    /// Gets or sets whether the file-format settings row is visible.
    /// </summary>
    public bool HasFormatSettings
    {
        get => (bool)GetValue(HasFormatSettingsProperty);
        set => SetValue(HasFormatSettingsProperty, value);
    }

    /// <summary>
    /// Occurs when the user requests to choose a media source.
    /// </summary>
    public event EventHandler? ChooseRequested;

    /// <summary>
    /// Occurs when the user requests to edit the accepted file formats.
    /// </summary>
    public event EventHandler? FormatsEditRequested;

    private void OnChooseTapped(object? sender, TappedEventArgs e) => ChooseRequested?.Invoke(this, EventArgs.Empty);

    private void OnFormatsTapped(object? sender, TappedEventArgs e) => FormatsEditRequested?.Invoke(this, EventArgs.Empty);
}
