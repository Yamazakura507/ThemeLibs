namespace Theme.Maui.Controls;

/// <summary>
/// Presents the video trim timeline with its heading and usage guidance.
/// </summary>
public sealed partial class SettingsTrimEditor : ContentView
{
    /// <summary>
    /// Initializes the trim editor and its XAML layout.
    /// </summary>
    public SettingsTrimEditor()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Gets the timeline control used to edit the playback range.
    /// </summary>
    public VideoTrimTimelineView Timeline => TimelineView;
}
