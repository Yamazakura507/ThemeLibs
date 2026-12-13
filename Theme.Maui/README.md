# Theme.Maui

Central MAUI .NET 10 theme integration library.

## Projects

- **ThemeCoreLib** — immutable, renderer-neutral theme profile and effect configuration. Uses the existing ColorCoreLib colour and gradient models.
- **ThemeEffects.Maui** — animated GraphicsView background/effect renderer and bounded image preprocessor. Uses the existing HardwareCapabilitiesLib pipeline for one-time image grading.
- **Theme.Maui** — ThemePage, media/header composition, default resource dictionaries, built-in control styles, image/resource resolver and media playback.

## Integration

Add the project reference to `Theme.Maui.csproj`. Register the library's Windows/Android video handler in the application builder:

```csharp
using Theme.Maui.Hosting;

builder
    .UseMauiApp<App>()
    .UseThemeMaui();
```

`.UseThemeMaui()` registers `ThemeVideoViewHandler` for the active Windows or Android target. The library uses its own native video surface and does not require the CommunityToolkit MediaElement package.

Merge the library resources in `App.xaml`:


```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <theme:ThemeResources />
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

A page inherits the global backdrop, header, media layer and themed built-in controls:

```xml
<theme:ThemePage
    xmlns:theme="clr-namespace:Theme.Maui.Pages;assembly=Theme.Maui"
    x:Class="Client.Pages.HomePage"
    Title="Home">
    <VerticalStackLayout>
        <Label Text="Inherited theme" />
        <Button Text="Styled automatically" />
    </VerticalStackLayout>
</theme:ThemePage>
```

Set `Theme` on the page using a `ThemeProfile`. The available background modes are Solid, Gradient, Palette, Image, Video, YouTube and Audio. The always-present header shows audio controls only in Audio mode. It offers play, pause and stop; the visualizer reads a precomputed FFT spectrum aligned to the player's playback position.

## Resource overrides

Application dictionaries are searched before library defaults by `ResourcesLib`. Override any key by placing it in the application's own resources, or in a merged dictionary added after `ThemeResources`:

```xml
<Color x:Key="Theme.Colors.Accent">#00D7B5</Color>
<Color x:Key="Theme.Colors.Surface">#101D2A</Color>
<Color x:Key="Theme.Colors.Text">#F8FCFF</Color>
```

Use `ThemeResourceResolver.Get<T>`, `TryGet<T>` or `GetImage` for runtime lookups. Image resolution follows app override → component default dictionary → packaged fallback, matching ResourcesLib.

## Effect catalog

Background: particles, dust, stars, bokeh, snow, rain, Matrix rain, aurora, wave lines, scanlines, neon grid, fireflies, noise, light rays, vignette, orbit rings and soft glow.

Gradient: flow, hue cycle, pulse and ripple.

Each effect has independent density, speed, opacity, scale, intensity, softness, blur and seed settings. Animation is time-based, modulo-wrapped/periodic, lifecycle-aware and throttled on low-core devices.

Image color grading runs once per image change. The existing GPU backend is used when available; the existing CPU fallback handles other platforms. Full-size bitmap work is capped to 960 px on the longest side by default.