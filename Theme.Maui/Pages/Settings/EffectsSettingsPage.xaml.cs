using ColorPicker.Maui.Enums;
using IKP.ThemeLibs.ColorPicker.Controls;
using Theme.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Theme.Maui.Services;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;
using ColorRgba = ColorCoreLib.Models.ColorRgba;
using Theme.Maui.Models;

namespace Theme.Maui.Pages.Settings;

/// <summary>
/// Manages background and gradient effects, their parameters, and the active effect selections.
/// </summary>
public partial class EffectsSettingsPage : ThemePage
{
    /// <summary>
    /// Disables the unused private theme shell while this page's Body is hosted by SettingsHomePage.
    /// </summary>
    protected override bool SuppressThemeMedia => true;

    /// <summary>
    /// Prevents the detached settings shell from starting a second background audio player.
    /// </summary>
    protected override bool SuppressBackgroundAudioPlayback => true;

    private static readonly ThemeEffectKind[] BackgroundKinds =
    [
        ThemeEffectKind.Particles, ThemeEffectKind.Dust, ThemeEffectKind.Stars,
        ThemeEffectKind.Bokeh, ThemeEffectKind.Snow, ThemeEffectKind.Rain,
        ThemeEffectKind.MatrixRain, ThemeEffectKind.Aurora, ThemeEffectKind.WaveLines,
        ThemeEffectKind.Scanlines, ThemeEffectKind.NeonGrid, ThemeEffectKind.Fireflies,
        ThemeEffectKind.Noise, ThemeEffectKind.LightRays, ThemeEffectKind.Vignette,
        ThemeEffectKind.OrbitRings, ThemeEffectKind.SoftGlow,
        ThemeEffectKind.BackgroundBlur, ThemeEffectKind.Highlights, ThemeEffectKind.LightFlares
    ];

    private static readonly ThemeEffectKind[] GradientKinds =
    [
        ThemeEffectKind.GradientFlow, ThemeEffectKind.GradientHueCycle,
        ThemeEffectKind.GradientPulse, ThemeEffectKind.GradientRipple
    ];

    private ThemeEffectKind selectedBackgroundKind = ThemeEffectKind.Particles;
    private ThemeEffectKind selectedGradientKind = ThemeEffectKind.GradientFlow;
    private bool gradientSectionBuilt;
    private bool synchronizingOverlay;

    /// <summary>
    /// Initializes effect selections from the saved profile and builds the corresponding settings controls.
    /// </summary>
    public EffectsSettingsPage()
    {
        InitializeComponent();

        LoadSavedTheme();

        ThemeEffectSettings? activeBg = Theme.Effects.FirstOrDefault(e => e.Target == ThemeEffectTarget.Background && e.IsEnabled);
        ThemeEffectSettings? activeGradient = Theme.Effects.FirstOrDefault(e => e.Target == ThemeEffectTarget.Gradient && e.IsEnabled);
        
        if (activeBg is not null) selectedBackgroundKind = activeBg.Kind;
        if (activeGradient is not null) selectedGradientKind = activeGradient.Kind;
        
        BuildPage();
    }

    /// <summary>
    /// Refreshes the page state and synchronizes it with the current application settings when the page becomes visible.
    /// </summary>
    protected override void OnAppearing()
    {
        base.OnAppearing();

        RefreshFromStore();
    }

    /// <summary>
    /// Reloads the page controls from the current persisted theme settings.
    /// </summary>
    public void RefreshFromStore()
    {
        ThemeProfile previous = Theme;
        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;
        bool effectsChanged = !previous.Effects.SequenceEqual(current.Effects);
        bool overlayChanged = previous.OverlayOpacity != current.OverlayOpacity;

        Theme = current;

        ThemeEffectSettings? activeBg = Theme.Effects.FirstOrDefault(
            static effect => effect.Target == ThemeEffectTarget.Background && effect.IsEnabled);
        ThemeEffectSettings? activeGradient = Theme.Effects.FirstOrDefault(
            static effect => effect.Target == ThemeEffectTarget.Gradient && effect.IsEnabled);

        if (activeBg is not null) selectedBackgroundKind = activeBg.Kind;
        if (activeGradient is not null) selectedGradientKind = activeGradient.Kind;

        bool shouldBuildGradientSection = Theme.BackgroundKind == ThemeBackgroundKind.Gradient;

        if (gradientSectionBuilt != shouldBuildGradientSection || BindableLayout.GetItemsSource(BackgroundGridHost) is null)
        {
            BuildPage();

            return;
        }

        if (effectsChanged || overlayChanged) RefreshEffectContent();
    }

