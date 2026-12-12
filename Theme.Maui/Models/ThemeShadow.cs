namespace Theme.Maui.Models;

/// <summary>
/// Creates a distinct Shadow instance for every visual element.
/// Shadow derives from Element and must not be shared between controls through a resource.
/// </summary>
public static class ThemeShadow
{
    /// <summary>
    /// Identifies the bindable property associated with IsEnabled.
    /// </summary>
    public static readonly BindableProperty IsEnabledProperty = BindableProperty.CreateAttached(
        "IsEnabled",
        typeof(bool),
        typeof(ThemeShadow),
        false,
        propertyChanged: OnShadowSettingChanged);

    /// <summary>
    /// Identifies the bindable property associated with Strength.
    /// </summary>
    public static readonly BindableProperty StrengthProperty = BindableProperty.CreateAttached(
        "Strength",
        typeof(float),
        typeof(ThemeShadow),
        0.5f,
        propertyChanged: OnShadowSettingChanged);

    /// <summary>
    /// Gets whether the attached element has the theme shadow effect enabled.
    /// </summary>
    public static bool GetIsEnabled(BindableObject target) => (bool)target.GetValue(IsEnabledProperty);

    /// <summary>
    /// Sets whether the attached element uses the theme shadow effect.
    /// </summary>
    public static void SetIsEnabled(BindableObject target, bool value) => target.SetValue(IsEnabledProperty, value);

    /// <summary>
    /// Gets the shadow strength configured for the attached element.
    /// </summary>
    public static float GetStrength(BindableObject target) => (float)target.GetValue(StrengthProperty);

    /// <summary>
    /// Sets the shadow strength for the attached element.
    /// </summary>
    public static void SetStrength(BindableObject target, float value) => target.SetValue(StrengthProperty, value);

    private static void OnShadowSettingChanged(BindableObject bindable, object oldValue, object newValue)
    {
        if (bindable is not VisualElement element) return;
        if (OperatingSystem.IsWindows())
        {
            if (element.Shadow is not null) element.Shadow = null!;

            return;
        }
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
