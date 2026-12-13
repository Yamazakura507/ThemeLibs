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
    /// Identifies the <see cref="Description"/> bindable property.
    /// </summary>
    public static readonly BindableProperty DescriptionProperty =
        BindableProperty.Create(nameof(Description), typeof(string), typeof(SettingsSourceSelector), "Нажмите на карточку, чтобы открыть выбор файла");

    /// <summary>
    /// Identifies the <see cref="ShowFormatSummary"/> bindable property.
    /// </summary>
    public static readonly BindableProperty ShowFormatSummaryProperty =
        BindableProperty.Create(nameof(ShowFormatSummary), typeof(bool), typeof(SettingsSourceSelector), false);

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
    /// Gets or sets the descriptive text shown below the file title.
    /// </summary>
    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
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
    /// Gets or sets whether a format summary is visible. This can be used without enabling format editing.
    /// </summary>
    public bool ShowFormatSummary
    {
        get => (bool)GetValue(ShowFormatSummaryProperty);
        set => SetValue(ShowFormatSummaryProperty, value);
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

    private void OnFormatsTapped(object? sender, TappedEventArgs e)
    {
        if (HasFormatSettings) FormatsEditRequested?.Invoke(this, EventArgs.Empty);
    }
}
