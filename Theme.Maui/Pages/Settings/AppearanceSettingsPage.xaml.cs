using ColorAnalysisLib.Models;
using ColorCoreLib.Models;
using ColorPicker.Maui.Enums;
using IKP.ThemeLibs.ColorPicker.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Layouts;
using System.Diagnostics;
using Switch = Microsoft.Maui.Controls.Switch;
using System.Text.RegularExpressions;
using Theme.Maui.Controls;
using Theme.Maui.Services;
using ThemeAudio.Maui.Models;
using ThemeCoreLib.Enums;
using ThemeCoreLib.Models;

namespace Theme.Maui.Pages.Settings;

public partial class AppearanceSettingsPage : ThemePage
{
    private static readonly (string Key, string Title, string Icon, ThemeBackgroundKind Kind)[] BaseTabs =
    [
        ("solid", "Цвет", "solid", ThemeBackgroundKind.Solid),
        ("gradient", "Градиент", "gradient", ThemeBackgroundKind.Gradient),
        ("palette", "Палитра", "palette", ThemeBackgroundKind.Palette),
        ("image", "Изображение", "image", ThemeBackgroundKind.Image),
        ("video", "Видео", "video", ThemeBackgroundKind.Video),
        ("audio", "Аудио", "audio", ThemeBackgroundKind.Audio)
    ];

    private readonly AudioSettingsPage audioSettingsPage = new();
    private readonly View audioSettingsContent;
    private readonly Dictionary<string, ColorPickerView> colorPickers = new(StringComparer.Ordinal);
    private readonly MediaFramingEditorView imageFraming = new();
    private readonly MediaFramingEditorView videoFraming = new();
    private readonly MediaFramingEditorView youtubeFraming = new();
    private readonly Image youtubePreview = new() { Aspect = Aspect.AspectFill };
    private readonly MediaFormatSettingsView imageFormats;
    private readonly MediaFormatSettingsView videoFormats;
    private readonly Entry imageSource = new() { Placeholder = "Путь к файлу или HTTPS-ссылка" };
    private readonly Entry videoSource = new() { Placeholder = "Путь к видео или HTTPS-ссылка" };
    private readonly Entry youtubeSource = new() { Placeholder = "https://youtu.be/…" };
    private readonly Slider videoStart = new() 
    { 
        Minimum = 0, 
        Maximum = 600, 
        Value = 0 
    };
    private readonly Slider videoEnd = new() 
    { 
        Minimum = 0, 
        Maximum = 600, 
        Value = 0 
    };
    private readonly VideoTrimTimelineView trimTimeline = new() 
    { 
        MaximumSeconds = 600, 
        HeightRequest = 74 
    };
    private readonly Label status = new() { FontSize = 10 };
    private readonly Switch muteVideo = new() { IsToggled = true };
    private readonly FlexLayout tabStrip = new()
    {
        Direction = FlexDirection.Row, 
        Wrap = FlexWrap.Wrap,
        JustifyContent = FlexJustify.Start, 
        AlignItems = FlexAlignItems.Center
    };
    private readonly HorizontalStackLayout interfaceModeSelector = new()
    {
        Spacing = 7,
        VerticalOptions = LayoutOptions.Center
    };
    private readonly FlexLayout videoModeTabs = new()
    {
        Direction = FlexDirection.Row, 
        Wrap = FlexWrap.Wrap,
        JustifyContent = FlexJustify.Start, 
        AlignItems = FlexAlignItems.Center
    };
    private readonly ContentView tabContent = new();
    private readonly Dictionary<string, View> tabViews = new(StringComparer.Ordinal);
    private readonly ContentView videoModeContent = new();
    private View? localVideoContent;
    private View? youtubeVideoContent;
    private View? videoRealLiveControls;
    private RealLiveSettingsView? videoLiveSettings;
    private RealLiveSettingsView? wallpaperLiveSettings;
    private readonly Image imagePreview = new() { Aspect = Aspect.AspectFill };
    private readonly ThemeVideoView videoPreview = new() 
    { 
        IsMuted = true, 
        IsLooping = true, 
        IsPlaying = true 
    };
    private readonly List<WallpaperEngineItem> wallpapers = [];
    private readonly MediaFramingEditorView wallpaperFraming = new();
    private readonly Image wallpaperFramingPreview = new() { Aspect = Aspect.AspectFill };
    private readonly ThemeVideoView wallpaperVideoFramingPreview = new() 
    { 
        IsMuted = true, 
        IsLooping = true, 
        IsPlaying = true 
    };
    private FlexLayout? wallpaperGrid;
    private VerticalStackLayout? imageFramingSection;
    private VerticalStackLayout? localVideoFileSettings;
    private VerticalStackLayout? youtubeVideoFileSettings;
    private VerticalStackLayout? wallpaperEditor;
    private Picker? imageFillPicker;
    private VerticalStackLayout? imageEditorSettings;
    private Label? imageEmptyState;
    private ThemeProfile loadedProfile;
    private ColorRgba selectedColor;
    private ColorGradient selectedGradient;
    private IReadOnlyList<ColorRgba> selectedPalette;
    private string selectedTab = "solid";
    private string videoMode = "local";
    private bool loadingControls;
    private bool isApplyingSource;
    private bool isPickingMedia;

    public void SetAudioVisualizerSink(Action<AudioTrackMetadata?, AudioSpectrumTrack?, TimeSpan, bool>? sink) => audioSettingsPage.SetVisualizerSink(sink);

    public void ShutdownAudio() => audioSettingsPage.ShutdownAudio();

    public AppearanceSettingsPage()
    {
        InitializeComponent();

        audioSettingsPage.SetEmbeddedMode();

        LoadSavedTheme();

        loadedProfile = ThemeSettingsStore.Shared.CurrentTheme;
        audioSettingsContent = audioSettingsPage.Body!;
        audioSettingsPage.Body = null;
        selectedColor = loadedProfile.BaseColor;
        selectedGradient = loadedProfile.Gradient;
        selectedPalette = loadedProfile.Palette;
        imageFormats = new MediaFormatSettingsView("Форматы изображений", "formats", loadedProfile.ImageExtensions);
        videoFormats = new MediaFormatSettingsView("Форматы видео", "formats", loadedProfile.VideoExtensions);

        BuildLayout();
        LoadProfileIntoControls();

        string initialTab = loadedProfile.BackgroundKind switch
        {
            ThemeBackgroundKind.Gradient => "gradient",
            ThemeBackgroundKind.Palette => "palette",
            ThemeBackgroundKind.Image => "image",
            ThemeBackgroundKind.Video or ThemeBackgroundKind.YouTube => "video",
            ThemeBackgroundKind.WallpaperEngine => "wallpaper",
            ThemeBackgroundKind.Audio => "audio",
            _ => "solid"
        };

        Dispatcher.Dispatch(() => SelectTabSafely(initialTab));

        imageFormats.EditRequested += async (_, _) => await EditExtensionsAsync(true);
        videoFormats.EditRequested += async (_, _) => await EditExtensionsAsync(false);
        imageFraming.TransformChanged += (scale, x, y, final) => ApplyFraming(ThemeBackgroundKind.Image, scale, x, y, final);
        videoFraming.TransformChanged += (scale, x, y, final) => ApplyFraming(ThemeBackgroundKind.Video, scale, x, y, final);
        youtubeFraming.TransformChanged += (scale, x, y, final) => ApplyFraming(ThemeBackgroundKind.YouTube, scale, x, y, final);
        wallpaperFraming.TransformChanged += (scale, x, y, final) => ApplyFraming(ThemeBackgroundKind.WallpaperEngine, scale, x, y, final);

        imageSource.TextChanged += (_, _) => UpdateImagePreview();
        videoSource.TextChanged += (_, _) => UpdateVideoPreview();
        youtubeSource.TextChanged += (_, _) =>
        {
            bool valid = IsYouTubeUrl(youtubeSource.Text);

            if (youtubeVideoFileSettings is not null) youtubeVideoFileSettings.IsVisible = valid && videoMode == "youtube";
            if (!valid)
            {
                youtubePreview.Source = null;

                return;
            }

            UpdateYouTubePreview();
            ApplyVideoSource(ThemeBackgroundKind.YouTube, youtubeSource.Text);
        };
        videoStart.ValueChanged += (_, e) => { trimTimeline.StartSeconds = (float)e.NewValue; ApplyVideoTrim(); };
        videoEnd.ValueChanged += (_, e) => { trimTimeline.EndSeconds = (float)e.NewValue; ApplyVideoTrim(); };
        trimTimeline.RangeChanged += (start, end) =>
        {
            if (Math.Abs(videoStart.Value - start) > 0.1) videoStart.Value = start;
            if (Math.Abs(videoEnd.Value - end) > 0.1) videoEnd.Value = end;
        };
    }

