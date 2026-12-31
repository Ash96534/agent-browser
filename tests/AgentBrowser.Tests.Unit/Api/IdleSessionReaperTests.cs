using AgentBrowser.Api.Services;
using AgentBrowser.Browser.Browser;
using AgentBrowser.Shared.Models;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace AgentBrowser.Tests.Unit.Api;

public class IdleSessionReaperTests
{
    [Fact]
    public async Task SweepAsync_ClosesOnlyIdleSessions()
    {
        var now = new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);
        var manager = new Mock<IBrowserManager>();
        manager.Setup(m => m.GetAllSessionsAsync()).ReturnsAsync(new[]
        {
            new Session { Id = "idle", LastAccessedAt = now.AddMinutes(-20) },
            new Session { Id = "fresh", LastAccessedAt = now.AddMinutes(-1) },
        });
        manager.Setup(m => m.CloseSessionAsync("idle")).ReturnsAsync(true);
        manager.Setup(m => m.CloseSessionAsync("fresh")).ReturnsAsync(true);
        var reaper = new IdleSessionReaper(manager.Object, NullLogger<IdleSessionReaper>.Instance);

        var closed = await reaper.SweepAsync(TimeSpan.FromMinutes(10), now);

        Assert.Equal(1, closed);
        manager.Verify(m => m.CloseSessionAsync("idle"), Times.Once);
        manager.Verify(m => m.CloseSessionAsync("fresh"), Times.Never);
    }

    [Fact]
    public async Task SweepAsync_ReturnsZeroWhenNothingIsIdle()
    {
        var now = new DateTime(2026, 12, 31, 12, 0, 0, DateTimeKind.Utc);
        var manager = new Mock<IBrowserManager>();
        manager.Setup(m => m.GetAllSessionsAsync()).ReturnsAsync(new[]
        {
            new Session { Id = "fresh", LastAccessedAt = now.AddSeconds(-30) },
        });
        var reaper = new IdleSessionReaper(manager.Object, NullLogger<IdleSessionReaper>.Instance);

        Assert.Equal(0, await reaper.SweepAsync(TimeSpan.FromMinutes(10), now));
        manager.Verify(m => m.CloseSessionAsync(It.IsAny<string>()), Times.Never);
    }
}
