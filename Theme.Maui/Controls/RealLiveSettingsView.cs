using Microsoft.Maui.Controls.Shapes;
using ThemeCoreLib.Models;

namespace Theme.Maui.Controls;

/// <summary>
/// Shared Real Live switch and update-interval control.
/// </summary>
public sealed class RealLiveSettingsView : Border
{
    private ThemeProfile profile;
    private readonly Switch enabledSwitch = new();
    private readonly Slider intervalSlider = new() { Minimum = 100, Maximum = 3000 };
    private readonly Label intervalValue = new() { FontSize = 10 };
    private bool refreshing;

    public event Action<ThemeProfile>? ProfileChanged;

    public RealLiveSettingsView(ThemeProfile initialProfile)
    {
        profile = (initialProfile ?? ThemeProfile.Default).Normalize();
        Padding = 12;
        StrokeThickness = 1;
        StrokeShape = new RoundRectangle { CornerRadius = 14 };

        SetDynamicResource(Border.BackgroundProperty, "Theme.Brushes.SurfaceElevated");
        SetDynamicResource(Border.StrokeProperty, "Theme.Colors.Border");

        enabledSwitch.IsToggled = profile.RealLiveEnabled;
        intervalSlider.Value = profile.RealLiveRefreshMilliseconds;
        intervalSlider.IsEnabled = enabledSwitch.IsToggled;
        intervalValue.Text = $"{profile.RealLiveRefreshMilliseconds} мс";
        intervalValue.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Muted");

        Grid header = new()
        {
            ColumnDefinitions = new ColumnDefinitionCollection 
            { 
                new(GridLength.Star), 
                new(GridLength.Auto) 
            },
            ColumnSpacing = 8
        };
        VerticalStackLayout description = new() 
        { 
            Spacing = 2, 
            VerticalOptions = LayoutOptions.Center 
        };
        Label title = new() 
        { 
            Text = "Real Live", 
            FontSize = 12, 
            FontAttributes = FontAttributes.Bold 
        };

        title.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Text");

        Label subtitle = new() 
        { 
            Text = "Пересчёт цветов во время воспроизведения", 
            FontSize = 10 
        };

        subtitle.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Muted");
        description.Children.Add(title);
        description.Children.Add(subtitle);
        header.Add(description, 0, 0);
        header.Add(enabledSwitch, 1, 0);

        Grid intervalHeader = new()
        {
            ColumnDefinitions = new ColumnDefinitionCollection 
            { 
                new(GridLength.Star), 
                new(GridLength.Auto) 
            }
        };
        Label intervalTitle = new() 
        { 
            Text = "Точность обновления", 
            FontSize = 10 
        };

        intervalTitle.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Muted");
        intervalHeader.Add(intervalTitle, 0, 0);
        intervalHeader.Add(intervalValue, 1, 0);

        VerticalStackLayout content = new() 
        { 
            Spacing = 5 
        };

        content.Children.Add(header);
        content.Children.Add(intervalHeader);
        content.Children.Add(intervalSlider);

        Content = content;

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
            intervalValue.Text = $"{value} мс";

            Publish(value);
        };
    }

    public void Refresh(ThemeProfile value)
    {
        profile = (value ?? ThemeProfile.Default).Normalize();
        refreshing = true;

        try
        {
            enabledSwitch.IsToggled = profile.RealLiveEnabled;
            intervalSlider.Value = profile.RealLiveRefreshMilliseconds;
            intervalSlider.IsEnabled = profile.RealLiveEnabled;
            intervalValue.Text = $"{profile.RealLiveRefreshMilliseconds} мс";
        }
        finally 
        { 
            refreshing = false; 
        }
    }

    private void Publish(int? interval = null)
    {
        profile = profile with
        {
            RealLiveEnabled = enabledSwitch.IsToggled,
            RealLiveRefreshMilliseconds = interval ?? (int)Math.Round(intervalSlider.Value / 50d) * 50
        };

        ProfileChanged?.Invoke(profile.Normalize());
    }
}
