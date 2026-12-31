using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using AgentBrowser.Shared.Models;
using AgentBrowser.Shared.Models.Extraction;
using AgentBrowser.Shared.Models.Requests;
using AgentBrowser.Shared.Models.Responses;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AgentBrowser.Tests.Integration.EndToEnd;

/// <summary>
/// Drives the real HTTP API against a real Chromium session (no mocks) with a self-contained
/// data: URL fixture. This is the "an agent actually uses the product" test: a session is
/// created, a page is loaded, it is read, interacted with, screenshotted, restarted and closed.
/// </summary>
[Trait("Category", "Browser")]
public class AgentBrowserEndToEndTests
{
    private const string Fixture = """
        <!doctype html>
        <html>
        <head>
          <title>E2E Shop</title>
          <meta name="description" content="End to end fixture">
          <meta property="og:title" content="E2E OG Title">
          <script type="application/ld+json">{"@context":"https://schema.org","@type":"Product","name":"Widget"}</script>
        </head>
        <body>
          <h1 id="heading">E2E Shop</h1>
          <form id="search" action="https://example.com/search" method="post">
            <label for="q">Query</label>
            <input id="q" name="q">
            <button id="go" type="button">Search</button>
          </form>
          <div class="product" data-context="product-card">
            <span class="price">$1,234.50</span>
          </div>
          <a href="https://example.com/item/1" title="Item One">Item One</a>
          <div id="out"></div>
          <script>
            document.getElementById('go').addEventListener('click', () => {
              document.getElementById('out').textContent = 'clicked:' + document.getElementById('q').value;
            });
            console.log('e2e-ready');
          </script>
        </body>
        </html>
        """;

    private static string DataUrl => "data:text/html;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(Fixture));

    [Fact]
    public async Task Agent_CanDriveAFullResearchFlowThroughThePublicApi()
    {
        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        // 1. Create a session.
        var createResponse = await client.PostAsJsonAsync("/session", new SessionOptions { Headless = true });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var session = await createResponse.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.NotNull(session);
        Assert.NotEmpty(session!.Id);

        try
        {
            // 2. Navigate and read the page back.
            var navigateResponse = await client.PostAsJsonAsync(
                $"/session/{session.Id}/navigate", new NavigateRequest { Url = DataUrl, WaitUntil = WaitUntil.Load });
            Assert.Equal(HttpStatusCode.OK, navigateResponse.StatusCode);
            var navigate = await navigateResponse.Content.ReadFromJsonAsync<NavigateResponse>();
            Assert.NotNull(navigate);
            Assert.True(navigate!.Success);
            Assert.Equal("E2E Shop", navigate.Title);

            var content = await client.GetFromJsonAsync<HtmlResponse>($"/session/{session.Id}/content?format=text");
            Assert.Contains("E2E Shop", content!.Content);
            Assert.True(content.TotalChars >= content.Content.Length);
            Assert.False(content.Truncated);

            // Content can be paged so a long page never floods an agent's context.
            var sliced = await client.GetFromJsonAsync<HtmlResponse>(
                $"/session/{session.Id}/content?format=text&maxChars=10&offset=2");
            Assert.Equal(10, sliced!.Content.Length);
            Assert.Equal(content.TotalChars, sliced.TotalChars);
            Assert.True(sliced.Truncated);
            Assert.Equal(content.Content.Substring(2, 10), sliced.Content);

            // The session's network log recorded the document request.
            var network = await client.GetFromJsonAsync<IReadOnlyList<NetworkEntry>>($"/session/{session.Id}/network");
            Assert.Contains(network!, entry => entry.Url.StartsWith("data:text/html", StringComparison.Ordinal));

            // 3. Extract everything the fixture hides in markup.
            var metadata = await client.GetFromJsonAsync<PageMetadata>($"/session/{session.Id}/extract/metadata");
            Assert.Equal("E2E Shop", metadata!.Title);
            Assert.Equal("E2E OG Title", metadata.OpenGraph["og:title"]);
            Assert.Contains(metadata.JsonLd, item => item.GetProperty("@type").GetString() == "Product");

            var prices = await client.GetFromJsonAsync<IReadOnlyList<PriceInfo>>($"/session/{session.Id}/extract/prices");
            Assert.Contains(prices!, price => price.Value == 1234.50m);

            var links = await client.GetFromJsonAsync<IReadOnlyList<LinkInfo>>($"/session/{session.Id}/extract/links");
            Assert.Contains(links!, link => link.Href == "https://example.com/item/1" && link.Text == "Item One");

            var forms = await client.GetFromJsonAsync<IReadOnlyList<FormInfo>>($"/session/{session.Id}/extract/forms");
            var form = Assert.Single(forms!);
            Assert.Equal("https://example.com/search", form.Action);
            Assert.Equal("POST", form.Method);
            Assert.Contains(form.Fields, field => field.Name == "q" && field.Type == "text" && field.Label == "Query");

            // 4. Interact: type into the field and click the button, then confirm the DOM changed.
            var typeResponse = await client.PostAsJsonAsync(
                $"/session/{session.Id}/dom/type",
                new TypeRequest { Selector = "#q", Text = "hello", ClearFirst = true });
            Assert.Equal(HttpStatusCode.OK, typeResponse.StatusCode);

            var clickResponse = await client.PostAsJsonAsync(
                $"/session/{session.Id}/dom/click", new ClickRequest { Selector = "#go" });
            Assert.Equal(HttpStatusCode.OK, clickResponse.StatusCode);

            var waitResponse = await client.GetAsync($"/session/{session.Id}/dom/wait?selector=%23out&timeout=5000");
            Assert.Equal(HttpStatusCode.OK, waitResponse.StatusCode);

            var executeResponse = await client.PostAsJsonAsync(
                $"/session/{session.Id}/dom/execute",
                new ExecuteJsRequest { Script = "document.getElementById('out').textContent" });
            Assert.Equal(HttpStatusCode.OK, executeResponse.StatusCode);
            var outText = await executeResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("clicked:hello", outText.GetString());

            // 5. Screenshot the live page and check we got real PNG bytes.
            var shotResponse = await client.GetAsync($"/session/{session.Id}/screenshot");
            Assert.Equal(HttpStatusCode.OK, shotResponse.StatusCode);
            var shot = await shotResponse.Content.ReadFromJsonAsync<ScreenshotResponse>();
            Assert.NotNull(shot);
            Assert.True(shot!.Bytes > 0);
            var png = Convert.FromBase64String(shot.ImageBase64);
            Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47 }, png[..4]);

