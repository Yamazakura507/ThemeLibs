using ResourcesLib.Extensions;
using ResourcesLib.Resolvers;

namespace Theme.Maui.Resolvers;

/// <summary>
/// Resolves application overrides before the library fallback theme values.
/// </summary>
public static class ThemeResourceResolver
{
    public static T Get<T>(string key, T fallback)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        return ResourceDictionaryExtensions.TryFindApplicationResource(key, out object? value) && value is T typed ? typed : fallback;
    }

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

    public static ImageSource GetImage(
        string key,
        string fallbackFile,
        ResourceDictionary? defaults = null,
        IEnumerable<string>? applicationAliases = null) => ImageResourceResolver.Get(key, fallbackFile, defaults, applicationAliases);
}