    private void BuildPage()
    {
        gradientSectionBuilt = Theme.BackgroundKind == ThemeBackgroundKind.Gradient;
        GradientSection.IsVisible = gradientSectionBuilt;

        UpdateOverlayControl();
        BuildEffectGrid(BackgroundGridHost, ThemeEffectTarget.Background, BackgroundKinds);
        BuildEffectTabs(BackgroundTabsHost, ThemeEffectTarget.Background, BackgroundKinds, selectedBackgroundKind);

        BackgroundSettingsHost.Content = BuildSettingsPanel(ThemeEffectTarget.Background, selectedBackgroundKind);

        if (!gradientSectionBuilt)
        {
            BindableLayout.SetItemsSource(GradientGridHost, null);
            BindableLayout.SetItemsSource(GradientTabsHost, null);

            GradientSettingsHost.Content = null;

            return;
        }

        BuildEffectGrid(GradientGridHost, ThemeEffectTarget.Gradient, GradientKinds);
        BuildEffectTabs(GradientTabsHost, ThemeEffectTarget.Gradient, GradientKinds, selectedGradientKind);

        GradientSettingsHost.Content = BuildSettingsPanel(ThemeEffectTarget.Gradient, selectedGradientKind);
    }

    /// <summary>
    /// Refreshes effect cards and parameter panels while keeping the page's scroll container intact.
    /// </summary>
    private void RefreshEffectContent()
    {
        UpdateOverlayControl();
        BuildEffectGrid(BackgroundGridHost, ThemeEffectTarget.Background, BackgroundKinds);
        RefreshEffectSelection(ThemeEffectTarget.Background);

        if (!GradientSection.IsVisible) return;

        BuildEffectGrid(GradientGridHost, ThemeEffectTarget.Gradient, GradientKinds);
        RefreshEffectSelection(ThemeEffectTarget.Gradient);
    }

    /// <summary>
    /// Updates only the tabs and parameter panel for the requested effect target.
    /// </summary>
    private void RefreshEffectSelection(ThemeEffectTarget target)
    {
        if (target == ThemeEffectTarget.Background)
        {
            BuildEffectTabs(BackgroundTabsHost, ThemeEffectTarget.Background, BackgroundKinds, selectedBackgroundKind);

            BackgroundSettingsHost.Content = BuildSettingsPanel(ThemeEffectTarget.Background, selectedBackgroundKind);

            return;
        }

        if (!GradientSection.IsVisible) return;

        BuildEffectTabs(GradientTabsHost, ThemeEffectTarget.Gradient, GradientKinds, selectedGradientKind);

        GradientSettingsHost.Content = BuildSettingsPanel(ThemeEffectTarget.Gradient, selectedGradientKind);
    }

    private static Label Muted(string text)
    {
        Label label = new() 
        { 
            Text = text, 
            FontSize = 11 
        };

        SettingsVisuals.ApplyMuted(label);

        return label;
    }

    private void UpdateOverlayControl()
    {
        if (Math.Abs(OverlayControl.Value - Theme.OverlayOpacity) < 0.0001d) return;

        synchronizingOverlay = true;

        try
        {
            OverlayControl.Value = Theme.OverlayOpacity;
        }
        finally
        {
            synchronizingOverlay = false;
        }
    }

    private void OnOverlayOpacityChanged(object? sender, ValueChangedEventArgs e)
    {
        if (synchronizingOverlay) return;

        ThemeProfile latest = ThemeSettingsStore.Shared.CurrentTheme;

        if (Math.Abs(latest.OverlayOpacity - e.NewValue) < 0.0001d) return;

        SaveTheme(latest with { OverlayOpacity = (float)e.NewValue });
    }

