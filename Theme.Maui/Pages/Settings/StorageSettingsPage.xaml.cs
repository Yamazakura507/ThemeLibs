using Microsoft.Maui.Controls.Shapes;
using Theme.Maui.Controls;
using Theme.Maui.Services;

namespace Theme.Maui.Pages.Settings;

public partial class StorageSettingsPage : ThemePage
{
    private string selectedTab = "folder";

    public StorageSettingsPage()
    {
        InitializeComponent();

        LoadSavedTheme();
        BuildTabs();
        RefreshInfo();
        SelectTab("folder");
    }

    private void BuildTabs()
    {
        StorageTabs.Children.Clear();
        StorageTabs.Children.Add(CreateTab("folder", "folder", "Расположение"));
        StorageTabs.Children.Add(CreateTab("usage", "storage", "Использование"));
        StorageTabs.Children.Add(CreateTab("info", "effects", "Справка"));
    }

    private View CreateTab(string key, string icon, string title)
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

        BuildTabs();

        StatusLabel.Text = string.Empty;

        if (key == "usage") RefreshInfo();
    }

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