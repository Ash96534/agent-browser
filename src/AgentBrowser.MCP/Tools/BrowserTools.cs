using AgentBrowser.Browser.Browser;
using AgentBrowser.Core.Extraction;
using AgentBrowser.Core.Services;
using AgentBrowser.Shared.Models;
using AgentBrowser.Shared.Models.Requests;
using AgentBrowser.Shared.Models.Responses;
using AgentBrowser.Shared.Models.Extraction;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Text.Json;

namespace AgentBrowser.MCP.Tools;

/// <summary>
/// MCP tools for controlling the single-tab AgentBrowser MVP.
/// </summary>
[McpServerToolType]
public static class BrowserTools
{
    /// <summary>
    /// Creates a fresh browser session.
    /// </summary>
    [McpServerTool(Name = "browse_create_session")]
    [Description("Create a new browser session. Returns the session ID to use with other tools.")]
    public static async Task<SessionResponse> CreateSession(
        IServiceProvider services,
        bool headless = true,
        CancellationToken cancellationToken = default)
    {
        var sessionService = services.GetRequiredService<ISessionService>();
        return await sessionService.CreateSessionAsync(new SessionOptions { Headless = headless }, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Closes a browser session.
    /// </summary>
    [McpServerTool(Name = "browse_close_session")]
    [Description("Close a browser session and release its Chromium process.")]
    public static async Task<bool> CloseSession(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        var sessionService = services.GetRequiredService<ISessionService>();
        return await sessionService.CloseSessionAsync(sessionId).ConfigureAwait(false);
    }

    /// <summary>
    /// Navigates a session to a URL.
    /// </summary>
    [McpServerTool(Name = "browse_navigate")]
    [Description("Navigate a session to an absolute URL.")]
    public static async Task<NavigateResponse> Navigate(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("Absolute URL, including the scheme.")] string url,
        [Description("One of Load, DOMContentLoaded, NetworkIdle0, or NetworkIdle2.")]
        string? waitUntil = null,
        [Description("Navigation timeout in milliseconds. Defaults to 30000.")]
        int? timeout = null,
        CancellationToken cancellationToken = default)
    {
        var navigationService = services.GetRequiredService<INavigationService>();
        var request = new NavigateRequest
        {
            Url = url,
            Timeout = timeout,
            WaitUntil = ParseWaitUntil(waitUntil)
        };

        return await navigationService.NavigateAsync(sessionId, request, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Clicks an element by CSS selector.
    /// </summary>
    [McpServerTool(Name = "browse_click")]
    [Description("Click an element by CSS selector.")]
    public static async Task<bool> Click(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("CSS selector for the element to click.")] string selector,
        [Description("Delay between mouse down and up in milliseconds.")] int delay = 0,
        [Description("0 = left, 1 = middle, 2 = right.")] int button = 0,
        [Description("Number of clicks.")] int clickCount = 1,
        [Description("Milliseconds to wait for the element to become visible before clicking. 0 skips the wait.")] int waitTimeoutMs = 30000,
        CancellationToken cancellationToken = default)
    {
        var domService = services.GetRequiredService<IDomService>();
        var request = new ClickRequest
        {
            Selector = selector,
            Options = new ClickOptions
            {
                Delay = delay,
                Button = button,
                ClickCount = clickCount,
                WaitTimeoutMs = waitTimeoutMs
            }
        };

        await domService.ClickAsync(sessionId, request, cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Types text into an element by CSS selector.
    /// </summary>
    [McpServerTool(Name = "browse_type")]
    [Description("Type text into an element by CSS selector.")]
    public static async Task<bool> Type(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("CSS selector for the input element.")] string selector,
        [Description("Text to type.")] string text,
        [Description("Delay between keystrokes in milliseconds.")] int delay = 0,
        [Description("Clear the field before typing.")] bool clearFirst = true,
        [Description("Milliseconds to wait for the element to become visible before typing. 0 skips the wait.")] int waitTimeoutMs = 30000,
        CancellationToken cancellationToken = default)
    {
        var domService = services.GetRequiredService<IDomService>();
        var request = new TypeRequest
        {
            Selector = selector,
            Text = text,
            Delay = delay,
            ClearFirst = clearFirst,
            WaitTimeoutMs = waitTimeoutMs
        };

        await domService.TypeAsync(sessionId, request, cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Gets the rendered HTML for a session.
    /// </summary>
    [McpServerTool(Name = "browse_get_html")]
    [Description("Get the rendered HTML for a session.")]
    public static async Task<string> GetHtml(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        CancellationToken cancellationToken = default)
    {
        var navigationService = services.GetRequiredService<INavigationService>();
        var response = await navigationService.GetHtmlAsync(sessionId, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
        return response.Content;
    }

    /// <summary>
    /// Gets page content as text, markdown or html, optionally sliced for long pages.
    /// </summary>
    [McpServerTool(Name = "browse_get_content")]
    [Description("Get the page content as text, markdown or html. Use maxChars and offset to page through long content.")]
    public static async Task<HtmlResponse> GetContent(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("Content format: text, markdown, or html.")] string format = "text",
        [Description("Maximum characters to return. Omit for the whole content.")] int? maxChars = null,
        [Description("Characters to skip from the start of the content.")] int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var navigationService = services.GetRequiredService<INavigationService>();
        return await navigationService.GetContentAsync(
                sessionId, ContentFormatParser.ParseOrDefault(format), maxChars, offset, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Waits until a selector is present on the page.
    /// </summary>
    [McpServerTool(Name = "browse_wait_for")]
    [Description("Wait until an element matching the CSS selector is present on the page.")]
    public static async Task<bool> WaitFor(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("CSS selector to wait for.")] string selector,
        [Description("Timeout in milliseconds. Defaults to 30000.")] int timeout = 30000,
        CancellationToken cancellationToken = default)
    {
        var domService = services.GetRequiredService<IDomService>();
        await domService.WaitForSelectorAsync(sessionId, selector, timeout, cancellationToken).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Gets the buffered network request log for a session.
    /// </summary>
    [McpServerTool(Name = "browse_get_network")]
    [Description("Get the recent network requests for a session (url, method, resource type, status, error, blocked).")]
    public static async Task<IReadOnlyList<NetworkEntry>> GetNetwork(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        CancellationToken cancellationToken = default)
    {
        var browserManager = services.GetRequiredService<IBrowserManager>();
        return await browserManager.GetNetworkLogAsync(sessionId, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Captures a screenshot of the page.
    /// </summary>
    [McpServerTool(Name = "browse_get_screenshot")]
    [Description("Capture a screenshot of the page as base64 image data.")]
    public static async Task<ScreenshotResponse> GetScreenshot(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("Capture the full scrollable page instead of the viewport.")] bool fullPage = false,
        [Description("Image format: png, jpeg, jpg, or webp.")] string format = "png",
        [Description("JPEG/WebP quality from 0 to 100.")] int? quality = null,
        [Description("Maximum allowed screenshot size in bytes.")] int? maxBytes = null,
        [Description("Optional CSS selector: capture only this element (implies type=element).")] string? selector = null,
        [Description("Screenshot type: viewport, fullpage, or element. Inferred from selector/fullPage when omitted.")] string? type = null,
        CancellationToken cancellationToken = default)
    {
        var screenshotService = services.GetRequiredService<IScreenshotService>();
        var screenshotType = !string.IsNullOrWhiteSpace(type)
            ? Enum.Parse<ScreenshotType>(type, ignoreCase: true)
            : !string.IsNullOrWhiteSpace(selector)
                ? ScreenshotType.Element
                : fullPage ? ScreenshotType.FullPage : ScreenshotType.Viewport;
        var request = new ScreenshotRequest
        {
            Type = screenshotType,
            Selector = selector,
            FullPage = screenshotType == ScreenshotType.FullPage,
            Format = format,
            Quality = quality,
            MaxBytes = maxBytes
        };

        return await screenshotService.CaptureAsync(sessionId, request, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Executes JavaScript and returns its JSON value.
    /// </summary>
    [McpServerTool(Name = "browse_execute_js")]
    [Description("Execute JavaScript in the page and return the JSON value.")]
    public static async Task<JsonElement> ExecuteJs(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("JavaScript expression or function source to evaluate.")] string script,
        CancellationToken cancellationToken = default)
    {
        var domService = services.GetRequiredService<IDomService>();
        var request = new ExecuteJsRequest { Script = script };
        return await domService.ExecuteJsAsync<JsonElement>(sessionId, request, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Extracts hidden page metadata.
    /// </summary>
    [McpServerTool(Name = "browse_get_metadata")]
    [Description("Extract hidden metadata such as Open Graph, Twitter cards, canonical URLs, and JSON-LD.")]
    public static async Task<PageMetadata> GetMetadata(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        CancellationToken cancellationToken = default)
    {
        var extractionService = services.GetRequiredService<ExtractionService>();
        return await extractionService.ExtractMetadataAsync(sessionId, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Extracts a basic invoice schema from the page.
    /// </summary>
    [McpServerTool(Name = "browse_get_invoice")]
    [Description("Extract invoice fields from embedded structured data.")]
    public static async Task<InvoiceInfo> GetInvoice(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        CancellationToken cancellationToken = default)
    {
        var extractionService = services.GetRequiredService<ExtractionService>();
        return await extractionService.ExtractInvoiceAsync(sessionId, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Extracts prices from the page.
    /// </summary>
    [McpServerTool(Name = "browse_get_prices")]
    [Description("Extract prices from data attributes, itemprop markup, and currency patterns.")]
    public static async Task<IReadOnlyList<PriceInfo>> GetPrices(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("Maximum number of prices to return.")] int? max = null,
        CancellationToken cancellationToken = default)
    {
        var extractionService = services.GetRequiredService<ExtractionService>();
        return await extractionService.ExtractPricesAsync(sessionId, max, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Extracts images with context from the page.
    /// </summary>
    [McpServerTool(Name = "browse_get_images")]
    [Description("Extract images with alt text, dimensions, captions, and parent context.")]
    public static async Task<IReadOnlyList<ImageInfo>> GetImages(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("Maximum number of images to return.")] int? max = null,
        CancellationToken cancellationToken = default)
    {
        var extractionService = services.GetRequiredService<ExtractionService>();
        return await extractionService.ExtractImagesAsync(sessionId, max, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Extracts forms from the page.
    /// </summary>
    [McpServerTool(Name = "browse_get_forms")]
    [Description("Extract forms, fields, labels, and required attributes.")]
    public static async Task<IReadOnlyList<FormInfo>> GetForms(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("Maximum number of forms to return.")] int? max = null,
        CancellationToken cancellationToken = default)
    {
        var extractionService = services.GetRequiredService<ExtractionService>();
        return await extractionService.ExtractFormsAsync(sessionId, max, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Extracts links from the page.
    /// </summary>
    [McpServerTool(Name = "browse_get_links")]
    [Description("Extract links with href, text, title, rel, and target.")]
    public static async Task<IReadOnlyList<LinkInfo>> GetLinks(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("Maximum number of links to return.")] int? max = null,
        [Description("Only return links on the same origin as the current page.")] bool sameOrigin = false,
        CancellationToken cancellationToken = default)
    {
        var extractionService = services.GetRequiredService<ExtractionService>();
        return await extractionService.ExtractLinksAsync(sessionId, max, sameOrigin, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Lists active browser sessions.
    /// </summary>
    [McpServerTool(Name = "browse_list_sessions")]
    [Description("List active browser sessions.")]
    public static async Task<IReadOnlyList<SessionResponse>> ListSessions(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        _ = cancellationToken;
        var sessionService = services.GetRequiredService<ISessionService>();
        return (await sessionService.GetAllSessionsAsync().ConfigureAwait(false)).ToList();
    }

    /// <summary>
    /// Gets runtime health and diagnostics.
    /// </summary>
    [McpServerTool(Name = "browse_healthcheck")]
    [Description("Get service diagnostics, uptime, and active sessions.")]
    public static async Task<DiagnosticsResponse> Healthcheck(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        var browserManager = services.GetRequiredService<IBrowserManager>();
        return await browserManager.GetDiagnosticsAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Closes every active browser session.
    /// </summary>
    [McpServerTool(Name = "browse_close_all_sessions")]
    [Description("Close every active browser session.")]
    public static async Task<int> CloseAllSessions(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        var sessionService = services.GetRequiredService<ISessionService>();
        var sessions = (await sessionService.GetAllSessionsAsync().ConfigureAwait(false)).ToList();

        var closed = 0;
        foreach (var session in sessions)
        {
            if (await sessionService.CloseSessionAsync(session.Id).ConfigureAwait(false))
            {
                closed++;
            }
        }

        return closed;
    }

    /// <summary>
    /// Gets the crash or closed state of a session.
    /// </summary>
    [McpServerTool(Name = "browse_get_session_health")]
    [Description("Get whether a session's browser is active or has crashed.")]
    public static async Task<SessionHealthResponse> GetSessionHealth(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        CancellationToken cancellationToken = default)
    {
        var browserManager = services.GetRequiredService<IBrowserManager>();
        return await browserManager.GetSessionHealthAsync(sessionId, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Recycles a session's browser and page, preserving the session ID and last URL.
    /// </summary>
    [McpServerTool(Name = "browse_restart_session")]
    [Description("Recycle a crashed session while keeping the session ID and last URL when possible.")]
    public static async Task<bool> RestartSession(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        CancellationToken cancellationToken = default)
    {
        var browserManager = services.GetRequiredService<IBrowserManager>();
        return await browserManager.RestartSessionAsync(sessionId, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Gets recent console logs for a session.
    /// </summary>
    [McpServerTool(Name = "browse_get_console_logs")]
    [Description("Get recent console log entries for a session.")]
    public static async Task<IReadOnlyList<ConsoleLogEntry>> GetConsoleLogs(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        CancellationToken cancellationToken = default)
    {
        var browserManager = services.GetRequiredService<IBrowserManager>();
        return await browserManager.GetConsoleLogsAsync(sessionId, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets recent page errors for a session.
    /// </summary>
    [McpServerTool(Name = "browse_get_page_errors")]
    [Description("Get recent page errors for a session.")]
    public static async Task<IReadOnlyList<PageErrorEntry>> GetPageErrors(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        CancellationToken cancellationToken = default)
    {
        var browserManager = services.GetRequiredService<IBrowserManager>();
        return await browserManager.GetPageErrorsAsync(sessionId, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Lists visible, actionable elements on the page.
    /// </summary>
    [McpServerTool(Name = "browse_clickable_elements")]
    [Description("List visible, actionable elements on the page.")]
    public static async Task<IReadOnlyList<ClickableElement>> ClickableElements(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        CancellationToken cancellationToken = default)
    {
        var browserManager = services.GetRequiredService<IBrowserManager>();
        return await browserManager.GetClickableElementsAsync(sessionId, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Fills fields by visible label text.
    /// </summary>
    [McpServerTool(Name = "browse_fill_by_label")]
    [Description("Fill form fields by matching visible label text.")]
    public static async Task<FillResult> FillByLabel(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("Mapping of label text to value, e.g. { Name: \"Ash\" }.")] Dictionary<string, string> fields,
        CancellationToken cancellationToken = default)
    {
        var browserManager = services.GetRequiredService<IBrowserManager>();
        return await browserManager.FillByLabelsAsync(sessionId, fields, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Compares the current viewport screenshot to the previous screenshot.
    /// </summary>
    [McpServerTool(Name = "browse_visual_diff")]
    [Description("Compare the current viewport screenshot to the previous screenshot.")]
    public static async Task<VisualDiffResult> VisualDiff(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        CancellationToken cancellationToken = default)
    {
        var browserManager = services.GetRequiredService<IBrowserManager>();
        return await browserManager.GetVisualDiffAsync(sessionId, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Clicks an element only when confirmation is explicitly set.
    /// </summary>
    [McpServerTool(Name = "browse_click_safe")]
    [Description("Click an element only with confirm=true; payment and purchase labels are blocked.")]
    public static async Task<bool> ClickSafe(
        IServiceProvider services,
        [Description("The session ID returned by browse_create_session.")] string sessionId,
        [Description("CSS selector.")] string selector,
        [Description("Must be true.")] bool confirm = false,
        CancellationToken cancellationToken = default)
    {
        var browserManager = services.GetRequiredService<IBrowserManager>();
        return await browserManager.ClickSafeAsync(sessionId, selector, confirm, cancellationToken).ConfigureAwait(false);
    }

    private static WaitUntil? ParseWaitUntil(string? waitUntil)
    {
        if (string.IsNullOrWhiteSpace(waitUntil))
        {
            return null;
        }

        if (Enum.TryParse<WaitUntil>(waitUntil, ignoreCase: true, out var parsed))
        {
            return parsed;
        }

        throw new ArgumentException(
            $"Unknown waitUntil value '{waitUntil}'. Use Load, DOMContentLoaded, NetworkIdle0, or NetworkIdle2.",
            nameof(waitUntil));
    }
}
