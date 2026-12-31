using System.Text.Json.Serialization;

namespace AgentBrowser.Shared.Models;

/// <summary>
/// One network request observed in a session's page.
/// </summary>
public class NetworkEntry
{
    public DateTimeOffset Timestamp { get; set; }
    public string Url { get; set; } = string.Empty;
    public string Method { get; set; } = "GET";
    public string ResourceType { get; set; } = "other";

    /// <summary>HTTP status code, when a response was received.</summary>
    public int? Status { get; set; }

    /// <summary>Failure text when the request did not complete.</summary>
    public string? Error { get; set; }

    /// <summary>True when the session's blockedResourceTypes aborted this request.</summary>
    public bool Blocked { get; set; }

    /// <summary>Internal request correlation key; not part of the API response.</summary>
    [JsonIgnore]
    public string? RequestId { get; set; }
}
