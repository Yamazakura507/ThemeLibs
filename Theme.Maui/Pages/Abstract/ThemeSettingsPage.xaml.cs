using Theme.Maui.Services;

namespace Theme.Maui.Pages.Abstract;

/// <summary>
/// Convenience base for pages that load the persisted theme on entry.
/// </summary>
public abstract partial class ThemeSettingsPage : ThemePage
{
    /// <summary>
    /// Initializes the settings base page and loads the currently persisted theme profile.
    /// </summary>
    protected ThemeSettingsPage()
    {
        InitializeComponent();

        LoadSavedTheme();
    }
}
