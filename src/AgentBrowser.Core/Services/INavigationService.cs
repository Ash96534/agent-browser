using AgentBrowser.Shared.Models;
using AgentBrowser.Shared.Models.Requests;
using AgentBrowser.Shared.Models.Responses;

namespace AgentBrowser.Core.Services;

/// <summary>
/// Navigation and page-content operations.
/// </summary>
public interface INavigationService
{
    /// <summary>
    /// Navigates a session to a URL.
    /// </summary>
    Task<NavigateResponse> NavigateAsync(string sessionId, NavigateRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the rendered HTML, optionally sliced with <paramref name="maxChars"/> and <paramref name="offset"/>.
    /// </summary>
    Task<HtmlResponse> GetHtmlAsync(string sessionId, int? maxChars = null, int offset = 0, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets page content in the requested format, optionally sliced with <paramref name="maxChars"/> and <paramref name="offset"/>.
    /// </summary>
    Task<HtmlResponse> GetContentAsync(string sessionId, ContentFormat format = ContentFormat.Text, int? maxChars = null, int offset = 0, CancellationToken cancellationToken = default);
}
