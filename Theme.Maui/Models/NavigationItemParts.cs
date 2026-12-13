using Theme.Maui.Controls;

namespace Theme.Maui.Models;

/// <summary>
/// Holds the XAML navigation item and the visual elements resized during sidebar animation.
/// </summary>
internal sealed record NavigationItemParts(
    SettingsNavigationItem Surface,
    Grid Content,
    Border IconSurface,
    VerticalStackLayout Labels);
