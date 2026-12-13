using ThemeCoreLib.Enums;

namespace Theme.Maui.Models
{
    internal sealed record EffectTabItem(
        ThemeEffectTarget Target,
        ThemeEffectKind Kind,
        string Key,
        string Title,
        string IconName,
        bool IsSelected,
        string AutomationId);
}