            // 6. Console messages from the page were captured.
            var console = await client.GetFromJsonAsync<IReadOnlyList<ConsoleLogEntry>>($"/session/{session.Id}/console");
            Assert.Contains(console!, entry => entry.Message.Contains("e2e-ready"));

            // 7. The session is healthy and survives a restart with the same ID and URL.
            var health = await client.GetFromJsonAsync<SessionHealthResponse>($"/session/{session.Id}/health");
            Assert.True(health!.Active);

            var restart = await client.PostAsync($"/session/{session.Id}/restart", content: null);
            Assert.Equal(HttpStatusCode.OK, restart.StatusCode);
            var restarted = await client.GetFromJsonAsync<SessionResponse>($"/session/{session.Id}");
            Assert.Equal(session.Id, restarted!.Id);
            Assert.StartsWith("data:text/html;base64,", restarted.Tabs[0].Url);
        }
        finally
        {
            // 8. Always release Chromium.
            var close = await client.DeleteAsync($"/session/{session.Id}");
            Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        }
    }

    [Fact]
    public async Task Agent_CanBlockResourceTypesAndSeeThemInTheNetworkLog()
    {
        const string imageFixture = """
            <!doctype html>
            <html><head><title>Blocked Image</title></head>
            <body><h1>Blocked Image</h1><img src="https://example.com/never-fetched.png" alt="blocked"></body>
            </html>
            """;
        var dataUrl = "data:text/html;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(imageFixture));

        using var factory = new WebApplicationFactory<Program>();
        using var client = factory.CreateClient();

        var createResponse = await client.PostAsJsonAsync("/session", new SessionOptions
        {
            Headless = true,
            BlockedResourceTypes = ["image"]
        });
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        var session = await createResponse.Content.ReadFromJsonAsync<SessionResponse>();

        try
        {
            var navigate = await client.PostAsJsonAsync(
                $"/session/{session!.Id}/navigate", new NavigateRequest { Url = dataUrl });
            Assert.Equal(HttpStatusCode.OK, navigate.StatusCode);

            var network = await client.GetFromJsonAsync<IReadOnlyList<NetworkEntry>>($"/session/{session.Id}/network");
            Assert.NotNull(network);
            Assert.Contains(network!, entry => entry.ResourceType == "image" && entry.Blocked);
            Assert.DoesNotContain(network!, entry => entry.ResourceType == "document" && entry.Blocked);
        }
        finally
        {
            await client.DeleteAsync($"/session/{session!.Id}");
        }
    }
}
