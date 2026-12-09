using ColorPicker.Maui.Enums;
using IKP.ThemeLibs.ColorPicker.Controls;
using Theme.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
using Theme.Maui.Services;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;
using ColorRgba = ColorCoreLib.Models.ColorRgba;

namespace Theme.Maui.Pages.Settings;

public partial class EffectsSettingsPage : ThemePage
{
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

    protected override void OnAppearing()
    {
        base.OnAppearing();

        RefreshFromStore();
    }

    public void RefreshFromStore()
    {
        Theme = ThemeSettingsStore.Shared.CurrentTheme;
        ThemeEffectSettings? activeBg = Theme.Effects.FirstOrDefault(e => e.Target == ThemeEffectTarget.Background && e.IsEnabled);
        ThemeEffectSettings? activeGradient = Theme.Effects.FirstOrDefault(e => e.Target == ThemeEffectTarget.Gradient && e.IsEnabled);
        
        if (activeBg is not null) selectedBackgroundKind = activeBg.Kind;
        if (activeGradient is not null) selectedGradientKind = activeGradient.Kind;
        
        BuildPage();
    }

    private void BuildPage()
    {
        VerticalStackLayout content = new()
        {
            Spacing = 10,
            Padding = new Thickness(2, 3, 2, 10),
            MaximumWidthRequest = 900,
            HorizontalOptions = LayoutOptions.Center
        };

        content.Children.Add(Heading("Эффекты фона", "Выберите несколько слоёв. Нажмите на карточку повторно, чтобы отключить эффект."));
        content.Children.Add(SectionTitle("ЗАТЕМНЕНИЕ СОДЕРЖИМОГО"));
        content.Children.Add(BuildOverlayControl());
        content.Children.Add(SectionTitle("СЛОИ ФОНА"));
        content.Children.Add(BuildEffectGrid(ThemeEffectTarget.Background, BackgroundKinds));
        content.Children.Add(SectionTitle("НАСТРОЙКИ ЭФФЕКТА"));
        content.Children.Add(BuildEffectTabs(ThemeEffectTarget.Background, BackgroundKinds, selectedBackgroundKind));
        content.Children.Add(BuildSettingsPanel(ThemeEffectTarget.Background, selectedBackgroundKind));

        if (Theme.BackgroundKind == ThemeBackgroundKind.Gradient)
        {
            content.Children.Add(SectionTitle("ЭФФЕКТ ГРАДИЕНТА"));
            content.Children.Add(Muted("Для градиента можно выбрать только один динамический эффект. Выбор другого автоматически заменит текущий."));
            content.Children.Add(BuildEffectGrid(ThemeEffectTarget.Gradient, GradientKinds));
            content.Children.Add(BuildEffectTabs(ThemeEffectTarget.Gradient, GradientKinds, selectedGradientKind));
            content.Children.Add(BuildSettingsPanel(ThemeEffectTarget.Gradient, selectedGradientKind));
        }

        ScrollView scroll = new() 
        { 
            Content = content, 
            VerticalScrollBarVisibility = ScrollBarVisibility.Never 
        };
        
        PageRoot.Children.Clear();
        
        PageRoot.Padding = new Thickness(2, 3);
        
        PageRoot.Children.Add(scroll);
    }

    private View Heading(string title, string description)
    {
        VerticalStackLayout box = new() { Spacing = 4 };
        
        box.Children.Add(new Label { Text = title, FontSize = 24, FontAttributes = FontAttributes.Bold });
        box.Children.Add(Muted(description));
        
        return box;
    }

