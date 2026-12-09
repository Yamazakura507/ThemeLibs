using Theme.Maui.Services;

namespace Theme.Maui.Pages.Abstract;

/// <summary>
/// Convenience base for pages that load the persisted theme on entry.
/// </summary>
public abstract class ThemeSettingsPage : ThemePage
{
    protected ThemeSettingsPage() => LoadSavedTheme();
}
