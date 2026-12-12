using Microsoft.Maui.Controls.Shapes;
using System.Diagnostics;
using Theme.Maui.Controls;
using Theme.Maui.Models;
using Theme.Maui.Services;

namespace Theme.Maui.Pages.Settings;

/// <summary>
/// Provides settings home page functionality.
/// </summary>
public partial class SettingsHomePage : ThemePage
{
    /// <summary>
    /// Gets the suppress background audio playback value.
    /// </summary>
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

    private readonly Dictionary<string, NavigationItemParts> navigationItems = new(StringComparer.Ordinal);

    /// <summary>
    /// Sets ings home page.
    /// </summary>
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
        if (navigationItems.Count == 0)
        {
            AddNavigationItem("appearance", "appearance", "Внешний вид", "Цвета, фон, видео и аудио");
            AddNavigationItem("effects", "effects", "Эффекты", "Анимации и слои фона");
            AddNavigationItem("interface", "interface", "Интерфейс", "Candy, стекло и объём");
            AddNavigationItem("storage", "storage", "Место хранения", "Папка и использование места");
        }

        UpdateNavigationItems();
    }

    private void AddNavigationItem(string key, string icon, string title, string description)
    {
        NavigationItemParts parts = CreateNavigationItem(key, icon, title, description);

        navigationItems.Add(key, parts);
        NavigationItems.Children.Add(parts.Surface);
    }

    private NavigationItemParts CreateNavigationItem(string key, string icon, string title, string description)
    {
        Border surface = new()
        {
            WidthRequest = 204,
            HeightRequest = 84,
            HorizontalOptions = LayoutOptions.Center,
            Padding = new Thickness(11, 9),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            BindingContext = key
        };

        SettingsVisuals.ApplySurface(surface, key == selectedSection);

        Grid content = new()
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new(36),
                new(GridLength.Star)
            },
            ColumnSpacing = 9,
            HorizontalOptions = LayoutOptions.Fill
        };
        Border iconSurface = new()
        {
            WidthRequest = 34,
            HeightRequest = 34,
            Padding = 5,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 11 },
            Content = new SettingsIconView(icon, Color.FromArgb("#B8C6E2")),
            HorizontalOptions = LayoutOptions.Start
        };

        SettingsVisuals.ApplySurface(iconSurface, elevated: true);

        VerticalStackLayout labels = new()
        {
            Spacing = 2,
            VerticalOptions = LayoutOptions.Center
        };
        Label titleLabel = new()
        {
            Text = title,
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation
        };

        SettingsVisuals.ApplyText(titleLabel);

        Label descriptionLabel = new()
        {
            Text = description,
            FontSize = 9,
            MaxLines = 2,
            LineBreakMode = LineBreakMode.WordWrap,
            VerticalOptions = LayoutOptions.Center
        };

        SettingsVisuals.ApplyMuted(descriptionLabel);

        labels.Children.Add(titleLabel);
        labels.Children.Add(descriptionLabel);
        content.Add(iconSurface, 0, 0);
        content.Add(labels, 1, 0);

        Grid hitTargetHost = new();

        hitTargetHost.Children.Add(content);

        Button hitTarget = new()
        {
            Text = string.Empty,
            AutomationId = $"settings-nav-{key}",
            BackgroundColor = Colors.Transparent,
            BorderColor = Colors.Transparent,
            BorderWidth = 0,
            CornerRadius = 0,
            Padding = 0,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            ZIndex = 10
        };

        SemanticProperties.SetDescription(hitTarget, $"{title}. {description}");
        SemanticProperties.SetHint(hitTarget, "Открыть раздел настроек");

        hitTarget.Clicked += (_, _) => ShowSection(key);

        hitTargetHost.Children.Add(hitTarget);

        surface.AutomationId = $"settings-nav-surface-{key}";
        surface.Content = hitTargetHost;

        return new NavigationItemParts(surface, content, iconSurface, labels);
    }

    private static double Lerp(double from, double to, double amount) => from + (to - from) * Math.Clamp(amount, 0d, 1d);

    private void UpdateNavigationItems()
    {
        UpdateNavigationItems(compactNavigation ? 1d : 0d);

        foreach ((string key, NavigationItemParts parts) in navigationItems) SettingsVisuals.ApplySurface(parts.Surface, key == selectedSection);
    }

    private void UpdateNavigationItems(double compactAmount)
    {
        compactAmount = Math.Clamp(compactAmount, 0d, 1d);

        foreach ((string key, NavigationItemParts parts) in navigationItems)
        {
            parts.Surface.WidthRequest = Lerp(204d, 42d, compactAmount);
            parts.Surface.HeightRequest = Lerp(84d, 38d, compactAmount);
            parts.Surface.Padding = new Thickness(Lerp(11d, 2d, compactAmount), Lerp(9d, 3d, compactAmount));
            parts.Surface.StrokeShape = new RoundRectangle
            {
                CornerRadius = Lerp(14d, 10d, compactAmount)
            };
            parts.Content.ColumnDefinitions[0].Width = new GridLength(Lerp(36d, 24d, compactAmount));
            parts.Content.ColumnSpacing = Lerp(9d, 0d, compactAmount);
            parts.IconSurface.WidthRequest = Lerp(34d, 24d, compactAmount);
            parts.IconSurface.HeightRequest = Lerp(34d, 24d, compactAmount);
            parts.IconSurface.Padding = new Thickness(Lerp(5d, 3d, compactAmount));
            parts.IconSurface.StrokeShape = new RoundRectangle
            {
                CornerRadius = Lerp(11d, 8d, compactAmount)
            };
            parts.IconSurface.HorizontalOptions = compactAmount >= 0.5d ? LayoutOptions.Center : LayoutOptions.Start;
            parts.Labels.IsVisible = compactAmount < 0.999d;
            parts.Labels.Opacity = 1d - compactAmount;
        }
    }

    private void UpdateNavigationLayout()
    {
        if (sidebarAnimating) return;

        compactNavigation = sidebarCollapsed;
        Workspace.ColumnDefinitions[0].Width = new GridLength(compactNavigation ? 58 : 232);

        UpdateSidebarChrome();
        UpdateNavigationItems();
    }

    private void UpdateSidebarChrome()
    {
        NavigationHeader.IsVisible = !compactNavigation;
        NavigationHeader.HeightRequest = compactNavigation ? 0 : -1;
        NavigationHeader.Opacity = compactNavigation ? 0 : 1;
        CandyStripe.WidthRequest = compactNavigation ? 18d : 34d;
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
        double startCompact = compactNavigation ? 1d : 0d;
        double targetCompact = collapse ? 1d : 0d;
        double expandedHeaderHeight = Math.Max(68d, NavigationHeader.Height);
        sidebarAnimating = true;

        if (!collapse)
        {
            NavigationHeader.IsVisible = true;
            NavigationHeader.HeightRequest = 0;
            NavigationHeader.Opacity = 0;
        }

        Animation animation = new(progress =>
        {
            double eased = Easing.CubicInOut.Ease(progress);
            double compactAmount = startCompact + (targetCompact - startCompact) * eased;
            double width = from + (to - from) * eased;

            Workspace.ColumnDefinitions[0].Width = new GridLength(width);
            NavigationPanel.WidthRequest = width;
            NavigationPanel.MinimumWidthRequest = width;
            NavigationPanel.MaximumWidthRequest = width;
            NavigationPanel.Padding = new Thickness(Lerp(12d, 4d, compactAmount), Lerp(16d, 12d, compactAmount));
            NavigationHeader.IsVisible = compactAmount < 0.999d;
            NavigationHeader.HeightRequest = expandedHeaderHeight * (1d - compactAmount);
            NavigationHeader.Opacity = 1d - compactAmount;
            CandyStripe.WidthRequest = Lerp(34d, 18d, compactAmount);
            CollapseSidebarButton.Text = compactAmount >= 0.5d ? "›" : "‹";
            CollapseSidebarButton.WidthRequest = Lerp(30d, 38d, compactAmount);
            CollapseSidebarButton.HeightRequest = Lerp(34d, 38d, compactAmount);
            CollapseSidebarButton.HorizontalOptions = compactAmount >= 0.5d ? LayoutOptions.Center : LayoutOptions.End;

            Grid.SetColumn(CollapseSidebarButton, compactAmount >= 0.5d ? 0 : 1);
            Grid.SetColumnSpan(CollapseSidebarButton, compactAmount >= 0.5d ? 2 : 1);

            HomeButton.Text = compactAmount >= 0.55d ? "\u2302" : "\u041D\u0430 \u0433\u043B\u0430\u0432\u043D\u0443\u044E";
            HomeButton.WidthRequest = compactAmount >= 0.999d
                ? 36d
                : compactAmount <= 0.001d
                    ? -1d
                    : Lerp(208d, 36d, compactAmount);
            HomeButton.HeightRequest = Lerp(42d, 36d, compactAmount);
            HomeButton.FontSize = Lerp(12d, 18d, compactAmount);
            HomeButton.CornerRadius = (int)Math.Round(Lerp(12d, 10d, compactAmount));
            HomeButton.Padding = new Thickness(Lerp(10d, 2d, compactAmount), Lerp(5d, 2d, compactAmount));

            UpdateNavigationItems(compactAmount);
        }, 0d, 1d);

        animation.Commit(this, "SidebarCollapse", 16, 360, Easing.Linear, (_, _) =>
        {
            compactNavigation = collapse;
            Workspace.ColumnDefinitions[0].Width = new GridLength(to);
            NavigationPanel.TranslationX = 0;
            NavigationPanel.ScaleX = 1;
            NavigationPanel.Opacity = 1;

            UpdateSidebarChrome();
            UpdateNavigationItems();

            sidebarAnimating = false;
        });
    }

    private void ShowSection(string key)
    {
        bool isSameSection = string.Equals(selectedSection, key, StringComparison.Ordinal);
        selectedSection = key;

        Preferences.Default.Set("theme.settings.lastSection", key);
        
        BuildNavigation();

        switch (key)
        {
            case "effects":
                if (effectsPage is null)
                {
                    effectsPage = new EffectsSettingsPage();
                    effectsContent = effectsPage.Body;
                    effectsPage.Body = null;
                }
                else if (!isSameSection) effectsPage.RefreshFromStore();

                if (!isSameSection || SectionHost.Content is null) SectionHost.Content = effectsContent;
                break;
            case "interface":
                if (interfacePage is null)
                {
                    interfacePage = new InterfaceSettingsPage();
                    interfaceContent = interfacePage.Body;
                    interfacePage.Body = null;
                }
                else if (!isSameSection) interfacePage.RefreshFromStore();

                if (!isSameSection || SectionHost.Content is null) SectionHost.Content = interfaceContent;
                break;
            case "storage":
                if (storagePage is null)
                {
                    storagePage = new StorageSettingsPage();
                    storageContent = storagePage.Body;
                    storagePage.Body = null;
                }
                else if (!isSameSection) storagePage.RefreshFromStore();

                if (!isSameSection || SectionHost.Content is null) SectionHost.Content = storageContent;
                break;
            default:
                appearancePage ??= new AppearanceSettingsPage();

                appearancePage.SetAudioVisualizerSink(SetAudioVisualization);

                appearanceContent ??= appearancePage.Body;
                appearancePage.Body = null;
                SectionHost.Content = appearanceContent;
                break;
        }

        ApplySectionTypography();
    }

    private void ApplySectionTypography()
    {
        Dispatcher.Dispatch(() =>
        {
            if (SectionHost.Content is VisualElement content) ThemeTextSettingsApplier.ApplyToTree(content, ThemeSettingsStore.Shared.CurrentTheme.Text);
        });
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
