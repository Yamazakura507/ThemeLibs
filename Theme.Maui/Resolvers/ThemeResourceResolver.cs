using ResourcesLib.Extensions;
using ResourcesLib.Resolvers;

namespace Theme.Maui.Resolvers;

/// <summary>
/// Resolves application overrides before the library fallback theme values.
/// </summary>
public static class ThemeResourceResolver
{
    /// <summary>
    /// Retrieves a theme resource by key and returns the supplied fallback when the resource is unavailable or has an incompatible type.
    /// </summary>
    public static T Get<T>(string key, T fallback)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return ResourceDictionaryExtensions.TryFindApplicationResource(key, out object? value) && value is T typed ? typed : fallback;
    }

    /// <summary>
    /// Attempts to retrieve a theme resource by key without throwing when the resource is unavailable.
    /// </summary>
    public static bool TryGet<T>(string key, out T? value)
    {
        if (ResourceDictionaryExtensions.TryFindApplicationResource(key, out object? resource) && resource is T typed)
        {
            value = typed;

            return true;
        }

        value = default;

        return false;
    }

    /// <summary>
    /// Resolves an image resource by key and returns an ImageSource suitable for MAUI image controls.
    /// </summary>
    public static ImageSource GetImage(
        string key,
        string fallbackFile,
        ResourceDictionary? defaults = null,
        IEnumerable<string>? applicationAliases = null) => ImageResourceResolver.Get(key, fallbackFile, defaults, applicationAliases);
}
