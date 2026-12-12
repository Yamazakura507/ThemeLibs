using Theme.Maui.Services;

namespace Theme.Maui.Pages.Abstract;

/// <summary>
/// Convenience base for pages that load the persisted theme on entry.
/// </summary>
public abstract partial class ThemeSettingsPage : ThemePage
{
    /// <summary>
    /// Executes the theme settings page operation.
    /// </summary>
    protected ThemeSettingsPage()
    {
        InitializeComponent();

        LoadSavedTheme();
    }
}
