namespace Theme.Maui.Models
{
    /// <summary>
    /// Describes a Wallpaper Engine item discovered on the local device.
    /// </summary>
    /// <param name="Name">Display name of the wallpaper.</param>
    /// <param name="Source">Path or URI used to load the wallpaper.</param>
    /// <param name="IsVideo">Indicates whether the wallpaper is video-based.</param>
    /// <param name="Preview">Optional path to a preview image.</param>
    /// <param name="IsScenePreview">Indicates whether the preview represents a scene project.</param>
    public sealed record WallpaperEngineItem(string Name, string Source, bool IsVideo, string? Preview, bool IsScenePreview = false);
}
