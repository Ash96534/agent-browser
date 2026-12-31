using AgentBrowser.Browser.Browser;
using AgentBrowser.Core.Extraction;
using AgentBrowser.Shared.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AgentBrowser.Tests.Unit.Core;

public class ExtractionServiceTests
{
    [Fact]
    public async Task ExtractLinksAsync_SameOrigin_ComparesSchemeHostAndPort()
    {
        var manager = new Mock<IBrowserManager>();
        manager.Setup(m => m.EvaluateJsonFunctionAsync(
                "session-1", It.IsAny<string>(), null, It.IsAny<CancellationToken>()))
            .ReturnsAsync("""
                [
                  {"href":"https://example.com/a","text":"A"},
                  {"href":"http://example.com/b","text":"B"},
                  {"href":"https://example.com:8443/c","text":"C"},
                  {"href":"https://other.example/d","text":"D"}
                ]
                """);
        manager.Setup(m => m.GetSessionAsync("session-1"))
            .ReturnsAsync(new Session
            {
                Id = "session-1",
                Tabs = [new Tab { Id = "tab-1", Url = "https://example.com/page" }]
            });

        var service = new ExtractionService(manager.Object, NullLogger<ExtractionService>.Instance);

        var links = await service.ExtractLinksAsync("session-1", sameOrigin: true);

        var link = Assert.Single(links);
        Assert.Equal("https://example.com/a", link.Href);
    }
}
