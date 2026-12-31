using AgentBrowser.Browser.Browser;
using AgentBrowser.Shared.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PuppeteerSharp;

namespace AgentBrowser.Tests.Unit.Browser;

public class BrowserManagerAdvancedTests
{
    [Fact]
    public async Task RestartSessionAsync_ReusesOriginalHeadlessAndArgs()
    {
        var (manager, _, launches) = CreateManager(capturingLaunches: true);
        await using var _ = manager;

        var session = await manager.CreateSessionAsync(new SessionOptions
        {
            Headless = false,
            Args = ["--lang=en"]
        });

        Assert.True(await manager.RestartSessionAsync(session.Id));

        Assert.Equal(2, launches.Count);
        Assert.False(launches[0].Headless);
        Assert.False(launches[1].Headless);
        Assert.Equal(new[] { "--lang=en" }, launches[1].Args);
    }

    [Theory]
    [InlineData("reorder items")]
    [InlineData("border colour")]
    public async Task ClickSafeAsync_AllowsUnrelatedLabelsThatContainADangerousWordAsSubstring(string label)
    {
        var (manager, page) = CreateManagerWithElementText(label);
        await using var _ = manager;
        page.Setup(p => p.ClickAsync(It.IsAny<string>(), It.IsAny<PuppeteerSharp.Input.ClickOptions>()))
            .Returns(Task.CompletedTask);
        var session = await manager.CreateSessionAsync(new SessionOptions());

        var clicked = await manager.ClickSafeAsync(session.Id, ".btn", confirm: true);

        Assert.True(clicked);
        page.Verify(p => p.ClickAsync(".btn", It.IsAny<PuppeteerSharp.Input.ClickOptions>()), Times.Once);
    }

    [Theory]
    [InlineData("Pay now")]
    [InlineData("Place order")]
    public async Task ClickSafeAsync_BlocksWholeWordPurchaseLabels(string label)
    {
        var (manager, _) = CreateManagerWithElementText(label);
        await using var __ = manager;
        var session = await manager.CreateSessionAsync(new SessionOptions());

        await Assert.ThrowsAsync<ArgumentException>(
            () => manager.ClickSafeAsync(session.Id, ".btn", confirm: true));
    }

    private static (BrowserManager Manager, Mock<IPage> Page) CreateManagerWithElementText(string text)
    {
        var element = new Mock<IElementHandle>();
        element.Setup(e => e.EvaluateFunctionAsync<string>(It.IsAny<string>(), It.IsAny<object[]>()))
            .ReturnsAsync(text);

        var page = new Mock<IPage>();
        page.Setup(p => p.SetViewportAsync(It.IsAny<ViewPortOptions>())).Returns(Task.CompletedTask);
        page.Setup(p => p.SetUserAgentAsync(It.IsAny<string>(), It.IsAny<UserAgentMetadata>()))
            .Returns(Task.CompletedTask);
        page.Setup(p => p.QuerySelectorAsync(".btn")).ReturnsAsync(element.Object);
        page.Setup(p => p.WaitForSelectorAsync(It.IsAny<string>(), It.IsAny<WaitForSelectorOptions>()))
            .ReturnsAsync(element.Object);

        var browser = new Mock<IBrowser>();
        browser.Setup(b => b.NewPageAsync()).ReturnsAsync(page.Object);
        browser.Setup(b => b.CloseAsync()).Returns(Task.CompletedTask);

        var engine = new Mock<IBrowserEngine>();
        engine.Setup(e => e.LaunchAsync(It.IsAny<LaunchOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(browser.Object);

        var manager = new BrowserManager(engine.Object, NullBrowserEventSink.Instance,
            NullLogger<BrowserManager>.Instance);
        return (manager, page);
    }

    private static (BrowserManager Manager, Mock<IPage> Page, List<LaunchOptions> Launches) CreateManager(bool capturingLaunches)
    {
        var page = new Mock<IPage>();
        page.Setup(p => p.SetViewportAsync(It.IsAny<ViewPortOptions>())).Returns(Task.CompletedTask);
        page.Setup(p => p.SetUserAgentAsync(It.IsAny<string>(), It.IsAny<UserAgentMetadata>()))
            .Returns(Task.CompletedTask);
        page.SetupGet(p => p.Url).Returns("about:blank");

        var browser = new Mock<IBrowser>();
        browser.Setup(b => b.NewPageAsync()).ReturnsAsync(page.Object);
        browser.Setup(b => b.CloseAsync()).Returns(Task.CompletedTask);
        browser.SetupGet(b => b.IsClosed).Returns(false);

        var launches = new List<LaunchOptions>();
        var engine = new Mock<IBrowserEngine>();
        engine.Setup(e => e.LaunchAsync(It.IsAny<LaunchOptions>(), It.IsAny<CancellationToken>()))
            .Callback<LaunchOptions, CancellationToken>((options, _) =>
            {
                if (capturingLaunches) launches.Add(options);
            })
            .ReturnsAsync(browser.Object);

        var manager = new BrowserManager(engine.Object, NullBrowserEventSink.Instance,
            NullLogger<BrowserManager>.Instance);
        return (manager, page, launches);
    }
}
