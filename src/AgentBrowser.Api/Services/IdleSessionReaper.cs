using AgentBrowser.Browser.Browser;
using AgentBrowser.Shared.Models;

namespace AgentBrowser.Api.Services;

/// <summary>
/// Closes browser sessions that have not been used for longer than the idle timeout, so abandoned
/// agent runs do not leave Chromium processes behind.
/// </summary>
public sealed class IdleSessionReaper
{
    private const int DefaultIdleTimeoutSeconds = 900;

    private readonly IBrowserManager _browserManager;
    private readonly ILogger<IdleSessionReaper> _logger;

    /// <summary>
    /// Creates a reaper over the browser manager.
    /// </summary>
    public IdleSessionReaper(IBrowserManager browserManager, ILogger<IdleSessionReaper> logger)
    {
        _browserManager = browserManager;
        _logger = logger;
    }

    /// <summary>
    /// Reads <c>AGENTBROWSER_IDLE_TIMEOUT_SECONDS</c> (default 900). Returns <c>null</c> when the reaper is disabled (0).
    /// </summary>
    public static TimeSpan? GetConfiguredTimeout()
    {
        var value = Environment.GetEnvironmentVariable("AGENTBROWSER_IDLE_TIMEOUT_SECONDS");
        if (string.IsNullOrWhiteSpace(value))
        {
            return TimeSpan.FromSeconds(DefaultIdleTimeoutSeconds);
        }

        if (!int.TryParse(value.Trim(), out var seconds) || seconds < 0)
        {
            return TimeSpan.FromSeconds(DefaultIdleTimeoutSeconds);
        }

        return seconds == 0 ? null : TimeSpan.FromSeconds(seconds);
    }

    /// <summary>
    /// Closes every session whose last access is older than <paramref name="idleTimeout"/> and returns how many were closed.
    /// </summary>
    public async Task<int> SweepAsync(TimeSpan idleTimeout, DateTime utcNow, CancellationToken cancellationToken = default)
    {
        var sessions = await _browserManager.GetAllSessionsAsync().ConfigureAwait(false)
            ?? Array.Empty<Session>();
        var closed = 0;

        foreach (var session in sessions)
        {
            if (utcNow - session.LastAccessedAt <= idleTimeout)
            {
                continue;
            }

            if (await _browserManager.CloseSessionAsync(session.Id).ConfigureAwait(false))
            {
                closed++;
                _logger.LogInformation(
                    "Closed idle session {SessionId} (last accessed {LastAccessedAt:o})",
                    session.Id, session.LastAccessedAt);
            }
        }

        return closed;
    }
}

/// <summary>
/// Periodically runs <see cref="IdleSessionReaper"/> in the background.
/// </summary>
public sealed class SessionReaperHostedService : BackgroundService
{
    private static readonly TimeSpan SweepInterval = TimeSpan.FromSeconds(30);

    private readonly IdleSessionReaper _reaper;
    private readonly ILogger<SessionReaperHostedService> _logger;

    /// <summary>
    /// Creates the hosted service.
    /// </summary>
    public SessionReaperHostedService(IdleSessionReaper reaper, ILogger<SessionReaperHostedService> logger)
    {
        _reaper = reaper;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var timeout = IdleSessionReaper.GetConfiguredTimeout();
        if (timeout is null)
        {
            _logger.LogInformation("Session idle reaper is disabled (AGENTBROWSER_IDLE_TIMEOUT_SECONDS=0).");
            return;
        }

        using var timer = new PeriodicTimer(SweepInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                try
                {
                    await _reaper.SweepAsync(timeout.Value, DateTime.UtcNow, stoppingToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Idle session sweep failed");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Host is shutting down.
        }
    }
}
