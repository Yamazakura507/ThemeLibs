#if WINDOWS
using Microsoft.UI.Xaml.Controls;
using Microsoft.Web.WebView2.Core;
#endif

namespace Theme.Maui.Controls;

/// <summary>
/// A WebView configured with the application identity required by YouTube embedded players.
/// </summary>
public sealed class YouTubeWebView : WebView
{
    #if WINDOWS
    private CoreWebView2? configuredCoreWebView;
    #endif

    /// <summary>
    /// Creates a YouTube WebView and configures platform-specific referrer handling.
    /// </summary>
    public YouTubeWebView()
    {
        #if WINDOWS
        HandlerChanged += OnHandlerChanged;
        #endif
    }

    /// <summary>
    /// Gets the HTTPS origin used to identify the consuming application to YouTube.
    /// </summary>
    public static string ClientOrigin
    {
        get
        {
            string packageName = AppInfo.Current.PackageName?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(packageName) || Uri.CheckHostName(packageName) != UriHostNameType.Dns)
                throw new InvalidOperationException("Для встроенного проигрывателя YouTube требуется корректный идентификатор приложения (PackageName).");

            return $"https://{packageName}";
        }
    }

    /// <summary>
    /// Creates an HTML source with an application HTTPS base URL for platforms that support it.
    /// </summary>
    public HtmlWebViewSource CreateHtmlSource(string html)
    {
        ArgumentNullException.ThrowIfNull(html);

        return new HtmlWebViewSource
        {
            Html = html,
            BaseUrl = ClientOrigin + "/"
        };
    }

    #if WINDOWS
    private void OnHandlerChanged(object? sender, EventArgs e)
    {
        if (Handler?.PlatformView is not WebView2 platformView) return;

        if (platformView.CoreWebView2 is CoreWebView2 coreWebView)
        {
            ConfigureCoreWebView(coreWebView);

            return;
        }

        platformView.CoreWebView2Initialized -= OnCoreWebView2Initialized;
        platformView.CoreWebView2Initialized += OnCoreWebView2Initialized;
    }

    private void OnCoreWebView2Initialized(WebView2 sender, CoreWebView2InitializedEventArgs args)
    {
        if (args.Exception is null && sender.CoreWebView2 is CoreWebView2 coreWebView) ConfigureCoreWebView(coreWebView);
    }

    private void ConfigureCoreWebView(CoreWebView2 coreWebView)
    {
        if (ReferenceEquals(configuredCoreWebView, coreWebView)) return;

        configuredCoreWebView = coreWebView;

        coreWebView.AddWebResourceRequestedFilter("https://www.youtube.com/*", CoreWebView2WebResourceContext.All);
        coreWebView.AddWebResourceRequestedFilter("https://www.youtube-nocookie.com/*", CoreWebView2WebResourceContext.All);
        coreWebView.WebResourceRequested += OnWebResourceRequested;
    }

    private void OnWebResourceRequested(CoreWebView2 sender, CoreWebView2WebResourceRequestedEventArgs args)
    {
        if (!Uri.TryCreate(args.Request.Uri, UriKind.Absolute, out Uri? uri)) return;

        if (uri.Host.Equals("youtube.com", StringComparison.OrdinalIgnoreCase) ||
            uri.Host.EndsWith(".youtube.com", StringComparison.OrdinalIgnoreCase) ||
            uri.Host.Equals("youtube-nocookie.com", StringComparison.OrdinalIgnoreCase) ||
            uri.Host.EndsWith(".youtube-nocookie.com", StringComparison.OrdinalIgnoreCase))
        {
            args.Request.Headers.SetHeader("Referer", ClientOrigin + "/");
        }
    }
    #endif
}