    private void BuildEffectGrid(FlexLayout host, ThemeEffectTarget target, ThemeEffectKind[] kinds)
    {
        EffectCardItem[] items =
        [
            CreateEffectCardItem(target, ThemeEffectKind.None, isNone: true),
            .. kinds.Select(kind => CreateEffectCardItem(target, kind, isNone: false))
        ];

        BindableLayout.SetItemsSource(host, items);
    }

    private EffectCardItem CreateEffectCardItem(ThemeEffectTarget target, ThemeEffectKind kind, bool isNone)
    {
        bool enabled = !isNone && Theme.Effects.Any(item => item.Target == target && item.Kind == kind && item.IsEnabled);
        bool noneSelected = isNone && !Theme.Effects.Any(item => item.Target == target && item.IsEnabled);

        return new EffectCardItem(
            target,
            kind,
            isNone,
            isNone ? "none" : IconKey(kind),
            isNone ? "Без эффектов" : EffectName(kind),
            enabled,
            enabled || noneSelected,
            $"effect-{target}-{kind}");
    }

    private void BuildEffectTabs(FlexLayout host, ThemeEffectTarget target, ThemeEffectKind[] kinds, ThemeEffectKind selected)
    {
        EffectTabItem[] items = kinds
            .Select(kind => new EffectTabItem(
                target,
                kind,
                kind.ToString(),
                EffectName(kind),
                IconKey(kind),
                kind == selected,
                $"effect-tab-{target}-{kind}"))
            .ToArray();

        BindableLayout.SetItemsSource(host, items);
    }

    private void OnEffectCardSelected(object? sender, EventArgs e)
    {
        if (sender is not EffectOptionCard { BindingContext: EffectCardItem item }) return;

        ToggleEffect(item.Target, item.Kind, item.IsNone);
    }

    private void OnEffectTabSelected(object? sender, EventArgs e)
    {
        if (sender is not SettingsTabItem { BindingContext: EffectTabItem item }) return;

        SelectEffectTab(item.Target, item.Kind);
    }

