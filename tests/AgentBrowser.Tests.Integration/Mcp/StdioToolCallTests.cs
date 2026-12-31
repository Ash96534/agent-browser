using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace AgentBrowser.Tests.Integration.Mcp;

/// <summary>
/// Drives the real MCP stdio server through tool calls against a real Chromium session, so the
/// MCP layer is verified end-to-end and not only by its tools/list handshake.
/// </summary>
[Trait("Category", "Mcp")]
public class StdioToolCallTests
{
    private const string Fixture = """
        <!doctype html>
        <html>
        <head><title>MCP Check</title></head>
        <body>
          <h1>MCP Check</h1>
          <p id="out">ready</p>
        </body>
        </html>
        """;

    private static string DataUrl => "data:text/html;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(Fixture));

    [Fact]
    public async Task McpServer_DrivesARealChromiumSessionThroughTools()
    {
        var repoRoot = FindRepositoryRoot();
        var project = Path.Combine(repoRoot, "src", "AgentBrowser.MCP", "AgentBrowser.MCP.csproj");
        var startInfo = new ProcessStartInfo("dotnet", $"run --project \"{project}\" --no-build")
        {
            WorkingDirectory = repoRoot,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };

        using var process = Process.Start(startInfo)!;
        var stdout = process.StandardOutput;
        var stderrTask = process.StandardError.ReadToEndAsync();
        var nextId = 1;

        try
        {
            await SendRequestAsync(process, stdout, stderrTask, nextId++, "initialize", new
            {
                protocolVersion = "2025-06-18",
                capabilities = new { },
                clientInfo = new { name = "mcp-e2e", version = "1.0" }
            });
            await process.StandardInput.WriteLineAsync("""{"jsonrpc":"2.0","method":"notifications/initialized"}""");
            await process.StandardInput.FlushAsync();

            // 1. Create a session through the MCP tool.
            var sessionJson = await CallToolAsync(process, stdout, stderrTask, nextId++, "browse_create_session", new { headless = true });
            using var sessionDoc = JsonDocument.Parse(sessionJson);
            var sessionId = GetStringIgnoreCase(sessionDoc.RootElement, "id");
            Assert.False(string.IsNullOrWhiteSpace(sessionId));

            try
            {
                // 2. Navigate to the data: URL fixture.
                var navigateJson = await CallToolAsync(process, stdout, stderrTask, nextId++, "browse_navigate",
                    new { sessionId, url = DataUrl, waitUntil = "Load" });
                using var navigateDoc = JsonDocument.Parse(navigateJson);
                Assert.Equal("MCP Check", GetStringIgnoreCase(navigateDoc.RootElement, "title"));

                // 3. Read the content, then a paged slice of it.
                var contentJson = await CallToolAsync(process, stdout, stderrTask, nextId++, "browse_get_content",
                    new { sessionId, format = "text" });
                using var contentDoc = JsonDocument.Parse(contentJson);
                var text = GetStringIgnoreCase(contentDoc.RootElement, "content");
                Assert.Contains("MCP Check", text);
                Assert.False(GetBoolIgnoreCase(contentDoc.RootElement, "truncated"));

                var sliceJson = await CallToolAsync(process, stdout, stderrTask, nextId++, "browse_get_content",
                    new { sessionId, format = "text", maxChars = 5, offset = 0 });
                using var sliceDoc = JsonDocument.Parse(sliceJson);
                Assert.Equal(5, GetStringIgnoreCase(sliceDoc.RootElement, "content")!.Length);
                Assert.True(GetBoolIgnoreCase(sliceDoc.RootElement, "truncated"));

                // 4. Wait for an element and check the network log.
                var waitJson = await CallToolAsync(process, stdout, stderrTask, nextId++, "browse_wait_for",
                    new { sessionId, selector = "#out", timeout = 5000 });
                Assert.Equal("true", waitJson.Trim(), ignoreCase: true);

                var networkJson = await CallToolAsync(process, stdout, stderrTask, nextId++, "browse_get_network",
                    new { sessionId });
                Assert.Contains("data:text/html", networkJson);

                // 5. Execute JavaScript and check the value.
                var jsJson = await CallToolAsync(process, stdout, stderrTask, nextId++, "browse_execute_js",
                    new { sessionId, script = "document.getElementById('out').textContent" });
                Assert.Contains("ready", jsJson);
            }
            finally
            {
                // 6. Always close the session (and its Chromium process).
                var closed = await CallToolAsync(process, stdout, stderrTask, nextId++, "browse_close_session",
                    new { sessionId });
                Assert.Equal("true", closed.Trim(), ignoreCase: true);
            }
        }
        finally
        {
            process.StandardInput.Close();
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                process.Kill(entireProcessTree: true);
            }
        }
    }

    private static async Task<JsonElement> SendRequestAsync(
        Process process,
        StreamReader stdout,
        Task<string> stderrTask,
        int id,
        string method,
        object parameters)
    {
        var payload = JsonSerializer.Serialize(new { jsonrpc = "2.0", id, method, @params = parameters });
        await process.StandardInput.WriteLineAsync(payload);
        await process.StandardInput.FlushAsync();

        while (true)
        {
            var line = await ReadRequiredLineAsync(stdout, TimeSpan.FromSeconds(120), stderrTask);
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            using var document = JsonDocument.Parse(line);
            var root = document.RootElement;
            if (!root.TryGetProperty("id", out var responseId) ||
                responseId.ValueKind != JsonValueKind.Number ||
                responseId.GetInt32() != id)
            {
                continue; // notification or unrelated message
            }

            if (root.TryGetProperty("error", out var error))
            {
                throw new InvalidOperationException($"MCP request '{method}' failed: {error}");
            }

            return root.GetProperty("result").Clone();
        }
    }

    private static async Task<string> CallToolAsync(
        Process process,
        StreamReader stdout,
        Task<string> stderrTask,
        int id,
        string name,
        object arguments)
    {
        var result = await SendRequestAsync(process, stdout, stderrTask, id, "tools/call",
            new Dictionary<string, object?> { ["name"] = name, ["arguments"] = arguments });

        if (result.TryGetProperty("isError", out var isError) && isError.ValueKind == JsonValueKind.True)
        {
            throw new InvalidOperationException($"MCP tool '{name}' failed: {result}");
        }

        var content = result.GetProperty("content").EnumerateArray().First();
        return content.GetProperty("text").GetString() ?? string.Empty;
    }

    private static string? GetStringIgnoreCase(JsonElement element, string name)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value.GetString();
            }
        }

        throw new InvalidOperationException($"Property '{name}' not found in {element}");
    }

    private static bool GetBoolIgnoreCase(JsonElement element, string name)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value.GetBoolean();
            }
        }

        throw new InvalidOperationException($"Property '{name}' not found in {element}");
    }

    private static async Task<string> ReadRequiredLineAsync(StreamReader stdout, TimeSpan timeout, Task<string> stderrTask)
    {
        var readTask = stdout.ReadLineAsync();
        var completed = await Task.WhenAny(readTask, Task.Delay(timeout));
        if (completed != readTask)
        {
            var stderr = await stderrTask;
            throw new TimeoutException($"MCP server did not write a response within {timeout}. stderr:{Environment.NewLine}{stderr}");
        }

        return await readTask ??
            throw new InvalidOperationException("MCP server closed stdout before sending a response.");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AgentBrowser.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ??
            throw new InvalidOperationException("Could not locate AgentBrowser.sln above the test output directory.");
    }
}
