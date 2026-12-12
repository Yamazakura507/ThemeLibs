namespace Theme.Maui.Services;

/// <summary>
/// Applies theme-backed resources to settings surfaces and text.
/// </summary>
internal static class SettingsVisuals
{
    /// <summary>
    /// Applies the shared theme surface style, including selected and elevated states, to a border.
    /// </summary>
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

    /// <summary>
    /// Applies the theme text color resource to a label.
    /// </summary>
    public static void ApplyText(Label label) => label.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Text");

    /// <summary>
    /// Applies the theme muted text color resource to a label.
    /// </summary>
    public static void ApplyMuted(Label label) => label.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Muted");

    /// <summary>
    /// Applies the theme accent text color resource to a label.
    /// </summary>
    public static void ApplyAccent(Label label) => label.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Accent");

    /// <summary>
    /// Applies the theme success text color resource to a label.
    /// </summary>
    public static void ApplySuccess(Label label) => label.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Success");
}
