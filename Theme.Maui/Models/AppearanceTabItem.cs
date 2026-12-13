using ThemeCoreLib.Enums;

namespace Theme.Maui.Models
{
    internal sealed record AppearanceTabItem(
        string Key,
        string Title,
        string Icon,
        ThemeBackgroundKind Kind,
        bool IsSelected);
}