    private static Label SectionTitle(string text)
    {
        Label label = new() 
        { 
            Text = text, 
            FontSize = 9, 
            CharacterSpacing = 1.5, 
            FontAttributes = FontAttributes.Bold 
        };
        
        SettingsVisuals.ApplyMuted(label);
        
        return label;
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

    private View BuildOverlayControl()
    {
        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;
        Label valueLabel = new() 
        { 
            Text = $"{current.OverlayOpacity:P0}", 
            FontSize = 10 
        };

        SettingsVisuals.ApplyAccent(valueLabel);

        Slider slider = new()
        {
            Minimum = 0,
            Maximum = 0.8,
            Value = current.OverlayOpacity
        };
        slider.ValueChanged += (_, e) =>
        {
            valueLabel.Text = $"{e.NewValue:P0}";
            ThemeProfile latest = ThemeSettingsStore.Shared.CurrentTheme;

            SaveTheme(latest with { OverlayOpacity = (float)e.NewValue });
        };

        Grid header = new()
        {
            ColumnDefinitions = new ColumnDefinitionCollection 
            { 
                new(GridLength.Star), 
                new(GridLength.Auto)
            }
        };
        Label title = new() 
        { 
            Text = "Интенсивность затемнения", 
            FontSize = 11 
        };

        SettingsVisuals.ApplyText(title);
        header.Add(title, 0, 0);
        header.Add(valueLabel, 1, 0);

        VerticalStackLayout control = new() { Spacing = 2 };

        control.Children.Add(header);
        control.Children.Add(slider);

        return control;
    }

    private View BuildEffectGrid(ThemeEffectTarget target, ThemeEffectKind[] kinds)
    {
        Grid grid = new() 
        { 
            ColumnDefinitions = new ColumnDefinitionCollection 
            { 
                new(new GridLength(1, GridUnitType.Star)),
                new(new GridLength(1, GridUnitType.Star)), 
                new(new GridLength(1, GridUnitType.Star)) 
            }, 
            ColumnSpacing = 8, 
            RowSpacing = 8 
        };
        int index = 0;
        
        for (int row = 0; row < (kinds.Length + 1 + 2) / 3; row++) grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
       
        AddEffectCard(grid, target, ThemeEffectKind.None, index++, isNone: true);
       
        foreach (ThemeEffectKind kind in kinds) AddEffectCard(grid, target, kind, index++, isNone: false);
        
        return grid;
    }

    private void AddEffectCard(Grid grid, ThemeEffectTarget target, ThemeEffectKind kind, int index, bool isNone)
    {
        bool enabled = !isNone && Theme.Effects.Any(item => item.Target == target && item.Kind == kind && item.IsEnabled);
        bool noneSelected = isNone && !Theme.Effects.Any(item => item.Target == target && item.IsEnabled);
       
        Border card = new()
        {
            WidthRequest = 180,
            MaximumWidthRequest = 180,
            HeightRequest = 76,
            HorizontalOptions = LayoutOptions.Center,
            Padding = new Thickness(6, 7),
            StrokeThickness = enabled || noneSelected ? 1.5 : 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 }
        };

        SettingsVisuals.ApplySurface(card, enabled || noneSelected);
        
        VerticalStackLayout stack = new() 
        { 
            Spacing = 5, 
            HorizontalOptions = LayoutOptions.Center, 
            VerticalOptions = LayoutOptions.Center 
        };
        
        stack.Children.Add(new SettingsIconView(isNone ? "none" : IconKey(kind), enabled || noneSelected ? Color.FromArgb("#DDE5FF") : Color.FromArgb("#A7B6D4")) { WidthRequest = 25, HeightRequest = 25 });
        
        Label effectLabel = new()
        {
            Text = isNone ? "Без эффектов" : EffectName(kind),
            FontSize = 10, HorizontalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.TailTruncation
        };

        SettingsVisuals.ApplyText(effectLabel);
        stack.Children.Add(effectLabel);

        if (enabled)
        {
            Label enabledLabel = new() 
            { 
                Text = "ВКЛЮЧЕНО", 
                FontSize = 7, 
                CharacterSpacing = 0.8 
            };

            SettingsVisuals.ApplyAccent(enabledLabel);
            stack.Children.Add(enabledLabel);
        }

        card.Content = stack;

        Grid tile = new() { HeightRequest = 89 };

        tile.Children.Add(card);

        Button hitTarget = new()
        {
            Text = string.Empty,
            BackgroundColor = Colors.Transparent,
            BorderWidth = 0,
            Padding = 0,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill,
            AutomationId = $"effect-{target}-{kind}"
        };

        hitTarget.Clicked += (_, _) => ToggleEffect(target, kind, isNone);

        tile.Children.Add(hitTarget);
        grid.Add(tile, index % 3, index / 3);
    }

