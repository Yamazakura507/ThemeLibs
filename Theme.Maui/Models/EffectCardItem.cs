using ThemeCoreLib.Enums;

namespace Theme.Maui.Models
{
    internal sealed record EffectCardItem(
        ThemeEffectTarget Target,
        ThemeEffectKind Kind,
        bool IsNone,
        string IconName,
        string Title,
        bool IsEffectEnabled,
        bool IsSelected,
        string AutomationId);
}
