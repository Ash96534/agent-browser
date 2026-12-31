using AgentBrowser.Browser.Browser;
using AgentBrowser.Shared.Models;
using AgentBrowser.Shared.Models.Requests;
using AgentBrowser.Shared.Models.Responses;
using Microsoft.Extensions.Logging;

namespace AgentBrowser.Core.Services;

/// <summary>
/// Maps browser navigation results to API response models.
/// </summary>
public sealed class NavigationService : INavigationService
{
    private readonly IBrowserManager _browserManager;
    private readonly ILogger<NavigationService> _logger;

    /// <summary>
    /// Creates a navigation service.
    /// </summary>
    public NavigationService(IBrowserManager browserManager, ILogger<NavigationService> logger)
    {
        _browserManager = browserManager;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<NavigateResponse> NavigateAsync(
        string sessionId,
        NavigateRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await _browserManager
            .NavigateAsync(sessionId, request, cancellationToken)
            .ConfigureAwait(false);

        _logger.LogInformation("Navigated session {SessionId} to {Url}", sessionId, result.Url);

        return new NavigateResponse
        {
            Success = true,
            Url = result.Url,
            Title = result.Title,
            Timestamp = DateTime.UtcNow
        };
    }

    /// <inheritdoc />
    public async Task<HtmlResponse> GetHtmlAsync(
        string sessionId,
        int? maxChars = null,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var html = await _browserManager.GetHtmlAsync(sessionId, cancellationToken).ConfigureAwait(false);
        return Slice(html, "html", maxChars, offset);
    }

    private static string FormatName(ContentFormat format) => format switch
    {
        ContentFormat.Html => "html",
        ContentFormat.Markdown => "markdown",
        _ => "text"
    };

    /// <inheritdoc />
    public async Task<HtmlResponse> GetContentAsync(
        string sessionId,
        ContentFormat format = ContentFormat.Text,
        int? maxChars = null,
        int offset = 0,
        CancellationToken cancellationToken = default)
    {
        var content = await _browserManager.GetContentAsync(sessionId, format, cancellationToken)
            .ConfigureAwait(false);
        return Slice(content, FormatName(format), maxChars, offset);
    }

    /// <summary>
    /// Returns the whole content, or the <paramref name="offset"/>.. slice of at most
    /// <paramref name="maxChars"/> characters, with enough metadata for an agent to ask for the next page.
    /// </summary>
    private static HtmlResponse Slice(string content, string format, int? maxChars, int offset)
    {
        if (offset < 0)
        {
            throw new ArgumentException("offset must be zero or positive.", nameof(offset));
        }

        if (maxChars is < 0)
        {
            throw new ArgumentException("maxChars must be zero or positive.", nameof(maxChars));
        }

        var total = content.Length;
        var start = Math.Min(offset, total);
        var available = total - start;
        var take = maxChars is null ? available : Math.Min(maxChars.Value, available);

        return new HtmlResponse
        {
            Content = content.Substring(start, take),
            Format = format,
            TotalChars = total,
            Truncated = start + take < total
        };
    }
}
