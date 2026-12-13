using Theme.Maui.Controls;
using Theme.Maui.Services;

namespace Theme.Maui.Pages.Settings;

/// <summary>
/// Manages the application's storage location, usage information, and storage guidance.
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

    /// <summary>
    /// Identifies the selected storage settings section.
    /// </summary>
    public static readonly BindableProperty SelectedTabProperty =
        BindableProperty.Create(nameof(SelectedTab), typeof(string), typeof(StorageSettingsPage), "folder");

    /// <summary>
    /// Gets the key of the currently selected storage settings section.
    /// </summary>
    public string SelectedTab
    {
        get => (string)GetValue(SelectedTabProperty);
        private set => SetValue(SelectedTabProperty, value);
    }

    /// <summary>
    /// Initializes the storage settings page, restores its selected tab, and loads storage information.
    /// </summary>
    public StorageSettingsPage()
    {
        InitializeComponent();

        LoadSavedTheme();
        RefreshInfo();
        SelectTab("folder");
    }

    private void OnStorageTabSelected(object? sender, EventArgs e)
    {
        if (sender is SettingsTabItem tab) SelectTab(tab.Key);
    }

    private void SelectTab(string key)
    {
        SelectedTab = key;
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

            StatusLabel.Text = "Содержимое перенесено. Новые файлы будут импортироваться в новую папку.";

            RefreshInfo();
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync("Не удалось выбрать папку", exception.Message, "Закрыть");
            RefreshInfo();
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

    private async void OnResetFolderClicked(object? sender, EventArgs e)
    {
        try
        {
            await ThemeStorageService.Shared.ResetToDefaultAsync();

            StatusLabel.Text = "Содержимое перенесено во внутреннюю папку приложения.";
            RefreshInfo();
        }
        catch (Exception exception)
        {
            await DisplayAlertAsync("Не удалось перенести хранилище", exception.Message, "Закрыть");
            RefreshInfo();
        }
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
