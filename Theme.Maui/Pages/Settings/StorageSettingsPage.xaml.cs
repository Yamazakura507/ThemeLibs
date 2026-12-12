using Microsoft.Maui.Controls.Shapes;
using Theme.Maui.Controls;
using Theme.Maui.Services;

namespace Theme.Maui.Pages.Settings;

/// <summary>
/// Provides storage settings page functionality.
/// </summary>
public partial class StorageSettingsPage : ThemePage
{
    /// <summary>
    /// Disables the unused private theme shell while this page's Body is hosted by SettingsHomePage.
    /// </summary>
    protected override bool SuppressThemeMedia => true;

    /// <summary>
    /// Prevents the detached settings shell from starting a second background audio player.
    /// </summary>
    protected override bool SuppressBackgroundAudioPlayback => true;

    private string selectedTab = "folder";
    private readonly Dictionary<string, Border> storageTabs = new(StringComparer.Ordinal);

    /// <summary>
    /// Executes the storage settings page operation.
    /// </summary>
    public StorageSettingsPage()
    {
        InitializeComponent();

        BrowseFolderButton.Content = new SettingsIconView( "folder", Color.FromArgb("#B8C6E2"))
        {
            WidthRequest = 20,
            HeightRequest = 20,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
        #if !WINDOWS
        BrowseFolderButton.IsVisible = false;
        #endif

        LoadSavedTheme();
        BuildTabs();
        RefreshInfo();
        SelectTab("folder");
    }

    private void BuildTabs()
    {
        if (storageTabs.Count == 0)
        {
            AddStorageTab("folder", "folder", "Расположение");
            AddStorageTab("usage", "storage", "Использование");
            AddStorageTab("info", "effects", "Справка");
        }

        UpdateTabSelection();
    }

    private void AddStorageTab(string key, string icon, string title)
    {
        Border tab = CreateTab(key, icon, title);

        storageTabs.Add(key, tab);
        StorageTabs.Children.Add(tab);
    }

    private void UpdateTabSelection()
    {
        foreach ((string key, Border tab) in storageTabs) SettingsVisuals.ApplySurface(tab, key == selectedTab);
    }

    private Border CreateTab(string key, string icon, string title)
    {
        bool selected = key == selectedTab;
        Border border = new()
        {
            Padding = new Thickness(10, 8),
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 12 }
        };

        SettingsVisuals.ApplySurface(border, selected);

        HorizontalStackLayout row = new() { Spacing = 6 };

        row.Children.Add(new SettingsIconView(icon, Color.FromArgb("#B8C6E2")) 
        { 
            WidthRequest = 18, 
            HeightRequest = 18 
        });

        Label titleLabel = new() 
        { 
            Text = title, 
            FontSize = 10, 
            VerticalOptions = LayoutOptions.Center 
        };

        SettingsVisuals.ApplyText(titleLabel);
        row.Children.Add(titleLabel);

        border.Content = row;

        border.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => SelectTab(key)) });

        return border;
    }

    private void SelectTab(string key)
    {
        selectedTab = key;
        FolderScroll.IsVisible = key == "folder";
        UsageScroll.IsVisible = key == "usage";
        InfoScroll.IsVisible = key == "info";

        UpdateTabSelection();

        StatusLabel.Text = string.Empty;

        if (key == "usage") RefreshInfo();
    }

    /// <summary>
    /// Reloads the page controls from the current persisted theme settings.
    /// </summary>
    public void RefreshFromStore() => RefreshInfo();

    private async void OnApplyFolderClicked(object? sender, EventArgs e)
    {
        try
        {
            await ThemeStorageService.Shared.SetRootAsync(StoragePathEntry.Text ?? string.Empty);

            StatusLabel.Text = "Папка сохранена. Новые файлы будут импортироваться сюда.";

            RefreshInfo();
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync("Не удалось выбрать папку", exception.Message, "Закрыть");
        }
    }

    private async void OnBrowseFolderTapped(object? sender, TappedEventArgs e)
    {
        #if WINDOWS
        try
        {
            Microsoft.UI.Xaml.Window? nativeWindow = Application.Current?.Windows.FirstOrDefault()?.Handler?.PlatformView as Microsoft.UI.Xaml.Window;

            if (nativeWindow is null) throw new InvalidOperationException("Не удалось получить окно приложения для выбора папки.");

            Windows.Storage.Pickers.FolderPicker picker = new()
            {
                SuggestedStartLocation = Windows.Storage.Pickers.PickerLocationId.DocumentsLibrary
            };

            picker.FileTypeFilter.Add("*");

            nint windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(nativeWindow);

            WinRT.Interop.InitializeWithWindow.Initialize(picker, windowHandle);

            Windows.Storage.StorageFolder? folder = await picker.PickSingleFolderAsync();

            if (folder is null) return;

            StoragePathEntry.Text = folder.Path;
            StatusLabel.Text = "Папка выбрана. Нажмите «Применить папку», чтобы сохранить.";
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync("Не удалось открыть выбор папки", exception.Message, "Закрыть");
        }
        #else
        await DisplayAlertAsync(
            "Выбор папки",
            "Системный диалог выбора папки доступен в версии для Windows. На Android укажите путь к доступной папке вручную.",
            "Закрыть");
        #endif
    }

    private void OnResetFolderClicked(object? sender, EventArgs e)
    {
        ThemeStorageService.Shared.ResetToDefault();

        StatusLabel.Text = "Используется внутренняя папка приложения.";

        RefreshInfo();
    }

    private void OnRefreshClicked(object? sender, EventArgs e)
    {
        RefreshInfo();

        StatusLabel.Text = "Сведения обновлены.";
    }

    private void RefreshInfo()
    {
        ThemeStorageService service = ThemeStorageService.Shared;
        CurrentFolderLabel.Text = service.CurrentRoot;

        if (!StoragePathEntry.IsFocused) StoragePathEntry.Text = service.CurrentRoot;

        FileCountLabel.Text = service.GetFileCount().ToString();
        StorageSizeLabel.Text = FormatSize(service.GetStorageSize());
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} Б",
        < 1024 * 1024 => $"{bytes / 1024d:0.0} КБ",
        < 1024L * 1024 * 1024 => $"{bytes / (1024d * 1024):0.0} МБ",
        _ => $"{bytes / (1024d * 1024 * 1024):0.00} ГБ"
    };
}
