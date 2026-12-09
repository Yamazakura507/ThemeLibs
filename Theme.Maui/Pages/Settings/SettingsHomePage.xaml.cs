using Microsoft.Maui.Controls.Shapes;
using System.Diagnostics;
using Theme.Maui.Controls;
using Theme.Maui.Services;

namespace Theme.Maui.Pages.Settings;

public partial class SettingsHomePage : ThemePage
{
    protected override bool SuppressBackgroundAudioPlayback => true;
    private AppearanceSettingsPage? appearancePage;
    private EffectsSettingsPage? effectsPage;
    private InterfaceSettingsPage? interfacePage;
    private StorageSettingsPage? storagePage;
    private View? appearanceContent;
    private View? effectsContent;
    private View? interfaceContent;
    private View? storageContent;
    private string selectedSection = "appearance";
    private bool compactNavigation;
    private bool sidebarCollapsed;
    private bool sidebarAnimating;
    private Window? hookedWindow;

    public SettingsHomePage()
    {
        InitializeComponent();

        BuildNavigation();

        selectedSection = Preferences.Default.Get("theme.settings.lastSection", "appearance");

        if (selectedSection is not ("appearance" or "effects" or "interface" or "storage")) selectedSection = "appearance";

        ShowSection(selectedSection);

        SizeChanged += (_, _) => UpdateNavigationLayout();

        ThemeSettingsStore.Shared.SubscribeWeak(this, static (page, profile) => page.OnThemeChanged(null, profile));

        Loaded += (_, _) => HookWindowLifecycle();
    }

    private void BuildNavigation()
    {
        NavigationItems.Children.Clear();
        NavigationItems.Children.Add(CreateNavigationItem("appearance", "appearance", "Внешний вид", "Цвета, фон, видео и аудио"));
        NavigationItems.Children.Add(CreateNavigationItem("effects", "effects", "Эффекты", "Анимации и слои фона"));
        NavigationItems.Children.Add(CreateNavigationItem("interface", "interface", "Интерфейс", "Candy, стекло и объём"));
        NavigationItems.Children.Add(CreateNavigationItem("storage", "storage", "Место хранения", "Папка и использование места"));
    }

    private View CreateNavigationItem(string key, string icon, string title, string description)
    {
        bool isSelected = key == selectedSection;
        Border surface = new()
        {
            WidthRequest = compactNavigation ? 42 : 204,
            HeightRequest = compactNavigation ? 38 : 60,
            HorizontalOptions = LayoutOptions.Center,
            Padding = compactNavigation ? new Thickness(2, 3) : new Thickness(11, 12),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = compactNavigation ? 10 : 14 }
        };

        SettingsVisuals.ApplySurface(surface, isSelected);

