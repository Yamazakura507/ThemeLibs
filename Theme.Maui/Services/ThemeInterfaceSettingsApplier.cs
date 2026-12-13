using Microsoft.Maui.Controls.Shapes;
using Theme.Controls.Maui;
using Theme.Controls.Maui.Enums;
using Theme.Maui.Controls;
using Theme.Maui.Models;
using ThemeCoreLib.Models;

namespace Theme.Maui.Services;

/// <summary>
/// Applies interface-level metrics, control variants and depth treatment to loaded application views.
/// </summary>
internal static class ThemeInterfaceSettingsApplier
{
    internal static void Apply(this ThemeInterfaceSettings source)
    {
        Application? application = Application.Current;

        if (application is null) return;

        ThemeInterfaceSettings settings = source.Normalize();
        ThemeControlVariant variant = (ThemeControlVariant)settings.ControlVariant;
        double radius = settings.CornerRadius;

        foreach (Window window in application.Windows)
        {
            if (window.Page is not VisualElement root) continue;

            root.ApplyToElement(variant, radius, settings.DepthEnabled, settings.DepthStrength);

            foreach (VisualElement element in root.GetVisualTreeDescendants().OfType<VisualElement>())
                element.ApplyToElement(variant, radius, settings.DepthEnabled, settings.DepthStrength);
        }
    }

    private static void ApplyToElement(this VisualElement element, ThemeControlVariant variant, double radius, bool depthEnabled, float depthStrength)
    {
        switch (element)
        {
            case SettingsToggleCard toggleCard:
                toggleCard.Variant = variant;

                toggleCard.ApplyBorder(radius, depthEnabled, depthStrength);
                break;
            case SettingsSliderCard sliderCard:
                sliderCard.Variant = variant;

                sliderCard.ApplyBorder(radius, depthEnabled, depthStrength);
                break;
            case Border border:
                border.ApplyBorder(radius, depthEnabled, depthStrength);
                break;
            case Button button:
                button.CornerRadius = (int)Math.Round(radius);

                button.SetDynamicResource(Button.BorderColorProperty, "Theme.Colors.ControlBorder");
                button.SetDynamicResource(Button.BorderWidthProperty, "Theme.Metrics.ControlBorderThickness");
                button.ApplyDepth(depthEnabled, depthStrength);
                break;
#pragma warning disable CS0618 // Keep styling legacy Frame instances supplied by consuming applications.
            case Frame frame:
                frame.CornerRadius = (float)radius;
                frame.ApplyDepth(depthEnabled, depthStrength);
                break;
#pragma warning restore CS0618
            case ThemeCheckBox checkBox:
                checkBox.Variant = variant;
                break;
            case ThemeSlider slider:
                slider.Variant = variant;
                break;
        }
    }

    private static void ApplyBorder(this Border border, double radius, bool depthEnabled, float depthStrength)
    {
        if (border.StrokeShape is RoundRectangle shape) shape.CornerRadius = new CornerRadius(radius);

        border.SetDynamicResource(Border.StrokeProperty, "Theme.Brushes.DepthBorder");
        border.SetDynamicResource(Border.StrokeThicknessProperty, "Theme.Metrics.BorderThickness");
        border.ApplyDepth(depthEnabled, depthStrength);
    }

    private static void ApplyDepth(this VisualElement element, bool enabled, float strength)
    {
        ThemeShadow.SetIsEnabled(element, enabled);
        ThemeShadow.SetStrength(element, strength);
    }
}
