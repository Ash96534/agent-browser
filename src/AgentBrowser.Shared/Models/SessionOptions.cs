namespace AgentBrowser.Shared.Models;

public class SessionOptions
{
    public bool Headless { get; set; } = true;
    public Viewport? Viewport { get; set; }
    public string? UserAgent { get; set; }
    public bool IgnoreHTTPSErrors { get; set; } = true;
    public bool DumpIO { get; set; } = false;
    public List<string>? Args { get; set; }

    /// <summary>
    /// Resource types to abort before they load, e.g. "image", "font", "media", "stylesheet".
    /// Values are matched case-insensitively against Puppeteer's resource type names.
    /// </summary>
    public List<string>? BlockedResourceTypes { get; set; }
}