    private ColorPickerView GetOrCreateColorPicker(string key)
    {
        if (colorPickers.TryGetValue(key, out ColorPickerView? existing)) return existing;

        ColorPickerView picker = new()
        {
            Mode = key switch
            {
                "gradient" => ColorPickerMode.Gradient,
                "palette" => ColorPickerMode.Palette,
                _ => ColorPickerMode.Color
            },
            ShowModeSelector = false,
            ShowChannelEntries = false,
            HeightRequest = 560,
            MaximumWidthRequest = 680,
            HorizontalOptions = LayoutOptions.Center,
            SelectedColor = selectedColor
        };

        if (key == "gradient") picker.SelectedGradient = selectedGradient;

        picker.SelectedColorChanged += color =>
        {
            if (loadingControls || selectedTab != key) return;

            selectedColor = color;

            ApplyCurrentSelection(key);
        };

        if (key == "gradient")
        {
            picker.SelectedGradientChanged += gradient =>
            {
                if (loadingControls || selectedTab != key) return;

                selectedGradient = gradient;

                ApplyCurrentSelection(key);
            };
        }
        if (key == "palette")
        {
            picker.SelectedPaletteChanged += palette =>
            {
                if (loadingControls || selectedTab != key) return;

                selectedPalette = palette;

                ApplyCurrentSelection(key);
            };
        }

        colorPickers.Add(key, picker);

        return picker;
    }

    private void SynchronizeColorPickers()
    {
        bool previousLoadingState = loadingControls;
        loadingControls = true;

        try
        {
            foreach (KeyValuePair<string, ColorPickerView> entry in colorPickers)
            {
                entry.Value.SelectedColor = selectedColor;

                if (entry.Key == "gradient") entry.Value.SelectedGradient = selectedGradient;
            }
        }
        finally
        {
            loadingControls = previousLoadingState;
        }
    }

    private void BuildLayout()
    {
        Grid layout = new()
        {
            RowDefinitions = new RowDefinitionCollection
            {
                new(GridLength.Auto), 
                new(GridLength.Auto), 
                new(GridLength.Auto),
                new(new GridLength(1, GridUnitType.Star)), 
                new(GridLength.Auto)
            },
            RowSpacing = 10
        };
        VerticalStackLayout heading = new() { Spacing = 3 };

        heading.Children.Add(new Label 
        { 
            Text = "Внешний вид", 
            FontSize = 24, 
            FontAttributes = FontAttributes.Bold 
        });
        heading.Children.Add(Muted("Выберите фон. Изменения вступают в силу сразу и сохраняются автоматически."));
        layout.Add(heading, 0, 0);

        foreach (var tab in GetTabs()) tabStrip.Children.Add(CreateTab(tab.Key, tab.Title, tab.Icon));

        layout.Add(tabStrip, 0, 1);
        layout.Add(interfaceModeSelector, 0, 2);

        ScrollView contentScroll = new()
        {
            Content = tabContent,
            VerticalScrollBarVisibility = ScrollBarVisibility.Never,
            MaximumWidthRequest = 1240,
            HorizontalOptions = LayoutOptions.Center
        };
        tabStrip.MaximumWidthRequest = 1240;
        tabStrip.HorizontalOptions = LayoutOptions.Center;
        interfaceModeSelector.MaximumWidthRequest = 900;
        interfaceModeSelector.HorizontalOptions = LayoutOptions.Center;

        layout.Add(contentScroll, 0, 3);

        VerticalStackLayout bottom = new() { Spacing = 5 };

        bottom.Children.Add(status);
        layout.Add(bottom, 0, 4);

        PageRoot.Children.Clear();

        PageRoot.Padding = new Thickness(2, 4);

        PageRoot.Children.Add(layout);
    }

    private IEnumerable<(string Key, string Title, string Icon, ThemeBackgroundKind Kind)> GetTabs()
    {
        foreach (var tab in BaseTabs) yield return tab;

        if (WallpaperEngineService.IsInstalled())
            yield return ("wallpaper", "Wallpaper Engine", "wallpaper", ThemeBackgroundKind.WallpaperEngine);
    }

    private View CreateTab(string key, string title, string icon)
    {
        Border item = new()
        {
            Padding = new Thickness(11, 8),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 13 },
            Margin = new Thickness(0, 0, 6, 6)
        };

        SettingsVisuals.ApplySurface(item);

        HorizontalStackLayout row = new() 
        { 
            Spacing = 7, 
            VerticalOptions = LayoutOptions.Center 
        };

        row.Children.Add(new SettingsIconView(icon, Color.FromArgb("#B8C6E2")) 
        { 
            WidthRequest = 18, 
            HeightRequest = 18 
        });

        Label titleLabel = new() 
        { 
            Text = title, 
            FontSize = 11, 
            VerticalOptions = LayoutOptions.Center 
        };

        SettingsVisuals.ApplyText(titleLabel);

        row.Children.Add(titleLabel);

        item.Content = row;

        item.GestureRecognizers.Add(new TapGestureRecognizer 
        { 
            Command = new Command(() => Dispatcher.Dispatch(() => SelectTabSafely(key))) 
        });

        item.BindingContext = key;

