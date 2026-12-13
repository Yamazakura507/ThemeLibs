namespace Theme.Maui.Models
{
    internal sealed record NavigationItemModel(string Key, string Icon, string Title, string Description)
    {
        public string AutomationId => $"settings-nav-surface-{Key}";
    }
}
