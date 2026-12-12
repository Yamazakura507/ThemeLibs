using Microsoft.Maui.Controls.Shapes;
using ThemeCoreLib.Models;

namespace Theme.Maui.Controls;

/// <summary>
/// Shared Real Live switch and update-interval control.
/// </summary>
public sealed partial class RealLiveSettingsView : Border
{
    private ThemeProfile profile;
    private bool refreshing;

    /// <summary>
    /// Occurs when the user changes the Real Live settings.
    /// </summary>
    public event Action<ThemeProfile>? ProfileChanged;

    /// <summary>
    /// Creates the settings card and initializes it from a theme profile.
    /// </summary>
    /// <param name="initialProfile">Profile supplying the initial enabled state and interval.</param>
    public RealLiveSettingsView(ThemeProfile initialProfile)
    {
        InitializeComponent();

        profile = (initialProfile ?? ThemeProfile.Default).Normalize();
        StrokeShape = new RoundRectangle { CornerRadius = 14 };

        SetDynamicResource(Border.BackgroundProperty, "Theme.Brushes.SurfaceElevated");
        SetDynamicResource(Border.StrokeProperty, "Theme.Colors.Border");
        TitleLabel.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Text");
        SubtitleLabel.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Muted");
        IntervalTitleLabel.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Muted");
        intervalValue.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Muted");

        intervalSlider.Minimum = GetMinimumRefreshInterval(profile);
        enabledSwitch.IsToggled = profile.RealLiveEnabled;
        intervalSlider.Value = Math.Max(intervalSlider.Minimum, profile.RealLiveRefreshMilliseconds);
        intervalSlider.IsEnabled = enabledSwitch.IsToggled;
        intervalValue.Text = ((int)intervalSlider.Value) + " ms";

        enabledSwitch.Toggled += (_, e) =>
        {
            if (refreshing) return;

            intervalSlider.IsEnabled = e.Value;

            Publish();
        };
        intervalSlider.ValueChanged += (_, e) =>
        {
            if (refreshing) return;

            int value = (int)Math.Round(e.NewValue / 50d) * 50;
            intervalValue.Text = value + " ms";

            Publish(value);
        };
    }

    /// <summary>
    /// Refreshes the controls from an externally updated profile.
    /// </summary>
    /// <param name="value">The latest profile state.</param>
    public void Refresh(ThemeProfile value)
    {
        profile = (value ?? ThemeProfile.Default).Normalize();
        refreshing = true;

        try
        {
            intervalSlider.Minimum = GetMinimumRefreshInterval(profile);
            enabledSwitch.IsToggled = profile.RealLiveEnabled;
            intervalSlider.Value = Math.Max(intervalSlider.Minimum, profile.RealLiveRefreshMilliseconds);
            intervalSlider.IsEnabled = profile.RealLiveEnabled;
            intervalValue.Text = $"{(int)intervalSlider.Value} мс";
        }
        finally 
        { 
            refreshing = false; 
        }
    }

    private void Publish(int? interval = null)
    {
        int minimumInterval = (int)GetMinimumRefreshInterval(profile);

        profile = profile with
        {
            RealLiveEnabled = enabledSwitch.IsToggled,
            RealLiveRefreshMilliseconds = Math.Max(minimumInterval, interval ?? (int)Math.Round(intervalSlider.Value / 50d) * 50)
        };

        ProfileChanged?.Invoke(profile.Normalize());
    }

    private static double GetMinimumRefreshInterval(ThemeProfile value) =>
        value.BackgroundKind == ThemeCoreLib.Enums.ThemeBackgroundKind.Gradient ? 500d : 100d;
}