    private View BuildEffectTabs(ThemeEffectTarget target, ThemeEffectKind[] kinds, ThemeEffectKind selected)
    {
        FlexLayout row = new()
        {
            Direction = FlexDirection.Row,
            Wrap = FlexWrap.Wrap,
            JustifyContent = FlexJustify.Start,
            AlignItems = FlexAlignItems.Start
        };

        foreach (ThemeEffectKind kind in kinds)
        {
            bool active = kind == selected;
            Border tab = new()
            {
                Padding = new Thickness(9, 8),
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 12 }
            };

            SettingsVisuals.ApplySurface(tab, active);

            VerticalStackLayout content = new() 
            { 
                Spacing = 4, 
                HorizontalOptions = LayoutOptions.Center 
            };
            
            content.Children.Add(new SettingsIconView(IconKey(kind), active ? Color.FromArgb("#DDE5FF") : Color.FromArgb("#A7B6D4")) { WidthRequest = 19, HeightRequest = 19 });
           
            Label effectLabel = new() 
            { 
                Text = EffectName(kind), 
                FontSize = 9 
            };

            SettingsVisuals.ApplyText(effectLabel);
            content.Children.Add(effectLabel);

            tab.Content = content;
            Grid tabHitSurface = new();

            tabHitSurface.Children.Add(tab);

            Button tabHitTarget = new()
            {
                Text = string.Empty,
                BackgroundColor = Colors.Transparent,
                BorderWidth = 0,
                Padding = 0,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill,
                AutomationId = $"effect-tab-{target}-{kind}"
            };

            tabHitTarget.Clicked += (_, _) => SelectEffectTab(target, kind);
            tabHitSurface.Children.Add(tabHitTarget);
            tabHitSurface.Margin = new Thickness(0, 0, 6, 6);

            row.Children.Add(tabHitSurface);
        }

        return row;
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

        panel.Children.Add(BuildSlider("Плотность", effect.Density, 0.05, 4, v => UpdateSelected(target, kind, e => e with { Density = v }), "0.0"));
        panel.Children.Add(BuildSlider("Скорость", effect.Speed, 0, 4, v => UpdateSelected(target, kind, e => e with { Speed = v }), "0.0"));
        panel.Children.Add(BuildSlider("Интенсивность", effect.Intensity, 0, 2, v => UpdateSelected(target, kind, e => e with { Intensity = v }), "0.0"));
        panel.Children.Add(BuildSlider("Прозрачность", effect.Opacity, 0, 1, v => UpdateSelected(target, kind, e => e with { Opacity = v }), "P0"));
        panel.Children.Add(BuildSlider("Масштаб", effect.Scale, 0.1, 8, v => UpdateSelected(target, kind, e => e with { Scale = v }), "0.0"));
        panel.Children.Add(BuildSlider("Мягкость свечения", effect.Softness, 0, 1, v => UpdateSelected(target, kind, e => e with { Softness = v }), "P0"));
        panel.Children.Add(BuildSlider("Радиус свечения / размытия", effect.BlurRadius, 0, 24, v => UpdateSelected(target, kind, e => e with { BlurRadius = v }), "0.0"));

