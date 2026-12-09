using Theme.Maui.Models.Drawables;

namespace Theme.Maui.Controls;

/// <summary>
/// Small scalable vector icon set for settings navigation, tabs and effect cards.
/// </summary>
public sealed class SettingsIconView : GraphicsView
{
    private readonly SettingsIconDrawable drawable;

    public SettingsIconView(string name, Color? color = null)
    {
        drawable = new SettingsIconDrawable(name, color ?? Color.FromArgb("#9AA8C7"));
        Drawable = drawable;
        WidthRequest = 24;
        HeightRequest = 24;
        InputTransparent = true;
    }
}