        return item;
    }

    private void RefreshStoredProfileState()
    {
        loadedProfile = ThemeSettingsStore.Shared.CurrentTheme;
        Theme = loadedProfile;

        bool previousLoading = loadingControls;
        loadingControls = true;

        try
        {
            imageSource.Text = loadedProfile.BackgroundSources.Image ??
                (loadedProfile.BackgroundKind == ThemeBackgroundKind.Image ? loadedProfile.Source : null);
            videoSource.Text = loadedProfile.BackgroundSources.Video ??
                (loadedProfile.BackgroundKind == ThemeBackgroundKind.Video ? loadedProfile.Source : null);
            youtubeSource.Text = loadedProfile.BackgroundSources.YouTube ??
                (loadedProfile.BackgroundKind == ThemeBackgroundKind.YouTube ? loadedProfile.Source : null);

            videoMode = loadedProfile.BackgroundKind == ThemeBackgroundKind.YouTube ||
                        (loadedProfile.BackgroundKind != ThemeBackgroundKind.Video &&
                         loadedProfile.LastVideoKind == ThemeBackgroundKind.YouTube) ? "youtube" : "local";
            videoStart.Value = loadedProfile.VideoStartSeconds;
            videoEnd.Value = loadedProfile.VideoEndSeconds;
            muteVideo.IsToggled = loadedProfile.MuteVideo;

            imageFormats.SetExtensions(loadedProfile.ImageExtensions);
            videoFormats.SetExtensions(loadedProfile.VideoExtensions);
        }
        finally 
        { 
            loadingControls = previousLoading; 
        }

        selectedColor = loadedProfile.BaseColor;
        selectedGradient = loadedProfile.Gradient;
        selectedPalette = loadedProfile.Palette;

        SynchronizeColorPickers();
    }

    private void ClearPreviousTabSelection(string tabKey)
    {
        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;

        switch (tabKey)
        {
            case "image":
                imagePreview.Source = null;

                ApplyProfile(current with
                {
                    BackgroundSources = current.BackgroundSources.Set(ThemeBackgroundKind.Image, null),
                    BackgroundKind = current.BackgroundKind == ThemeBackgroundKind.Image
                        ? ThemeBackgroundKind.Solid : current.BackgroundKind,
                    Source = current.BackgroundKind == ThemeBackgroundKind.Image ? null : current.Source
                }, restoreModeSource: false);
                break;
            case "video":
                videoPreview.IsPlaying = false;
                videoPreview.Source = null;
                youtubePreview.Source = null;
                videoMode = "local";

                ApplyProfile(current with
                {
                    BackgroundSources = current.BackgroundSources
                        .Set(ThemeBackgroundKind.Video, null)
                        .Set(ThemeBackgroundKind.YouTube, null),
                    BackgroundKind = current.BackgroundKind is ThemeBackgroundKind.Video or ThemeBackgroundKind.YouTube
                        ? ThemeBackgroundKind.Solid : current.BackgroundKind,
                    Source = current.BackgroundKind is ThemeBackgroundKind.Video or ThemeBackgroundKind.YouTube ? null : current.Source
                }, restoreModeSource: false);
                break;
            case "audio":
                audioSettingsPage.ClearSelectedSource();
                break;
            case "wallpaper":
                wallpaperVideoFramingPreview.IsPlaying = false;
                wallpaperVideoFramingPreview.Source = null;
                wallpaperFramingPreview.Source = null;

                ApplyProfile(current with
                {
                    BackgroundSources = current.BackgroundSources.Set(ThemeBackgroundKind.WallpaperEngine, null),
                    BackgroundKind = current.BackgroundKind == ThemeBackgroundKind.WallpaperEngine
                        ? ThemeBackgroundKind.Solid : current.BackgroundKind,
                    Source = current.BackgroundKind == ThemeBackgroundKind.WallpaperEngine ? null : current.Source
                }, restoreModeSource: false);
                UpdateWallpaperFramingPreview(null);
                break;
        }
    }

    private void SelectTab(string key)
    {
        if (!string.Equals(selectedTab, key, StringComparison.Ordinal))
            ClearPreviousTabSelection(selectedTab);
        selectedTab = key;
        RefreshStoredProfileState();
        videoLiveSettings?.Refresh(loadedProfile);
        wallpaperLiveSettings?.Refresh(loadedProfile);

        if (!tabViews.TryGetValue(key, out View? content))
        {
            content = BuildTabContent(key);

            tabViews.Add(key, content);
        }

        tabContent.Content = content;

        if (key == "audio") Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(100), audioSettingsPage.RefreshFromStore);
        if (key == "wallpaper") UpdateWallpaperFramingPreview(null);
        else wallpaperVideoFramingPreview.IsPlaying = false;

        foreach (Border border in tabStrip.Children.OfType<Border>())
        {
            bool selected = (string)border.BindingContext == key;

            SettingsVisuals.ApplySurface(border, selected);
        }

        UpdateInterfaceModeSelector();

        status.Text = string.Empty;
    }

    private void SelectTabSafely(string key)
    {
        try
        {
            SelectTab(key);
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Appearance tab '{key}' failed: {exception}");

            status.Text = $"Не удалось открыть раздел: {exception.Message}";
        }
    }

    private void UpdateInterfaceModeSelector()
    {
        bool supported = selectedTab is "image" or "video" or "audio" or "wallpaper" or "gradient" or "palette";

        interfaceModeSelector.IsVisible = supported;

        interfaceModeSelector.Children.Clear();

        if (!supported) return;

        Label caption = new() 
        { 
            Text = "ФОРМИРОВАНИЕ ИНТЕРФЕЙСА", 
            FontSize = 9, 
            CharacterSpacing = 1.1 
        };

        SettingsVisuals.ApplyMuted(caption);

        interfaceModeSelector.Children.Add(caption);

        ThemeInterfaceColorMode mode = ThemeSettingsStore.Shared.CurrentTheme.InterfaceColorMode;

        interfaceModeSelector.Children.Add(
            CreateInterfaceModeChoice(ThemeInterfaceColorMode.Solid, "Одноцветный", mode == ThemeInterfaceColorMode.Solid));
        interfaceModeSelector.Children.Add(
            CreateInterfaceModeChoice(ThemeInterfaceColorMode.Gradient, "Градиентный", mode == ThemeInterfaceColorMode.Gradient));
    }

    private View CreateInterfaceModeChoice(ThemeInterfaceColorMode mode, string title, bool selected)
    {
        Border choice = new()
        {
            Padding = new Thickness(10, 6),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 11 }
        };

        SettingsVisuals.ApplySurface(choice, selected);

        Label label = new() 
        { 
            Text = title, 
            FontSize = 10, 
            FontAttributes = FontAttributes.Bold 
        };

        SettingsVisuals.ApplyText(label);

        choice.Content = label;

        choice.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() =>
            {
                ApplyProfile(ThemeSettingsStore.Shared.CurrentTheme with { InterfaceColorMode = mode });
                UpdateInterfaceModeSelector();
            })
        });

        return choice;
    }

    private void RestoreStoredFileBackground(string key)
    {
        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;

        switch (key)
        {
            case "image" when current.BackgroundKind != ThemeBackgroundKind.Image &&
                               IsValidLocalSource(imageSource.Text, loadedProfile.ImageExtensions):
                ApplyImageSource(imageSource.Text!);
                break;
            case "video" when current.BackgroundKind is not (ThemeBackgroundKind.Video or ThemeBackgroundKind.YouTube):
                if (videoMode == "youtube" && IsYouTubeUrl(youtubeSource.Text))
                    ApplyVideoSource(ThemeBackgroundKind.YouTube, youtubeSource.Text);
                else if (IsValidLocalSource(videoSource.Text, loadedProfile.VideoExtensions))
                    ApplyVideoSource(ThemeBackgroundKind.Video, videoSource.Text);
                break;
            case "wallpaper" when current.BackgroundKind != ThemeBackgroundKind.WallpaperEngine &&
                                  !string.IsNullOrWhiteSpace(current.BackgroundSources.WallpaperEngine):
                ApplyProfile(current with
                {
                    Name = "Wallpaper Engine",
                    BackgroundKind = ThemeBackgroundKind.WallpaperEngine,
                    Source = current.BackgroundSources.WallpaperEngine
                });
                break;
        }
    }

    private View BuildTabContent(string key)
    {
        if (key == "audio") return audioSettingsContent;

        VerticalStackLayout stack = new()
        {
            Spacing = 9,
            Padding = new Thickness(2, 3, 2, 10),
            MaximumWidthRequest = 760,
            HorizontalOptions = LayoutOptions.Center
        };

        switch (key)
        {
            case "solid":
            case "gradient":
            case "palette":
                ColorPickerView picker = GetOrCreateColorPicker(key);
                picker.MaximumWidthRequest = 680;
                picker.HorizontalOptions = LayoutOptions.Center;

                stack.Children.Add(picker);
                break;
            case "image":
                return BuildImageTab();
            case "video":
                stack.Children.Add(BuildVideoTab());
                break;
            case "wallpaper":
                stack.Children.Add(BuildWallpaperTab());
                break;
        }

        return stack;
    }

    private View BuildImageTab()
    {
        imageFraming.PreviewHeight = 320;

        imageFraming.SetPreview(imagePreview);
        imageFraming.SetTransform(loadedProfile.ImageScale, loadedProfile.ImageOffsetX, loadedProfile.ImageOffsetY);

        imagePreview.Aspect = GetImageAspect(loadedProfile.ImageFillMode);

        bool hasImage = IsValidLocalSource(imageSource.Text, loadedProfile.ImageExtensions);
        VerticalStackLayout previewColumn = new()
        {
            Spacing = 8,
            VerticalOptions = LayoutOptions.Start
        };

        imageEmptyState = Muted("Выберите изображение, чтобы настроить кадрирование и цвета интерфейса.");
        imageEmptyState.HorizontalTextAlignment = TextAlignment.Center;
        imageEmptyState.VerticalOptions = LayoutOptions.Center;
        imageEmptyState.HeightRequest = 320;

        previewColumn.Children.Add(imageEmptyState);

        imageFramingSection = new VerticalStackLayout
        {
            Spacing = 8,
            IsVisible = hasImage
        };

        imageFramingSection.Children.Add(imageFraming);
        previewColumn.Children.Add(imageFramingSection);

        imageEmptyState.IsVisible = !hasImage;

        VerticalStackLayout settings = new()
        {
            Spacing = 12,
            Padding = new Thickness(0, 0, 2, 8)
        };

        settings.Children.Add(BuildSourceCard("Фоновое изображение", imageSource, OnChooseImageClicked, imageFormats));

        Label selectedFile = Muted(SourceDisplayName(imageSource.Text) ?? "Файл не выбран");

        selectedFile.FontSize = 10;

        imageSource.TextChanged += (_, _) => selectedFile.Text = SourceDisplayName(imageSource.Text) ?? "Файл не выбран";

        settings.Children.Add(selectedFile);

        imageEditorSettings = new VerticalStackLayout
        {
            Spacing = 12,
            IsVisible = hasImage
        };

        Picker fillPicker = new()
        {
            Title = "Режим заполнения",
            ItemsSource = new[] { "Заполнить с обрезкой", "Вписать целиком", "Растянуть" },
            SelectedIndex = loadedProfile.ImageFillMode switch { "Contain" => 1, "Stretch" => 2, _ => 0 },
            HorizontalOptions = LayoutOptions.Fill
        };

        imageFillPicker = fillPicker;

        fillPicker.SelectedIndexChanged += (_, _) =>
        {
            if (fillPicker.SelectedIndex < 0) return;

            string mode = fillPicker.SelectedIndex switch
            {
                1 => "Contain",
                2 => "Stretch",
                _ => "Cover"
            };

            imagePreview.Aspect = GetImageAspect(mode);

            ApplyProfile(ThemeSettingsStore.Shared.CurrentTheme with { ImageFillMode = mode });
        };

        imageEditorSettings.Children.Add(InfoCard("РЕЖИМ ЗАПОЛНЕНИЯ", fillPicker));

        Label dimValue = Muted($"{loadedProfile.ImageOverlayOpacity:P0}");
        Slider dimSlider = new()
        {
            Minimum = 0,
            Maximum = 0.8,
            Value = loadedProfile.ImageOverlayOpacity
        };
        dimSlider.ValueChanged += (_, e) =>
        {
            dimValue.Text = $"{e.NewValue:P0}";

            ApplyProfile(ThemeSettingsStore.Shared.CurrentTheme with
            {
                ImageOverlayOpacity = (float)e.NewValue
            });
        };

        Grid dimHeader = new()
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new(GridLength.Star),
                new(GridLength.Auto)
            }
        };

        dimHeader.Add(new Label
        {
            Text = "Затемнение изображения",
            FontSize = 11,
            FontAttributes = FontAttributes.Bold
        }, 0, 0);
        dimHeader.Add(dimValue, 1, 0);

        VerticalStackLayout dimPanel = new() { Spacing = 4 };

        dimPanel.Children.Add(dimHeader);
        dimPanel.Children.Add(dimSlider);
        imageEditorSettings.Children.Add(InfoCard("ЗАТЕМНЕНИЕ", dimPanel));
        settings.Children.Add(imageEditorSettings);

        Grid layout = new()
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new(new GridLength(1.15, GridUnitType.Star)),
                new(new GridLength(0.95, GridUnitType.Star))
            },
            ColumnSpacing = 16,
            MaximumWidthRequest = 1240,
            HorizontalOptions = LayoutOptions.Center
        };

        layout.Add(previewColumn, 0, 0);
        layout.Add(settings, 1, 0);

        bool compact = false;

        layout.SizeChanged += (_, _) =>
        {
            bool nextCompact = layout.Width < 860;

            if (compact == nextCompact) return;

            compact = nextCompact;

            layout.ColumnDefinitions.Clear();

            if (compact)
            {
                layout.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

                Grid.SetRow(previewColumn, 0);
                Grid.SetColumn(previewColumn, 0);
                Grid.SetRow(settings, 1);
                Grid.SetColumn(settings, 0);
            }
            else
            {
                layout.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1.15, GridUnitType.Star)));
                layout.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(0.95, GridUnitType.Star)));

                Grid.SetRow(previewColumn, 0);
                Grid.SetColumn(previewColumn, 0);
                Grid.SetRow(settings, 0);
                Grid.SetColumn(settings, 1);
            }
        };

        return layout;
    }

    private static Aspect GetImageAspect(string mode) => mode switch
    {
        "Contain" => Aspect.AspectFit,
        "Stretch" => Aspect.Fill,
        _ => Aspect.AspectFill
    };

    private View BuildVideoTab()
    {
        VerticalStackLayout stack = new() { Spacing = 12 };

        videoModeTabs.Children.Clear();
        videoModeTabs.Children.Add(CreateModeTab("local", "Локальное", "video"));
        videoModeTabs.Children.Add(CreateModeTab("youtube", "YouTube", "youtube"));

        VerticalStackLayout local = new() 
        { 
            Spacing = 12, 
            IsVisible = videoMode == "local" 
        };

        local.Children.Add(BuildSourceCard("Видеофайл", videoSource, OnChooseVideoClicked, videoFormats, "add_video.png"));

        localVideoFileSettings = new VerticalStackLayout
        {
            Spacing = 12,
            IsVisible = IsValidLocalSource(videoSource.Text, loadedProfile.VideoExtensions)
        };

        localVideoFileSettings.Children.Add(BuildPreviewCard("Положение и масштаб", videoFraming, 260));
        videoFraming.SetPreview(videoPreview);
        UpdateVideoPreview();
        videoFraming.SetTransform(loadedProfile.VideoScale, loadedProfile.VideoOffsetX, loadedProfile.VideoOffsetY);
        localVideoFileSettings.Children.Add(BuildTrimEditor());

        Grid muteRow = new()
        {
            ColumnDefinitions = new ColumnDefinitionCollection { new(GridLength.Star), new(GridLength.Auto) }
        };

        muteRow.Add(new Label { Text = "Отключить звук видео", FontSize = 12, VerticalOptions = LayoutOptions.Center }, 0, 0);
        muteRow.Add(muteVideo, 1, 0);

        muteVideo.Toggled += (_, _) =>
        {
            ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;

            if (current.BackgroundKind == ThemeBackgroundKind.Video) ApplyProfile(current with { MuteVideo = muteVideo.IsToggled });
        };

        localVideoFileSettings.Children.Add(InfoCard("Звук", muteRow));

        videoLiveSettings = BuildRealLiveControl();
        videoRealLiveControls = videoLiveSettings;

        localVideoFileSettings.Children.Add(videoRealLiveControls);
        local.Children.Add(localVideoFileSettings);

        VerticalStackLayout youtube = new() 
        { 
            Spacing = 12, 
            IsVisible = videoMode == "youtube" 
        };

        youtube.Children.Add(BuildSourceCard("Ссылка на YouTube", youtubeSource, null));

        youtubeVideoFileSettings = new VerticalStackLayout
        {
            Spacing = 12,
            IsVisible = IsYouTubeUrl(youtubeSource.Text)
        };

        youtubeVideoFileSettings.Children.Add(BuildPreviewCard("Положение и масштаб кадра", youtubeFraming, 260));
        youtubeFraming.SetPreview(youtubePreview);
        youtubeFraming.SetTransform(loadedProfile.VideoScale, loadedProfile.VideoOffsetX, loadedProfile.VideoOffsetY);
        UpdateYouTubePreview();
        youtubeVideoFileSettings.Children.Add(Muted("Кадр используется для настройки позиционирования. Само видео продолжает воспроизводиться фоном."));
        youtube.Children.Add(youtubeVideoFileSettings);

        localVideoContent = local;
        youtubeVideoContent = youtube;
        Grid modeHost = new();

        modeHost.Children.Add(local);
        modeHost.Children.Add(youtube);

        videoModeContent.Content = modeHost;

        stack.Children.Add(videoModeTabs);
        stack.Children.Add(videoModeContent);

        return stack;
    }

    private View CreateModeTab(string key, string title, string icon)
    {
        Border tab = new()
        {
            Padding = new Thickness(12, 9),
            Margin = new Thickness(0, 0, 7, 0),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
        };

        SettingsVisuals.ApplySurface(tab, videoMode == key);

        HorizontalStackLayout row = new() { Spacing = 7 };

        row.Children.Add(new SettingsIconView(icon) 
        {
            WidthRequest = 18, 
            HeightRequest = 18 
        });

        Label titleLabel = new() 
        { 
            Text = title, 
            FontSize = 11, 
            VerticalOptions = LayoutOptions.Center 
        };

        SettingsVisuals.ApplyText(titleLabel);
        row.Children.Add(titleLabel);

        tab.Content = row;
        tab.BindingContext = key;

        tab.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() => SelectVideoMode(key))
        });

        return tab;
    }

    private void SelectVideoMode(string key)
    {
        videoMode = key;

        if (localVideoContent is not null) localVideoContent.IsVisible = key == "local";
        if (youtubeVideoContent is not null) youtubeVideoContent.IsVisible = key == "youtube";
        if (localVideoFileSettings is not null) 
            localVideoFileSettings.IsVisible = key == "local" && IsValidLocalSource(videoSource.Text, loadedProfile.VideoExtensions);
        if (youtubeVideoFileSettings is not null)
            youtubeVideoFileSettings.IsVisible = key == "youtube" && IsYouTubeUrl(youtubeSource.Text);

        foreach (Border tab in videoModeTabs.Children.OfType<Border>())
        {
            bool selected = string.Equals(tab.BindingContext as string, key, StringComparison.Ordinal);

            SettingsVisuals.ApplySurface(tab, selected);
        }

        if (key == "youtube")
        {
            if (IsYouTubeUrl(youtubeSource.Text))
            {
                UpdateYouTubePreview();
                ApplyVideoSource(ThemeBackgroundKind.YouTube, youtubeSource.Text);
            }
        }
        else UpdateVideoPreview();
    }

    private View BuildWallpaperTab()
    {
        VerticalStackLayout stack = new() { Spacing = 12 };

        wallpapers.Clear();
        wallpapers.AddRange(WallpaperEngineService.GetAvailableWallpapers());

        if (WallpaperEngineService.IsAndroidCompanion)
        {
            Button openCompanion = new()
            {
                Text = "Открыть Wallpaper Engine",
                FontSize = 11,
                HeightRequest = 42
            };

            openCompanion.Clicked += async (_, _) =>
            {
                if (!WallpaperEngineService.TryOpenCompanion())
                    await DisplayAlertAsync("Wallpaper Engine", "Не удалось открыть приложение Companion.", "Закрыть");
            };

            stack.Children.Add(openCompanion);
        }

        string wallpaperFormats =
            $"Изображения: {string.Join(" · ", loadedProfile.ImageExtensions)}    Видео: {string.Join(" · ", loadedProfile.VideoExtensions)}";
        
        stack.Children.Add(BuildImportTile(
            "Добавить файл Wallpaper Engine",
            "Импортировать видео или изображение с устройства",
            async (_, _) => await ChooseWallpaperFileAsync(),
            wallpaperFormats));

        wallpaperFraming.PreviewHeight = 260;
        wallpaperFraming.SetPreview(wallpaperFramingPreview);
        wallpaperEditor = new VerticalStackLayout
        {
            Spacing = 12,
            IsVisible = loadedProfile.BackgroundKind == ThemeBackgroundKind.WallpaperEngine &&
                        !string.IsNullOrWhiteSpace(loadedProfile.Source) &&
                        File.Exists(loadedProfile.Source)
        };

        wallpaperEditor.Children.Add(BuildPreviewCard("Положение и масштаб обоев", wallpaperFraming, 260));

        wallpaperLiveSettings = BuildRealLiveControl();

        wallpaperEditor.Children.Add(wallpaperLiveSettings);
        stack.Children.Add(wallpaperEditor);

        Label listTitle = new()
        {
            Text = $"УСТАНОВЛЕННЫЕ ОБОИ · {wallpapers.Count}",
            FontSize = 9,
            CharacterSpacing = 1.4
        };

        SettingsVisuals.ApplyMuted(listTitle);
        stack.Children.Add(listTitle);

        if (wallpapers.Count == 0)
        {
            string message = WallpaperEngineService.IsAndroidCompanion
                ? "Откройте Wallpaper Engine Companion, загрузите файл обоев .mpkg в папку Downloads и импортируйте его через Import File. Android-приложение хранит импортированные сцены внутри себя, поэтому их внутренние файлы недоступны стороннему приложению."
                : "В установленных библиотеках Steam Workshop не найдены доступные видео- или графические ресурсы. Сценические и веб-обои без экспортированного медиа требуют собственного движка Wallpaper Engine.";
            
            stack.Children.Add(InfoCard("Установленные обои", Muted(message)));
            wallpaperGrid = null;
        }
        else
        {
            wallpaperGrid = new FlexLayout
            {
                Direction = FlexDirection.Row,
                Wrap = FlexWrap.Wrap,
                JustifyContent = FlexJustify.Start,
                AlignItems = FlexAlignItems.Start,
                MaximumWidthRequest = 760,
                HorizontalOptions = LayoutOptions.Fill
            };
            wallpaperGrid.SizeChanged += (_, _) => UpdateWallpaperCardWidths();

            RebuildWallpaperCards();
            stack.Children.Add(new ScrollView
            {
                HeightRequest = 540,
                VerticalOptions = LayoutOptions.Start,
                VerticalScrollBarVisibility = ScrollBarVisibility.Always,
                Content = wallpaperGrid
            });
        }

        UpdateWallpaperFramingPreview(null);

        return stack;
    }

    private void RebuildWallpaperCards()
    {
        if (wallpaperGrid is null) return;

        wallpaperGrid.Children.Clear();

        foreach (WallpaperEngineItem wallpaper in wallpapers) wallpaperGrid.Children.Add(CreateWallpaperCard(wallpaper));

        UpdateWallpaperCardWidths();
    }

    private void UpdateWallpaperCardWidths()
    {
        if (wallpaperGrid is null || wallpaperGrid.Width < 120) return;

        const double gap = 10;
        const double minimumCardWidth = 210;
        double available = wallpaperGrid.Width;
        int columns = Math.Max(1, (int)Math.Floor((available + gap) / (minimumCardWidth + gap)));
        double width = (available - (columns - 1) * gap) / columns;

        foreach (View card in wallpaperGrid.Children)
        {
            card.WidthRequest = Math.Max(160, width - gap);
            card.Margin = new Thickness(0, 0, gap, gap);
        }
    }

    private Border CreateWallpaperCard(WallpaperEngineItem wallpaper)
    {
        Border card = new()
        {
            WidthRequest = 220,
            HeightRequest = 238,
            Padding = 10,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 16 }
        };

        SettingsVisuals.ApplySurface(card);

        VerticalStackLayout content = new() { Spacing = 8 };
        Grid previewHost = new() { HeightRequest = 154 };
        Image preview = new()
        {
            Aspect = Aspect.AspectFill,
            Source = string.IsNullOrWhiteSpace(wallpaper.Preview) ? null : ImageSource.FromFile(wallpaper.Preview),
            IsAnimationPlaying = false,
            HorizontalOptions = LayoutOptions.Fill,
            VerticalOptions = LayoutOptions.Fill
        };

        previewHost.Children.Add(preview);
        content.Children.Add(previewHost);

        Label title = new()
        {
            Text = wallpaper.Name,
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            LineBreakMode = LineBreakMode.TailTruncation
        };

        SettingsVisuals.ApplyText(title);
        content.Children.Add(title);

        string kindLabel = wallpaper.IsScenePreview
            ? "СЦЕНА · ДОСТУПНО ПРЕВЬЮ"
            : wallpaper.IsVideo 
                ? "ВИДЕО" 
                : "ИЗОБРАЖЕНИЕ";
        Label kind = new() 
        { 
            Text = kindLabel, 
            FontSize = 8, 
            CharacterSpacing = 1
        };

        SettingsVisuals.ApplyMuted(kind);
        content.Children.Add(kind);

        card.Content = content;

        card.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() =>
            {
                ApplyProfile(ThemeSettingsStore.Shared.CurrentTheme with
                {
                    Name = $"Wallpaper Engine · {wallpaper.Name}",
                    BackgroundKind = ThemeBackgroundKind.WallpaperEngine,
                    Source = wallpaper.Source
                }, restoreModeSource: false);
                UpdateWallpaperFramingPreview(wallpaper);

                status.Text = "Обои Wallpaper Engine применены.";
            })
        });

        return card;
    }

    private void UpdateWallpaperFramingPreview(WallpaperEngineItem? selected)
    {
        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;
        WallpaperEngineItem? item = selected ?? wallpapers.FirstOrDefault(value => 
            string.Equals(value.Source, current.Source, StringComparison.OrdinalIgnoreCase));

        bool hasSource =
            current.BackgroundKind == ThemeBackgroundKind.WallpaperEngine 
            && !string.IsNullOrWhiteSpace(current.Source) 
            && File.Exists(current.Source);

        if (wallpaperEditor is not null) wallpaperEditor.IsVisible = hasSource;
        if (!hasSource)
        {
            wallpaperVideoFramingPreview.IsPlaying = false;
            wallpaperVideoFramingPreview.Source = null;
            wallpaperFramingPreview.Source = null;

            wallpaperFraming.SetPreview(wallpaperFramingPreview);

            return;
        }

        string? previewPath = item?.Preview;

        if (string.IsNullOrWhiteSpace(previewPath) && item is { IsVideo: false }) previewPath = item.Source;
        if (string.IsNullOrWhiteSpace(previewPath) && !IsVideoSource(current.Source)) previewPath = current.Source;

        bool video = item?.IsVideo ?? IsVideoSource(current.Source);

        if (video)
        {
            wallpaperFramingPreview.Source = null;
            wallpaperVideoFramingPreview.IsPlaying = false;
            wallpaperVideoFramingPreview.Source = current.Source;
            wallpaperVideoFramingPreview.IsMuted = true;
            wallpaperVideoFramingPreview.IsLooping = true;

            wallpaperFraming.SetPreview(wallpaperVideoFramingPreview);

            wallpaperVideoFramingPreview.IsPlaying = true;
        }
        else
        {
            wallpaperVideoFramingPreview.IsPlaying = false;
            wallpaperVideoFramingPreview.Source = null;
            string? imagePath = !string.IsNullOrWhiteSpace(previewPath) && File.Exists(previewPath) ? previewPath : current.Source;
            wallpaperFramingPreview.Source = string.IsNullOrWhiteSpace(imagePath) ? null : ImageSource.FromFile(imagePath);

            wallpaperFraming.SetPreview(wallpaperFramingPreview);
        }

        wallpaperFraming.SetTransform(
            video ? current.VideoScale : current.ImageScale,
            video ? current.VideoOffsetX : current.ImageOffsetX,
            video ? current.VideoOffsetY : current.ImageOffsetY);
    }

    private async Task ChooseWallpaperFileAsync()
    {
        UpdateImagePreview(applySelection: false);

        if (isPickingMedia) return;

        isPickingMedia = true;

        try
        {
            try
            {
                string[] allowedExtensions = loadedProfile.ImageExtensions
                    .Concat(loadedProfile.VideoExtensions)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                FileResult? file = await FilePicker.Default.PickAsync(MediaFilePickerOptions.Create("Выберите видео или изображение", allowedExtensions));

                if (file is null) return;
                
                bool image = loadedProfile.ImageExtensions.Contains(System.IO.Path.GetExtension(file.FileName), StringComparer.OrdinalIgnoreCase);
                bool video = loadedProfile.VideoExtensions.Contains(System.IO.Path.GetExtension(file.FileName), StringComparer.OrdinalIgnoreCase);
                
                if (!image && !video)
                {
                    await DisplayAlertAsync("Формат файла", "Расширение файла не входит в список разрешённых изображений или видео.", "Закрыть");
                    
                    return;
                }

                string path = await ThemeStorageService.Shared.ImportFileAsync(file);

                ApplyProfile(ThemeSettingsStore.Shared.CurrentTheme with
                {
                    Name = "Wallpaper Engine",
                    BackgroundKind = ThemeBackgroundKind.WallpaperEngine,
                    Source = path
                }, restoreModeSource: false);

                WallpaperEngineItem imported = new(System.IO.Path.GetFileNameWithoutExtension(file.FileName), path, video, null);

                wallpapers.RemoveAll(item => string.Equals(item.Source, path, StringComparison.OrdinalIgnoreCase));
                wallpapers.Insert(0, imported);

                UpdateWallpaperFramingPreview(imported);
                RebuildWallpaperCards();
            }
            catch (Exception exception) 
            { 
                await DisplayAlertAsync("Wallpaper Engine", exception.Message, "Закрыть"); 
            }
        }
        finally 
        { 
            isPickingMedia = false; 
        }
    }

    private RealLiveSettingsView BuildRealLiveControl()
    {
        RealLiveSettingsView control = new(ThemeSettingsStore.Shared.CurrentTheme);
        control.ProfileChanged += profile => ApplyProfile(profile);

        return control;
    }

    private View BuildSourceCard(
        string title,
        Entry entry,
        EventHandler? choose,
        MediaFormatSettingsView? formatSettings = null,
        string fileIcon = "add_media.png")
    {
        entry.ClearButtonVisibility = ClearButtonVisibility.WhileEditing;

        if (choose is null) return InfoCard(title, entry);

        Label fileName = new()
        {
            Text = SourceDisplayName(entry.Text) ?? "Нажмите, чтобы выбрать файл",
            FontSize = 12,
            FontAttributes = FontAttributes.Bold,
            VerticalOptions = LayoutOptions.Center,
            LineBreakMode = LineBreakMode.TailTruncation
        };
        Label hint = Muted("Нажмите на карточку, чтобы открыть выбор файла");
        Grid row = new()
        {
            ColumnDefinitions = new ColumnDefinitionCollection 
            { 
                new(48), 
                new(GridLength.Star), 
                new(GridLength.Auto) 
            },
            ColumnSpacing = 10
        };

        row.Add(new Image
        {
            Source = fileIcon,
            WidthRequest = 42,
            HeightRequest = 42,
            Aspect = Aspect.AspectFit,
            VerticalOptions = LayoutOptions.Center
        }, 0, 0);

        VerticalStackLayout labels = new() 
        { 
            Spacing = 3, 
            VerticalOptions = LayoutOptions.Center 
        };

        labels.Children.Add(fileName);
        labels.Children.Add(hint);
        row.Add(labels, 1, 0);

        Label indicator = new()
        {
            Text = "›",
            FontSize = 25,
            VerticalOptions = LayoutOptions.Center
        };

        indicator.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Accent");
        row.Add(indicator, 2, 0);

        VerticalStackLayout selectorContent = new() { Spacing = 8 };

        selectorContent.Children.Add(row);

        if (formatSettings is not null)
        {
            Grid formatRow = new()
            {
                ColumnDefinitions = new ColumnDefinitionCollection 
                { 
                    new(18), 
                    new(GridLength.Star), 
                    new(GridLength.Auto) 
                },
                ColumnSpacing = 6
            };

            formatRow.Add(new SettingsIconView("formats") 
            { 
                WidthRequest = 14, 
                HeightRequest = 14 
            }, 0, 0);

            Label formatLabel = Muted($"Форматы: {formatSettings.SummaryText}");
            formatLabel.FontSize = 9;
            formatLabel.LineBreakMode = LineBreakMode.TailTruncation;

            formatRow.Add(formatLabel, 1, 0);

            Label editHint = new() 
            { 
                Text = "Настроить", 
                FontSize = 9, 
                VerticalOptions = LayoutOptions.Center 
            };

            editHint.SetDynamicResource(Label.TextColorProperty, "Theme.Colors.Accent");
            formatRow.Add(editHint, 2, 0);
            formatRow.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(formatSettings.RequestEdit)
            });

            formatSettings.SummaryChanged += value => formatLabel.Text = $"Форматы: {value}";

            selectorContent.Children.Add(formatRow);
        }

        Border selector = new()
        {
            Padding = 12,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Content = selectorContent
        };

        SettingsVisuals.ApplySurface(selector, elevated: true);
        row.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() => choose(this, EventArgs.Empty))
        });

        entry.TextChanged += (_, e) => fileName.Text = SourceDisplayName(e.NewTextValue) ?? "Нажмите, чтобы выбрать файл";

        return InfoCard(title, selector);
    }

    private static string? SourceDisplayName(string? source)
    {
        if (string.IsNullOrWhiteSpace(source)) return null;
        if (Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https")
        {
            string remoteName = Uri.UnescapeDataString(uri.Segments.LastOrDefault()?.Trim('/') ?? string.Empty);

            return string.IsNullOrWhiteSpace(remoteName) ? uri.Host : remoteName;
        }

        return System.IO.Path.GetFileName(source);
    }

    private View BuildImportTile(string title, string description, EventHandler clicked, string? formatSummary = null)
    {
        Grid row = new()
        {
            ColumnDefinitions = new ColumnDefinitionCollection 
            { 
                new(48), 
                new(GridLength.Star) 
            },
            ColumnSpacing = 10
        };

        row.Add(new Image
        {
            Source = "add_media.png",
            WidthRequest = 42,
            HeightRequest = 42,
            Aspect = Aspect.AspectFit,
            VerticalOptions = LayoutOptions.Center
        }, 0, 0);

        VerticalStackLayout labels = new() 
        { 
            Spacing = 3, 
            VerticalOptions = LayoutOptions.Center 
        };
        labels.Children.Add(new Label 
        { 
            Text = title, 
            FontSize = 12, 
            FontAttributes = FontAttributes.Bold 
        });
        labels.Children.Add(Muted(description));

        if (!string.IsNullOrWhiteSpace(formatSummary))
        {
            Label formats = Muted(formatSummary);
            formats.FontSize = 9;
            formats.LineBreakMode = LineBreakMode.TailTruncation;

            labels.Children.Add(formats);
        }

        row.Add(labels, 1, 0);

        Border tile = new()
        {
            Padding = 12,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            Content = row
        };

        SettingsVisuals.ApplySurface(tile, elevated: true);
        tile.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() => clicked(this, EventArgs.Empty))
        });

        return tile;
    }

    private View BuildPreviewCard(string title, View preview, double height)
    {
        if (preview is MediaFramingEditorView framing) framing.PreviewHeight = height;

        return InfoCard(title, preview);
    }

    private View BuildTrimEditor()
    {
        VerticalStackLayout editor = new() { Spacing = 10 };
        Grid title = new() 
        { 
            ColumnDefinitions = new ColumnDefinitionCollection 
            { 
                new(GridLength.Star), 
                new(GridLength.Auto) 
            } 
        };

        title.Add(new HorizontalStackLayout
        {
            Spacing = 7,
            Children = 
            { 
                new SettingsIconView("trim"), 
                new Label 
                { 
                    Text = "Диапазон воспроизведения", 
                    FontSize = 13, 
                    FontAttributes = FontAttributes.Bold, 
                    VerticalOptions = LayoutOptions.Center 
                } 
            }
        }, 0, 0);

        Label timelineLabel = new() 
        { 
            Text = "ТАЙМЛАЙН", 
            FontSize = 9, 
            CharacterSpacing = 1.2, 
            VerticalOptions = LayoutOptions.Center 
        };

        SettingsVisuals.ApplyMuted(timelineLabel);

        title.Add(timelineLabel, 1, 0);
        editor.Children.Add(title);

        trimTimeline.StartSeconds = (float)videoStart.Value;
        trimTimeline.EndSeconds = (float)videoEnd.Value;

        editor.Children.Add(trimTimeline);
        editor.Children.Add(Muted("Перетащите маркеры начала и конца. Ноль в конце означает воспроизведение до конца."));

        return InfoCard("Монтажный диапазон", editor);
    }

    private View InfoCard(string title, View content)
    {
        VerticalStackLayout stack = new() { Spacing = 9 };

        Label heading = new() 
        { 
            Text = title.ToUpperInvariant(), 
            FontSize = 9, 
            CharacterSpacing = 1.4 
        };

        SettingsVisuals.ApplyMuted(heading);
        stack.Children.Add(heading);
        stack.Children.Add(content);

        Border card = new()
        {
            Padding = 14,
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 17 },
            Content = stack
        };

        SettingsVisuals.ApplySurface(card);

        return card;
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

    private void LoadProfileIntoControls()
    {
        loadingControls = true;

        imageSource.Text = loadedProfile.BackgroundSources.Image ??
            (loadedProfile.BackgroundKind == ThemeBackgroundKind.Image ? loadedProfile.Source : null);
        videoSource.Text = loadedProfile.BackgroundSources.Video ??
            (loadedProfile.BackgroundKind == ThemeBackgroundKind.Video ? loadedProfile.Source : null);
        youtubeSource.Text = loadedProfile.BackgroundSources.YouTube ??
            (loadedProfile.BackgroundKind == ThemeBackgroundKind.YouTube ? loadedProfile.Source : null);
        videoMode = loadedProfile.BackgroundKind == ThemeBackgroundKind.YouTube ||
                    (loadedProfile.BackgroundKind != ThemeBackgroundKind.Video &&
                     loadedProfile.LastVideoKind == ThemeBackgroundKind.YouTube) ? "youtube" : "local";
        videoStart.Value = loadedProfile.VideoStartSeconds;
        videoEnd.Value = loadedProfile.VideoEndSeconds;
        muteVideo.IsToggled = loadedProfile.MuteVideo;

        imageFormats.SetExtensions(loadedProfile.ImageExtensions);
        videoFormats.SetExtensions(loadedProfile.VideoExtensions);
        UpdateImagePreview();
        UpdateVideoPreview();
        SynchronizeColorPickers();

        loadingControls = false;

        UpdateImagePreview(applySelection: false);
    }

    private void UpdateImagePreview(bool applySelection = true)
    {
        if (loadingControls) return;

        string? source = imageSource.Text?.Trim();

        if (string.IsNullOrWhiteSpace(source))
        {
            imagePreview.Source = null;

            if (imageFramingSection is not null) imageFramingSection.IsVisible = false;

            return;
        }

        bool validSource = IsValidLocalSource(source, loadedProfile.ImageExtensions);
        bool validImage = IsValidLocalSource(source, loadedProfile.ImageExtensions);

        imagePreview.Aspect = GetImageAspect(loadedProfile.ImageFillMode);
        imagePreview.Source = IsHttpSource(source) 
            ? ImageSource.FromUri(new Uri(source)) 
            : File.Exists(source) 
                ? ImageSource.FromFile(source) 
                : null;
        if (imageFramingSection is not null) imageFramingSection.IsVisible = validImage;
        if (imageEditorSettings is not null) imageEditorSettings.IsVisible = validImage;
        if (imageEmptyState is not null) imageEmptyState.IsVisible = !validImage;
        if (imageFramingSection is not null) imageFramingSection.IsVisible = validSource;
        if (imageFraming.Content is null) imageFraming.SetPreview(imagePreview);
        if (applySelection && IsValidLocalSource(source, loadedProfile.ImageExtensions)) ApplyImageSource(source);
    }

    private void UpdateVideoPreview()
    {
        if (loadingControls || videoMode != "local") return;

        string? source = videoSource.Text?.Trim();

        if (string.IsNullOrWhiteSpace(source) || !IsValidLocalSource(source, loadedProfile.VideoExtensions))
        {
            if (localVideoFileSettings is not null) localVideoFileSettings.IsVisible = false;

            videoPreview.IsPlaying = false;
            videoPreview.Source = null;

            return;
        }

        if (localVideoFileSettings is not null) localVideoFileSettings.IsVisible = true;

        videoPreview.IsPlaying = false;
        videoPreview.StartTimeSeconds = (float)videoStart.Value;
        videoPreview.EndTimeSeconds = (float)videoEnd.Value;
        videoPreview.IsMuted = true;
        videoPreview.IsLooping = true;
        videoPreview.Source = source;

        videoFraming.SetPreview(videoPreview);

        videoPreview.IsPlaying = true;

        ApplyVideoSource(ThemeBackgroundKind.Video, source);
    }

    private async void OnChooseImageClicked(object? sender, EventArgs e) => await ChooseMediaAsync(imageSource, loadedProfile.ImageExtensions, "Выберите изображение");
    
    private async void OnChooseVideoClicked(object? sender, EventArgs e) => await ChooseMediaAsync(videoSource, loadedProfile.VideoExtensions, "Выберите видео");

    private async Task ChooseMediaAsync(Entry destination, IReadOnlyList<string> allowed, string title)
    {
        if (isPickingMedia) return;

        isPickingMedia = true;

        try
        {
            try
            {
                FileResult? file = await FilePicker.Default.PickAsync(MediaFilePickerOptions.Create(title, allowed));

                if (file is null) return;

                string extension = System.IO.Path.GetExtension(file.FileName);

                if (!allowed.Contains(extension, StringComparer.OrdinalIgnoreCase))
                {
                    await DisplayAlertAsync("Формат файла", $"Разрешённые форматы: {string.Join(", ", allowed)}", "Закрыть");

                    return;
                }

                destination.Text = await ThemeStorageService.Shared.ImportFileAsync(file);
                status.Text = "Фон применён автоматически.";
            }
            catch (Exception exception) 
            { 
                await DisplayAlertAsync("Выбор файла", exception.Message, "Закрыть"); 
            }
        }
        finally 
        { 
            isPickingMedia = false; 
        }
    }

    private void ApplyCurrentSelection(string mode)
    {
        if (loadingControls || selectedTab != mode) return;

        ThemeBackgroundKind kind = mode switch
        {
            "gradient" => ThemeBackgroundKind.Gradient,
            "palette" => ThemeBackgroundKind.Palette,
            _ => ThemeBackgroundKind.Solid
        };

        ApplyProfile(ThemeSettingsStore.Shared.CurrentTheme with
        {
            Name = mode switch { "gradient" => "Градиент", "palette" => "Палитра", _ => "Однотонная" },
            BackgroundKind = kind,
            BaseColor = selectedColor,
            Gradient = selectedGradient,
            Palette = selectedPalette
        });

        status.Text = "Тема применена автоматически.";
    }

    private void ApplyImageSource(string source)
    {
        ApplyProfile(ThemeSettingsStore.Shared.CurrentTheme with
        {
            Name = "Изображение",
            BackgroundKind = ThemeBackgroundKind.Image,
            Source = source
        }, restoreModeSource: false);
    }

    private void ApplyVideoSource(ThemeBackgroundKind kind, string? source)
    {
        if (string.IsNullOrWhiteSpace(source)) return;

        ApplyProfile(ThemeSettingsStore.Shared.CurrentTheme with
        {
            Name = kind == ThemeBackgroundKind.YouTube ? "Видео YouTube" : "Видео",
            BackgroundKind = kind,
            Source = source.Trim(),
            MuteVideo = muteVideo.IsToggled,
            VideoStartSeconds = (float)videoStart.Value,
            VideoEndSeconds = (float)videoEnd.Value
        }, restoreModeSource: false);
    }

    private void ApplyVideoTrim()
    {
        float start = Math.Clamp((float)videoStart.Value, 0f, 3600f);
        float end = Math.Clamp((float)videoEnd.Value, 0f, 3600f);

        if (end > 0 && end <= start + 0.05f)
        {
            status.Text = "Окончание должно быть позже начала.";

            return;
        }

        status.Text = string.Empty;
        videoPreview.StartTimeSeconds = start;
        videoPreview.EndTimeSeconds = end;

        if (!string.IsNullOrWhiteSpace(videoPreview.Source)) videoPreview.IsPlaying = true;

        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;

        if (current.BackgroundKind is ThemeBackgroundKind.Video or ThemeBackgroundKind.YouTube) ApplyProfile(current with 
            { 
                VideoStartSeconds = start, 
                VideoEndSeconds = end 
            });
        else if (videoMode == "local" && IsValidLocalSource(videoSource.Text, loadedProfile.VideoExtensions))
            ApplyVideoSource(ThemeBackgroundKind.Video, videoSource.Text);
    }

    private void ApplyFraming(ThemeBackgroundKind mode, float scale, float x, float y, bool isFinal)
    {
        if (!isFinal) return;

        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;

        if (mode == ThemeBackgroundKind.Image && current.BackgroundKind == ThemeBackgroundKind.Image)
        {
            ThemeProfile updated = current with 
            { 
                ImageScale = scale, 
                ImageOffsetX = x, 
                ImageOffsetY = y 
            };

            ApplyProfile(updated);

        }
        else if (mode == ThemeBackgroundKind.Video && current.BackgroundKind == ThemeBackgroundKind.Video) ApplyProfile(current with 
            { 
                VideoScale = scale, 
                VideoOffsetX = x, 
                VideoOffsetY = y 
            });
        else if (mode == ThemeBackgroundKind.YouTube && current.BackgroundKind == ThemeBackgroundKind.YouTube) ApplyProfile(current with 
            { 
                VideoScale = scale, 
                VideoOffsetX = x, 
                VideoOffsetY = y 
            });
        else if (mode == ThemeBackgroundKind.WallpaperEngine && current.BackgroundKind == ThemeBackgroundKind.WallpaperEngine)
        {
            if (IsVideoSource(current.Source)) ApplyProfile(current with 
            { 
                VideoScale = scale, 
                VideoOffsetX = x, 
                VideoOffsetY = y 
            });
            else ApplyProfile(current with 
            { 
                ImageScale = scale, 
                ImageOffsetX = x, 
                ImageOffsetY = y 
            });
        }
    }

    private void ApplyProfile(ThemeProfile profile, bool restoreModeSource = true)
    {
        if (isApplyingSource) return;

        isApplyingSource = true;

        try
        {
            ThemeSettingsStore.Shared.Save(profile, restoreSourceForBackgroundSwitch: restoreModeSource);

            loadedProfile = ThemeSettingsStore.Shared.CurrentTheme;
            Theme = loadedProfile;

            bool previousLoading = loadingControls;
            loadingControls = true;

            try
            {
                imageSource.Text = loadedProfile.BackgroundSources.Image;
                videoSource.Text = loadedProfile.BackgroundSources.Video;
                youtubeSource.Text = loadedProfile.BackgroundSources.YouTube;
            }
            finally
            {
                loadingControls = previousLoading;
            }

            selectedColor = loadedProfile.BaseColor;
            selectedGradient = loadedProfile.Gradient;
            selectedPalette = loadedProfile.Palette;

            SynchronizeColorPickers();
        }
        finally 
        { 
            isApplyingSource = false; 
        }
    }

    private async Task EditExtensionsAsync(bool isImage)
    {
        ThemeProfile current = ThemeSettingsStore.Shared.CurrentTheme;
        IReadOnlyList<string> existing = isImage ? current.ImageExtensions : current.VideoExtensions;
        string? input = await DisplayPromptAsync(
            isImage ? "Форматы изображений" : "Форматы видео",
            "Введите расширения через запятую, например: .png, .jpg, .webp",
            initialValue: string.Join(", ", existing),
            maxLength: 300);

        if (input is null) return;

        string[] values = input.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(value => value.StartsWith('.') ? value.ToLowerInvariant() : "." + value.ToLowerInvariant())
            .Where(value => value.Length is > 1 and <= 12 && value.Skip(1).All(char.IsLetterOrDigit))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(40)
            .ToArray();

        if (values.Length == 0)
        {
            await DisplayAlertAsync("Форматы файлов", "Нужно указать хотя бы одно корректное расширение.", "Закрыть");

            return;
        }

        ApplyProfile(isImage ? current with { ImageExtensions = values } : current with { VideoExtensions = values });

        (isImage ? imageFormats : videoFormats).SetExtensions(values);
    }

    private static bool IsValidLocalSource(string? source, IReadOnlyList<string> allowed)
    {
        if (string.IsNullOrWhiteSpace(source)) return false;
        if (IsHttpSource(source)) return true;

        return File.Exists(source) && allowed.Contains(System.IO.Path.GetExtension(source), StringComparer.OrdinalIgnoreCase);
    }

    private static bool IsHttpSource(string source) => Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https";

    private static bool IsVideoSource(string? source) =>
        !string.IsNullOrWhiteSpace(source) &&
        new[] { ".mp4", ".m4v", ".mov", ".webm", ".mkv", ".avi", ".wmv", ".mpeg", ".mpg" }
            .Contains(System.IO.Path.GetExtension(source).ToLowerInvariant(), StringComparer.OrdinalIgnoreCase);

    private void UpdateYouTubePreview()
    {
        if (!IsYouTubeUrl(youtubeSource.Text) || !Uri.TryCreate(youtubeSource.Text, UriKind.Absolute, out Uri? uri))
        {
            youtubePreview.Source = null;

            return;
        }

        string host = uri.Host.ToLowerInvariant();
        string id = host.Contains("youtu.be", StringComparison.Ordinal)
            ? uri.AbsolutePath.Trim('/')
            : Regex.Match(uri.Query, @"(?:^|[?&])v=([A-Za-z0-9_-]{11})(?:&|$)").Groups[1].Value;
        if (id.Length == 0) id = Regex.Match(uri.AbsolutePath, @"/(?:embed|shorts|live)/([A-Za-z0-9_-]{11})").Groups[1].Value;

        youtubePreview.Source = id.Length == 11 ? ImageSource.FromUri(new Uri($"https://img.youtube.com/vi/{id}/hqdefault.jpg")) : null;
    }

    private static bool IsYouTubeUrl(string? source) =>
        !string.IsNullOrWhiteSpace(source) &&
        Uri.TryCreate(source, UriKind.Absolute, out Uri? uri) &&
        uri.Scheme is "http" or "https" &&
        (uri.Host.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) ||
         uri.Host.Contains("youtu.be", StringComparison.OrdinalIgnoreCase));

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (ThemeSettingsStore.Shared.CurrentTheme != loadedProfile)
        {
            loadedProfile = ThemeSettingsStore.Shared.CurrentTheme;

            LoadProfileIntoControls();
        }
    }
}
