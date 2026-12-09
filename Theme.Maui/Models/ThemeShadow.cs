namespace Theme.Maui.Models;

/// <summary>
/// Creates a distinct Shadow instance for every visual element.
/// Shadow derives from Element and must not be shared between controls through a resource.
/// </summary>
public static class ThemeShadow
{
    public static readonly BindableProperty IsEnabledProperty = BindableProperty.CreateAttached(
        "IsEnabled",
        typeof(bool),
        typeof(ThemeShadow),
        false,
        propertyChanged: OnShadowSettingChanged);

    public static readonly BindableProperty StrengthProperty = BindableProperty.CreateAttached(
        "Strength",
        typeof(float),
        typeof(ThemeShadow),
        0.5f,
        propertyChanged: OnShadowSettingChanged);

    public static bool GetIsEnabled(BindableObject target) => (bool)target.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(BindableObject target, bool value) => target.SetValue(IsEnabledProperty, value);

    public static float GetStrength(BindableObject target) => (float)target.GetValue(StrengthProperty);

    public static void SetStrength(BindableObject target, float value) => target.SetValue(StrengthProperty, value);

    private static void OnShadowSettingChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not VisualElement element) return;
        if (!GetIsEnabled(element))
        {
            element.Shadow = null!;

            return;
        }

        float strength = Math.Clamp(GetStrength(element), 0f, 1f);

        element.Shadow = new Shadow
        {
            Brush = new SolidColorBrush(Colors.Black),
            Offset = new Point(0, 3f + 9f * strength),
            Radius = 4f + 12f * strength,
            Opacity = 0.08f + 0.28f * strength
        };
    }
}
