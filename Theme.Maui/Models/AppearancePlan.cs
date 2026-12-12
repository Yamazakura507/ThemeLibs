using ThemeCoreLib.Models;

namespace Theme.Maui.Models
{
    internal sealed record AppearancePlan((string Key, object Value)[] Resources, ThemeTextSettings Text, ThemeInterfaceSettings Interface);
}
