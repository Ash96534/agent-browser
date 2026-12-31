using System.Text.Json.Serialization;

namespace AgentBrowser.Shared.Models;

// Accepts the documented names ("Load", "DOMContentLoaded", ...) as well as integers in JSON.
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum WaitUntil
{
    Load,
    DOMContentLoaded,
    NetworkIdle0,
    NetworkIdle2
}