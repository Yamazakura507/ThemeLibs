namespace Theme.Maui.Services;

/// <summary>
/// Applies theme-backed resources to settings surfaces and text.
/// </summary>
internal static class SettingsVisuals
{
    public static void ApplySurface(Border border, bool selected = false, bool elevated = false)
    {
        ArgumentNullException.ThrowIfNull(border);

        border.SetDynamicResource(Border.BackgroundProperty, selected 
            ? "Theme.Brushes.SurfaceSelected" 
            : elevated 
                ? "Theme.Brushes.SurfaceElevated" 
                : "Theme.Brushes.Surface");
        border.SetDynamicResource(Border.StrokeProperty, selected ? "Theme.Colors.Accent" : "Theme.Colors.Border");
    }

    public static void ApplyText(Label label) => label.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Text");

    public static void ApplyMuted(Label label) => label.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Muted");

    public static void ApplyAccent(Label label) => label.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Accent");

    public static void ApplySuccess(Label label) => label.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Success");
}