        Grid content = new()
        {
            ColumnDefinitions = compactNavigation
                ? new ColumnDefinitionCollection { new(GridLength.Star) }
                : new ColumnDefinitionCollection { new(36), new(GridLength.Star) },
            ColumnSpacing = 9,
            HorizontalOptions = LayoutOptions.Fill
        };
        Border iconSurface = new()
        {
            WidthRequest = compactNavigation ? 24 : 34,
            HeightRequest = compactNavigation ? 24 : 34,
            Padding = compactNavigation ? 3 : 5,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = compactNavigation ? 8 : 11 },
            Content = new SettingsIconView(icon, Color.FromArgb("#B8C6E2"))
        };

        SettingsVisuals.ApplySurface(iconSurface, elevated: true);

        if (compactNavigation)
        {
            content.Add(iconSurface, 0, 0);

            iconSurface.HorizontalOptions = LayoutOptions.Center;
        }
        else
        {
            VerticalStackLayout labels = new() 
            { 
                Spacing = 2, 
                VerticalOptions = LayoutOptions.Center 
            };
            Label titleLabel = new() 
            { 
                Text = title, 
                FontSize = 13, 
                FontAttributes = FontAttributes.Bold
            };

            SettingsVisuals.ApplyText(titleLabel);

            Label descriptionLabel = new() 
            { 
                Text = description, 
                FontSize = 9 
            };

            SettingsVisuals.ApplyMuted(descriptionLabel);
            labels.Children.Add(titleLabel);
            labels.Children.Add(descriptionLabel);
            content.Add(iconSurface, 0, 0);
            content.Add(labels, 1, 0);
        }

        surface.Content = content;

        surface.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => ShowSection(key)) });

        surface.BindingContext = key;

        return surface;
    }

    private void UpdateNavigationLayout()
    {
        if (sidebarAnimating) return;

        compactNavigation = sidebarCollapsed;
        Workspace.ColumnDefinitions[0].Width = new GridLength(compactNavigation ? 58 : 232);

        UpdateSidebarChrome();
    }

    private void UpdateSidebarChrome()
    {
        NavigationHeader.IsVisible = !compactNavigation;

        CollapseSidebarButton.IsVisible = true;
        CollapseSidebarButton.Text = compactNavigation ? "›" : "‹";
        CollapseSidebarButton.WidthRequest = compactNavigation ? 38 : 30;
        CollapseSidebarButton.HeightRequest = compactNavigation ? 38 : 34;
        CollapseSidebarButton.HorizontalOptions = compactNavigation ? LayoutOptions.Center : LayoutOptions.End;
        CollapseSidebarButton.VerticalOptions = LayoutOptions.Center;

        Grid.SetColumn(CollapseSidebarButton, compactNavigation ? 0 : 1);
        Grid.SetColumnSpan(CollapseSidebarButton, compactNavigation ? 2 : 1);

        HomeButton.Text = compactNavigation ? "\u2302" : "\u041D\u0430 \u0433\u043B\u0430\u0432\u043D\u0443\u044E";
        HomeButton.WidthRequest = compactNavigation ? 36 : -1;
        HomeButton.HeightRequest = compactNavigation ? 36 : 42;
        HomeButton.FontSize = compactNavigation ? 18 : 12;
        HomeButton.CornerRadius = compactNavigation ? 10 : 12;
        HomeButton.Padding = compactNavigation ? new Thickness(2) : new Thickness(10, 5);
        double panelWidth = compactNavigation ? 58d : 232d;
        NavigationPanel.WidthRequest = panelWidth;
        NavigationPanel.MinimumWidthRequest = panelWidth;
        NavigationPanel.MaximumWidthRequest = panelWidth;
        NavigationPanel.Padding = compactNavigation ? new Thickness(4, 12) : new Thickness(12, 16);
    }

    private void OnCollapseSidebarClicked(object? sender, EventArgs e)
    {
        if (sidebarAnimating) return;

        sidebarCollapsed = !sidebarCollapsed;

        AnimateSidebar(sidebarCollapsed);
    }

    private void AnimateSidebar(bool collapse)
    {
        double from = Workspace.ColumnDefinitions[0].Width.Value;
        double to = collapse ? 58d : 232d;
        sidebarAnimating = true;

        if (collapse && !compactNavigation)
        {
            compactNavigation = true;

            UpdateSidebarChrome();
            BuildNavigation();
        }

        Animation animation = new(progress =>
        {
            double eased = Easing.CubicInOut.Ease(progress);
            double width = from + (to - from) * eased;
            Workspace.ColumnDefinitions[0].Width = new GridLength(width);
            NavigationPanel.WidthRequest = width;
            NavigationPanel.MinimumWidthRequest = width;
            NavigationPanel.MaximumWidthRequest = width;
            NavigationPanel.TranslationX = 0;
        }, 0d, 1d);

        animation.Commit(this, "SidebarCollapse", 16, 360, Easing.Linear, (_, _) =>
        {
            compactNavigation = collapse;
            Workspace.ColumnDefinitions[0].Width = new GridLength(to);
            NavigationPanel.TranslationX = 0;
            NavigationPanel.ScaleX = 1;
            NavigationPanel.Opacity = 1;

            UpdateSidebarChrome();
            BuildNavigation();

            sidebarAnimating = false;
        });
    }
    private void ShowSection(string key)
    {
        selectedSection = key;

        Preferences.Default.Set("theme.settings.lastSection", key);
        
        BuildNavigation();

        switch (key)
        {
            case "effects":
                effectsPage ??= new EffectsSettingsPage();
                
                effectsPage.RefreshFromStore();
                
                effectsContent = effectsPage.Body;
                effectsPage.Body = null;
                SectionHost.Content = effectsContent;
                break;
            case "interface":
                interfacePage ??= new InterfaceSettingsPage();
                
                interfacePage.RefreshFromStore();
                
                interfaceContent = interfacePage.Body;
                interfacePage.Body = null;
                SectionHost.Content = interfaceContent;
                break;
            case "storage":
                storagePage ??= new StorageSettingsPage();
                
                storagePage.RefreshFromStore();
                
                storageContent = storagePage.Body;
                storagePage.Body = null;
                SectionHost.Content = storageContent;
                break;
            default:
                appearancePage ??= new AppearanceSettingsPage();

                appearancePage.SetAudioVisualizerSink(SetAudioVisualization);

                appearanceContent ??= appearancePage.Body;
                appearancePage.Body = null;
                SectionHost.Content = appearanceContent;
                break;
        }
    }

    private void OnThemeChanged(object? sender, ThemeCoreLib.Models.ThemeProfile profile) =>
        MainThread.BeginInvokeOnMainThread(() =>
        {
            Theme = profile;

            RefreshNavigationTheme();
        });

    private void RefreshNavigationTheme()
    {
        if (Application.Current is null) return;

        foreach (Border item in NavigationItems.Children.OfType<Border>())
        {
            if (item.Content is not Grid content) continue;

            foreach (VerticalStackLayout labels in content.Children.OfType<VerticalStackLayout>())
            {
                Label[] labelItems = labels.Children.OfType<Label>().ToArray();
               
                if (labelItems.Length > 0) SettingsVisuals.ApplyText(labelItems[0]);
                if (labelItems.Length > 1) SettingsVisuals.ApplyMuted(labelItems[1]);
            }
        }
    }

    private void HookWindowLifecycle()
    {
        Window? window = Application.Current?.Windows.FirstOrDefault();
        
        if (window is null || ReferenceEquals(window, hookedWindow)) return;
        if (hookedWindow is not null) hookedWindow.Destroying -= OnWindowDestroying;
        
        hookedWindow = window;
        window.Destroying += OnWindowDestroying;
    }

    private void OnWindowDestroying(object? sender, EventArgs e)
    {
        try 
        { 
            appearancePage?.ShutdownAudio(); 
        }
        catch (Exception exception) 
        { 
            Debug.WriteLine($"Settings audio shutdown: {exception.Message}"); 
        }
    }

    private async void OnHomeClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("//MainPage");
}