    private View BuildSettingsPanel(ThemeEffectTarget target, ThemeEffectKind kind)
    {
        ThemeEffectSettings effect = GetOrCreateSettings(target, kind);
        VerticalStackLayout panel = new() { Spacing = 9 };

        panel.Children.Add(new Label { Text = EffectName(kind), FontSize = 14, FontAttributes = FontAttributes.Bold });
        panel.Children.Add(Muted(target == ThemeEffectTarget.Gradient
            ? "Параметры динамики выбранного эффекта градиента."
            : "Параметры выбранного слоя. Изменения сохраняются в профиле темы."));

        if (target == ThemeEffectTarget.Gradient)
        {
            RealLiveSettingsView realLive = new(ThemeSettingsStore.Shared.CurrentTheme);
            realLive.ProfileChanged += profile => SaveTheme(profile);

            panel.Children.Add(realLive);
        }

        void AddEffectSlider(string title, float value, double min, double max,
            Func<ThemeEffectSettings, float, ThemeEffectSettings> update, string format = "0.0")
        {
            panel.Children.Add(BuildSlider(title, value, min, max,
                value => UpdateSelected(target, kind, current => update(current, value)), format));
        }

        if (target == ThemeEffectTarget.Gradient)
        {
            AddEffectSlider("Скорость", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
            AddEffectSlider("Интенсивность", effect.Intensity, 0, 2, (current, value) => current with { Intensity = value });
        }
        else
        {
            switch (kind)
            {
                case ThemeEffectKind.Particles:
                case ThemeEffectKind.Dust:
                case ThemeEffectKind.Snow:
                    AddEffectSlider("Количество частиц", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость движения", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Размер частиц", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.Stars:
                    AddEffectSlider("Количество звёзд", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость мерцания", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Яркость", effect.Intensity, 0, 2, (current, value) => current with { Intensity = value });
                    AddEffectSlider("Размер звёзд", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Количество лучей", effect.StarPoints, 3, 16, (current, value) => current with { StarPoints = (int)MathF.Round(value) }, "0");
                    AddEffectSlider("Ширина лучей", effect.StarInnerRadius, 0.15, 0.85, (current, value) => current with { StarInnerRadius = value }, "P0");
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.Bokeh:
                    AddEffectSlider("Количество бликов", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость движения", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Размер боке", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Размытие бликов", effect.BlurRadius, 0, 24, (current, value) => current with { BlurRadius = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.Rain:
                    AddEffectSlider("Плотность дождя", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость падения", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Длина капель", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.MatrixRain:
                    panel.Children.Add(BuildMatrixGlyphModeControl(effect));
                    AddEffectSlider("Количество столбцов", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость падения", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Длина символов", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.Aurora:
                    AddEffectSlider("Количество световых завес", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость движения", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Интенсивность", effect.Intensity, 0, 2, (current, value) => current with { Intensity = value });
                    AddEffectSlider("Ширина завес", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Размытие завес", effect.BlurRadius, 0, 24, (current, value) => current with { BlurRadius = value });
                    AddEffectSlider("Мягкость краёв", effect.Softness, 0, 1, (current, value) => current with { Softness = value }, "P0");
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.WaveLines:
                    AddEffectSlider("Количество линий", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость волн", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Амплитуда волн", effect.Intensity, 0, 2, (current, value) => current with { Intensity = value });
                    AddEffectSlider("Толщина линий", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.Scanlines:
                    AddEffectSlider("Скорость сканирования", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Толщина линий", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.NeonGrid:
                    AddEffectSlider("Плотность сетки", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость движения", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Размер ячеек", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.OrbitRings:
                    AddEffectSlider("Количество орбит", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость вращения", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Размер орбит", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.Fireflies:
                case ThemeEffectKind.SoftGlow:
                    AddEffectSlider("Плотность свечения", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Интенсивность", effect.Intensity, 0, 2, (current, value) => current with { Intensity = value });
                    AddEffectSlider("Размер", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Мягкость", effect.Softness, 0, 1, (current, value) => current with { Softness = value }, "P0");
                    AddEffectSlider("Радиус свечения", effect.BlurRadius, 0, 24, (current, value) => current with { BlurRadius = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.BackgroundBlur:
                    AddEffectSlider("Интенсивность размытия", effect.BlurRadius, 0, 24, (current, value) => current with { BlurRadius = value });
                    break;
                case ThemeEffectKind.Vignette:
                    AddEffectSlider("Сила затемнения", effect.Intensity, 0, 2, (current, value) => current with { Intensity = value });
                    AddEffectSlider("Размер области", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.Noise:
                    AddEffectSlider("Плотность зерна", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость обновления", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Размер зерна", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Интенсивность", effect.Intensity, 0, 2, (current, value) => current with { Intensity = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.LightRays:
                    AddEffectSlider("Количество лучей", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость движения", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Интенсивность", effect.Intensity, 0, 2, (current, value) => current with { Intensity = value });
                    AddEffectSlider("Ширина лучей", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.Highlights:
                    AddEffectSlider("Количество бликов", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Скорость движения", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Размер бликов", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Мягкость ореола", effect.Softness, 0, 1, (current, value) => current with { Softness = value }, "P0");
                    AddEffectSlider("Радиус свечения", effect.BlurRadius, 0, 24, (current, value) => current with { BlurRadius = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
                case ThemeEffectKind.LightFlares:
                    AddEffectSlider("Количество вспышек", effect.Density, 0.05, 4, (current, value) => current with { Density = value });
                    AddEffectSlider("Частота вспышек", effect.Speed, 0, 4, (current, value) => current with { Speed = value });
                    AddEffectSlider("Размер вспышки", effect.Scale, 0.1, 8, (current, value) => current with { Scale = value });
                    AddEffectSlider("Мягкость ореола", effect.Softness, 0, 1, (current, value) => current with { Softness = value }, "P0");
                    AddEffectSlider("Ширина свечения", effect.BlurRadius, 0, 24, (current, value) => current with { BlurRadius = value });
                    AddEffectSlider("Прозрачность", effect.Opacity, 0, 1, (current, value) => current with { Opacity = value }, "P0");
                    break;
            }
        }

        Grid panelRoot = new();
        SettingsInfoCard settingsCard = new()
        {
            ShowTitle = false,
            Body = panel
        };

        panelRoot.Children.Add(settingsCard);

        if (target == ThemeEffectTarget.Background && UsesPrimaryColor(kind))
        {
            bool supportsSecondary = UsesSecondaryColor(kind);
            bool editingSecondary = false;
            bool syncingPicker = false;

            Border primarySwatch = CreateColorSwatch(effect.Color ?? ColorRgba.FromHex("#6EE7D8"));
            Border? secondarySwatch = supportsSecondary ? CreateColorSwatch(effect.SecondaryColor ?? ColorRgba.FromHex("#A78BFA")) : null;

            HorizontalStackLayout colorRow = new() { Spacing = 14 };

            colorRow.Children.Add(CreateColorOption("Основной цвет", primarySwatch));

            if (secondarySwatch is not null) colorRow.Children.Add(CreateColorOption("Дополнительный цвет", secondarySwatch));
            
            panel.Children.Add(colorRow);

            ColorPickerView colorPicker = new()
            {
                Mode = ColorPickerMode.Color,
                ShowModeSelector = false,
                ShowChannelEntries = false,
                HeaderTitle = $"ОСНОВНОЙ ЦВЕТ · {EffectName(kind)}",
                HeightRequest = 410
            };
            Grid popup = new()
            {
                IsVisible = false,
                ZIndex = 20,
                Padding = 12,
                BackgroundColor = new Color(0, 0, 0, 0.68f)
            };
            VerticalStackLayout popupContent = new() { Spacing = 8 };
            Grid popupHeader = new()
            {
                ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Star), new(GridLength.Auto) },
                ColumnSpacing = 8
            };
            Button closePopup = new() 
            { 
                Text = "Готово", 
                FontSize = 10, 
                Padding = new Thickness(12, 5), 
                HeightRequest = 34 
            };

            closePopup.SetDynamicResource(VisualElement.BackgroundColorProperty, "Theme.Colors.SurfaceElevated");
            closePopup.SetDynamicResource(Button.TextColorProperty, "Theme.Colors.Text");

            closePopup.Clicked += (_, _) => popup.IsVisible = false;

            popupHeader.Add(closePopup, 1, 0);
            popupContent.Children.Add(popupHeader);

            ScrollView pickerScroll = new() 
            { 
                Content = colorPicker, 
                VerticalScrollBarVisibility = ScrollBarVisibility.Never 
            };

            popupContent.Children.Add(pickerScroll);

            Border popupCard = new()
            {
                Padding = 12,
                MaximumWidthRequest = 440,
                MaximumHeightRequest = 520,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 18 },
                Content = popupContent
            };

            ApplyEffectSurface(popupCard, elevated: true);
            popup.Children.Add(popupCard);
            panelRoot.Children.Add(popup);

            void OpenColorPicker(bool secondary)
            {
                ThemeEffectSettings current = GetOrCreateSettings(target, kind);
                editingSecondary = secondary;
                ColorRgba selected = secondary ? current.SecondaryColor ?? ColorRgba.FromHex("#A78BFA") : current.Color ?? ColorRgba.FromHex("#6EE7D8");
                colorPicker.HeaderTitle = secondary ? $"ДОПОЛНИТЕЛЬНЫЙ ЦВЕТ · {EffectName(kind)}" : $"ОСНОВНОЙ ЦВЕТ · {EffectName(kind)}";
                syncingPicker = true;
                colorPicker.SelectedColor = selected;
                syncingPicker = false;
                popup.IsVisible = true;
            }

            primarySwatch.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() => OpenColorPicker(false))
            });

            if (secondarySwatch is not null)
            {
                secondarySwatch.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(() => OpenColorPicker(true))
                });
            }

            colorPicker.SelectedColorChanged += color =>
            {
                if (syncingPicker || !popup.IsVisible) return;
                if (editingSecondary)
                {
                    if (secondarySwatch?.Content is BoxView secondaryFill) secondaryFill.Color = ToMauiColor(color);

                    UpdateSelected(target, kind, current => current with { SecondaryColor = color });
                }
                else
                {
                    if (primarySwatch.Content is BoxView primaryFill) primaryFill.Color = ToMauiColor(color);

                    UpdateSelected(target, kind, current => current with { Color = color });
                }
            };
        }

        bool effectEnabled = Theme.Effects.Any(effect => effect.Kind == kind && effect.Target == target && effect.IsEnabled);
        Button toggleEffect = new()
        {
            Text = effectEnabled ? "Отключить выбранный эффект" : "Включить выбранный эффект",
            FontSize = 11,
            HeightRequest = 40
        };
        toggleEffect.Clicked += (_, _) =>
        {
            ToggleEffect(target, kind, false);

            bool nowEnabled = ThemeSettingsStore.Shared.CurrentTheme.Effects.Any(
                effect => effect.Kind == kind && effect.Target == target && effect.IsEnabled);
            toggleEffect.Text = nowEnabled ? "Отключить выбранный эффект" : "Включить выбранный эффект";
        };

        global::Theme.Maui.Models.ThemeShadow.SetIsEnabled(toggleEffect, false);
        panel.Children.Add(toggleEffect);

        return panelRoot;
    }

    private static View CreateColorOption(string title, Border swatch)
    {
        VerticalStackLayout option = new() 
        { 
            Spacing = 6, 
            HorizontalOptions = LayoutOptions.Start 
        };
        Label titleLabel = new() 
        { 
            Text = title, 
            FontSize = 10 
        };

        SettingsVisuals.ApplyMuted(titleLabel);
        option.Children.Add(titleLabel);
        option.Children.Add(swatch);

        return option;
    }

    private static Border CreateColorSwatch(ColorRgba color)
    {
        BoxView fill = new()
        {
            Color = ToMauiColor(color),
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };
        Border swatch = new()
        {
            WidthRequest = 38,
            HeightRequest = 38,
            Padding = 2,
            BackgroundColor = Colors.Transparent,
            Content = fill,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 9 }
        };

        swatch.SetDynamicResource(Border.StrokeProperty, "Theme.Colors.Border");
        global::Theme.Maui.Models.ThemeShadow.SetIsEnabled(swatch, false);

        return swatch;
    }

    private static void ApplyEffectSurface(Border border, bool selected = false, bool elevated = false)
    {
        SettingsVisuals.ApplySurface(border, selected, elevated);
        global::Theme.Maui.Models.ThemeShadow.SetIsEnabled(border, false);
    }

    private static Color ToMauiColor(ColorRgba color) => new(color.R, color.G, color.B, color.A);

    private static bool UsesPrimaryColor(ThemeEffectKind kind) =>
        kind is not (ThemeEffectKind.None or ThemeEffectKind.BackgroundBlur or ThemeEffectKind.Vignette);

    private static bool UsesSecondaryColor(ThemeEffectKind kind) =>
        kind is ThemeEffectKind.Particles or ThemeEffectKind.Dust or ThemeEffectKind.Stars or
            ThemeEffectKind.Bokeh or ThemeEffectKind.Snow or ThemeEffectKind.Fireflies or
            ThemeEffectKind.Aurora or ThemeEffectKind.WaveLines or ThemeEffectKind.OrbitRings or
            ThemeEffectKind.Highlights or ThemeEffectKind.LightFlares;

    private View BuildMatrixGlyphModeControl(ThemeEffectSettings effect)
    {
        VerticalStackLayout container = new() { Spacing = 5 };
        Label title = new() { Text = "Отображение символов", FontSize = 11 };

        SettingsVisuals.ApplyText(title);
        container.Children.Add(title);

        HorizontalStackLayout options = new() { Spacing = 8 };
        Border blocks = null!;
        Border digits = null!;
        blocks = CreateOption(MatrixRainGlyphMode.Blocks, "Блоки", "matrix-blocks");
        digits = CreateOption(MatrixRainGlyphMode.Digits, "Цифры", "matrix-digits");

        options.Children.Add(blocks);
        options.Children.Add(digits);
        container.Children.Add(options);
        ApplySelection(effect.MatrixRainGlyphMode);

        return container;

        Border CreateOption(MatrixRainGlyphMode mode, string labelText, string iconName)
        {
            SettingsIconView icon = new(iconName, Color.FromArgb("#A7B6D4"))
            {
                WidthRequest = 19,
                HeightRequest = 19
            };
            Label label = new() 
            { 
                Text = labelText, 
                FontSize = 10, 
                VerticalTextAlignment = TextAlignment.Center
            };

            SettingsVisuals.ApplyText(label);

            HorizontalStackLayout content = new()
            {
                Spacing = 7,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Children = { icon, label }
            };
            Border border = new()
            {
                Padding = new Thickness(12, 8),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                Content = content,
                AutomationId = $"matrix-rain-mode-{mode}"
            };

            border.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(() =>
                {
                    UpdateSelected(ThemeEffectTarget.Background, ThemeEffectKind.MatrixRain,
                        current => current with { MatrixRainGlyphMode = mode });
                    ApplySelection(mode);
                })
            });

            return border;
        }

        void ApplySelection(MatrixRainGlyphMode selected)
        {
            StyleOption(blocks, selected == MatrixRainGlyphMode.Blocks);
            StyleOption(digits, selected == MatrixRainGlyphMode.Digits);
        }

        static void StyleOption(Border border, bool selected)
        {
            ApplyEffectSurface(border, selected);

            border.StrokeThickness = selected ? 1.5 : 1;

            if (border.Content is HorizontalStackLayout content && content.Children.Count == 2 && content.Children[0] is SettingsIconView)
            {
                string iconName = border.AutomationId == "matrix-rain-mode-Digits" ? "matrix-digits" : "matrix-blocks";
                content.Children[0] = new SettingsIconView(iconName, selected ? Color.FromArgb("#DDE5FF") : Color.FromArgb("#A7B6D4"))
                {
                    WidthRequest = 19,
                    HeightRequest = 19
                };
            }
        }
    }

    private View BuildSlider(string title, float value, double min, double max, Action<float> changed, string format)
    {
        SettingsValueSlider slider = new()
        {
            Title = title,
            Minimum = min,
            Maximum = max,
            Value = Math.Clamp(value, (float)min, (float)max),
            ValueFormat = format
        };

        slider.ValueChanged += (_, e) => changed((float)e.NewValue);

        return slider;
    }

    private void ToggleEffect(ThemeEffectTarget target, ThemeEffectKind kind, bool isNone)
    {
        ThemeEffectKind previousSelection = target == ThemeEffectTarget.Background ? selectedBackgroundKind : selectedGradientKind;

        List<ThemeEffectSettings> effects = ThemeSettingsStore.Shared.CurrentTheme.Effects.ToList();

        if (isNone) effects.RemoveAll(effect => effect.Target == target);
        else if (target == ThemeEffectTarget.Gradient)
        {
            bool alreadyEnabled = effects.Any(effect => effect.Target == target && effect.Kind == kind && effect.IsEnabled);

            effects.RemoveAll(effect => effect.Target == target);

            if (!alreadyEnabled) effects.Add(CreateEffect(kind, target, enabled: true));
        }
        else
        {
            int index = effects.FindIndex(effect => effect.Target == target && effect.Kind == kind);

            if (index >= 0) effects[index] = effects[index] with { IsEnabled = !effects[index].IsEnabled };
            else effects.Add(CreateEffect(kind, target, enabled: true));
        }

        SaveTheme(ThemeSettingsStore.Shared.CurrentTheme with { Effects = effects.ToArray() });

        ThemeEffectKind nextSelection = isNone ? ThemeEffectKind.None : kind;

        if (target == ThemeEffectTarget.Background) selectedBackgroundKind = nextSelection;
        else selectedGradientKind = nextSelection;

        BuildEffectGrid(
            target == ThemeEffectTarget.Background ? BackgroundGridHost : GradientGridHost,
            target,
            target == ThemeEffectTarget.Background ? BackgroundKinds : GradientKinds);

        if (previousSelection != nextSelection) RefreshEffectSelection(target);
    }

    private void SelectEffectTab(ThemeEffectTarget target, ThemeEffectKind kind)
    {
        if (target == ThemeEffectTarget.Background) selectedBackgroundKind = kind;
        else selectedGradientKind = kind;

        RefreshEffectSelection(target);
    }

    private void UpdateSelected(ThemeEffectTarget target, ThemeEffectKind kind, Func<ThemeEffectSettings, ThemeEffectSettings> change)
    {
        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;
        List<ThemeEffectSettings> effects = current.Effects.ToList();
        int index = effects.FindIndex(effect => effect.Target == target && effect.Kind == kind);

        if (index < 0) effects.Add(change(CreateEffect(kind, target)));
        else effects[index] = change(effects[index]);

        SaveTheme(current with { Effects = effects.ToArray() });
    }

    private ThemeEffectSettings GetOrCreateSettings(ThemeEffectTarget target, ThemeEffectKind kind) =>
        Theme.Effects.FirstOrDefault(effect => effect.Target == target && effect.Kind == kind) ?? CreateEffect(kind, target);

    private static ThemeEffectSettings CreateEffect(ThemeEffectKind kind, ThemeEffectTarget target, bool enabled = false) => new()
    {
        Kind = kind, 
        Target = target, 
        IsEnabled = enabled,
        Density = 1, 
        Speed = 0.7f, 
        Intensity = 0.8f, 
        Opacity = 0.35f,
        Scale = 1, 
        Softness = 0.5f, 
        BlurRadius = kind switch
        {
            ThemeEffectKind.BackgroundBlur => 8f,
            ThemeEffectKind.Aurora => 7f,
            ThemeEffectKind.Highlights => 3f,
            ThemeEffectKind.LightFlares => 6f,
            _ => 0f
        },
        Color = ColorRgba.FromHex("#6EE7D8"), 
        SecondaryColor = ColorRgba.FromHex("#A78BFA")
    };

    private static string IconKey(ThemeEffectKind kind) => kind switch
    {
        ThemeEffectKind.MatrixRain => "matrixrain",
        ThemeEffectKind.WaveLines => "wavelines",
        ThemeEffectKind.NeonGrid => "neongrid",
        ThemeEffectKind.LightRays => "lightrays",
        ThemeEffectKind.OrbitRings => "orbitrings",
        ThemeEffectKind.SoftGlow => "softglow",
        ThemeEffectKind.BackgroundBlur => "blur",
        ThemeEffectKind.LightFlares => "lightflares",
        ThemeEffectKind.GradientFlow => "gradientflow",
        ThemeEffectKind.GradientHueCycle => "gradienthuecycle",
        ThemeEffectKind.GradientPulse => "gradientpulse",
        ThemeEffectKind.GradientRipple => "gradientripple",
        _ => kind.ToString().ToLowerInvariant()
    };

    private static string EffectName(ThemeEffectKind kind) => kind switch
    {
        ThemeEffectKind.None => "Без эффектов",
        ThemeEffectKind.Particles => "Частицы",
        ThemeEffectKind.Dust => "Пыль",
        ThemeEffectKind.Stars => "Звёзды",
        ThemeEffectKind.Bokeh => "Боке",
        ThemeEffectKind.Snow => "Снег",
        ThemeEffectKind.Rain => "Дождь",
        ThemeEffectKind.MatrixRain => "Цифровой дождь",
        ThemeEffectKind.Aurora => "Полярное сияние",
        ThemeEffectKind.WaveLines => "Волновые линии",
        ThemeEffectKind.Scanlines => "Сканирующие линии",
        ThemeEffectKind.NeonGrid => "Неоновая сетка",
        ThemeEffectKind.Fireflies => "Светлячки",
        ThemeEffectKind.Noise => "Зернистость",
        ThemeEffectKind.LightRays => "Световые лучи",
        ThemeEffectKind.Vignette => "Виньетка",
        ThemeEffectKind.OrbitRings => "Орбитальные кольца",
        ThemeEffectKind.SoftGlow => "Мягкое свечение",
        ThemeEffectKind.BackgroundBlur => "Размытие",
        ThemeEffectKind.Highlights => "Движущиеся блики",
        ThemeEffectKind.LightFlares => "Световые вспышки",
        ThemeEffectKind.GradientFlow => "Поток",
        ThemeEffectKind.GradientHueCycle => "Цикл оттенков",
        ThemeEffectKind.GradientPulse => "Пульсация",
        ThemeEffectKind.GradientRipple => "Волны",
        _ => kind.ToString()
    };
}
