namespace AgentBrowser.Shared.Models.Responses;

public sealed record HtmlResponse
{
    /// <summary>The returned content (all of it unless maxChars/offset asked for a slice).</summary>
    public string Content { get; set; } = string.Empty;
    public string Format { get; set; } = "html";

    /// <summary>Length of the whole content before slicing.</summary>
    public int TotalChars { get; set; }

    /// <summary>True when more content follows the returned slice.</summary>
    public bool Truncated { get; set; }
}