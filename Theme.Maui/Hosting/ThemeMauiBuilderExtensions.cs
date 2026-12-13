using Microsoft.Maui.Hosting;
using Theme.Maui.Controls;

namespace Theme.Maui.Hosting;

/// <summary>
/// Registers the platform-native handlers required by Theme.Maui controls.
/// </summary>
public static class ThemeMauiBuilderExtensions
{
    /// <summary>
    /// Registers the Theme.Maui native control handlers for the current target platform.
    /// </summary>
    /// <param name="builder">The MAUI application builder.</param>
    /// <returns>The same builder for fluent application configuration.</returns>
    public static MauiAppBuilder UseThemeMaui(this MauiAppBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ConfigureMauiHandlers(handlers =>
        {
            handlers.AddHandler<ThemeVideoView, ThemeVideoViewHandler>();
        });

        return builder;
    }
}