        Grid panelRoot = new();
        Border settingsCard = new()
        {
            Padding = 14,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 17 },
            Content = panel
        };

        SettingsVisuals.ApplySurface(settingsCard);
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

            SettingsVisuals.ApplySurface(popupCard, elevated: true);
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
                    if (secondarySwatch is not null) secondarySwatch.BackgroundColor = ToMauiColor(color);

                    UpdateSelected(target, kind, current => current with { SecondaryColor = color });
                }
                else
                {
                    primarySwatch.BackgroundColor = ToMauiColor(color);

                    UpdateSelected(target, kind, current => current with { Color = color });
                }
            };
        }
        if (Theme.Effects.Any(e => e.Kind == kind && e.Target == target && e.IsEnabled))
        {
            Button disable = new() 
            { 
                Text = "Отключить выбранный эффект", 
                FontSize = 11, 
                HeightRequest = 40 
            };
            disable.Clicked += (_, _) => ToggleEffect(target, kind, false);

            panel.Children.Add(disable);
        }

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
        Border swatch = new()
        {
            WidthRequest = 38,
            HeightRequest = 38,
            Padding = 0,
            BackgroundColor = ToMauiColor(color),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 9 }
        };

        swatch.SetDynamicResource(Border.StrokeProperty, "Theme.Colors.Border");

        return swatch;
    }

    private static Color ToMauiColor(ColorRgba color) => new(color.R, color.G, color.B, color.A);

    private static bool UsesPrimaryColor(ThemeEffectKind kind) =>
        kind is not (ThemeEffectKind.None or ThemeEffectKind.BackgroundBlur or ThemeEffectKind.Vignette);

    private static bool UsesSecondaryColor(ThemeEffectKind kind) =>
        kind is ThemeEffectKind.Particles or ThemeEffectKind.Dust or ThemeEffectKind.Stars or
            ThemeEffectKind.Bokeh or ThemeEffectKind.Snow or ThemeEffectKind.Fireflies or
            ThemeEffectKind.Aurora or ThemeEffectKind.WaveLines or ThemeEffectKind.OrbitRings or
            ThemeEffectKind.SoftGlow or ThemeEffectKind.Highlights or ThemeEffectKind.LightFlares;

    private View BuildSlider(string title, float value, double min, double max, Action<float> changed, string format)
    {
        Slider slider = new() { Minimum = min, Maximum = max, Value = Math.Clamp(value, (float)min, (float)max) };
        Label valueLabel = new() { Text = Format(value, format), FontSize = 10 };
        SettingsVisuals.ApplyText(valueLabel);

        slider.ValueChanged += (_, e) =>
        {
            valueLabel.Text = Format((float)e.NewValue, format);
            changed((float)e.NewValue);
        };

        Grid header = new() { ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Star), new(GridLength.Auto) } };

        header.Add(new Label { Text = title, FontSize = 11 }, 0, 0);
        header.Add(valueLabel, 1, 0);

        VerticalStackLayout box = new() { Spacing = 0 };

        box.Children.Add(header);
        box.Children.Add(slider);

        return box;
    }

    private void ToggleEffect(ThemeEffectTarget target, ThemeEffectKind kind, bool isNone)
    {
        List<ThemeEffectSettings> effects = ThemeSettingsStore.Shared.CurrentTheme.Effects.ToList();

        if (isNone)
        {
            effects.RemoveAll(effect => effect.Target == target);
        }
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

        if (target == ThemeEffectTarget.Background) selectedBackgroundKind = kind;
        else selectedGradientKind = kind;

        Dispatcher.Dispatch(BuildPage);
    }

    private void SelectEffectTab(ThemeEffectTarget target, ThemeEffectKind kind)
    {
        if (target == ThemeEffectTarget.Background) selectedBackgroundKind = kind;
        else selectedGradientKind = kind;

        Dispatcher.Dispatch(BuildPage);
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
        BlurRadius = kind == ThemeEffectKind.BackgroundBlur ? 8f : 0f,
        Color = ColorRgba.FromHex("#6EE7D8"), 
        SecondaryColor = ColorRgba.FromHex("#A78BFA")
    };

    private static string Format(float value, string format) => format == "P0" ? value.ToString("P0") : value.ToString(format);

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