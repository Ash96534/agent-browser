# v0.1.0 — initial public release

**Give your AI agent a real browser — self-hosted, observable, and safe.**

First public release of AgentBrowser: a local Chromium control service for autonomous agents, exposed over REST, WebSocket and MCP.

## Highlights

- **Navigation & reading** — navigate with wait states; read text / markdown / html with `maxChars`/`offset` slicing (`totalChars`, `truncated`).
- **Interaction** — click/type with visibility waits (`waitTimeoutMs`), execute JS, wait for selectors, fill by label, clickable-element listing, confirm-gated safe click.
- **Screenshots** — viewport, full page, element; png/jpeg/webp; quality and `maxBytes` guard.
- **Extraction** — metadata (OG/Twitter/JSON-LD), prices (incl. thousands separators), links, forms, images, invoice fields.
- **Telemetry** — console logs, page errors, per-session network request log, and per-session `blockedResourceTypes`.
- **Session ops** — health, restart preserving URL, and an idle-session reaper (`AGENTBROWSER_IDLE_TIMEOUT_SECONDS`).
- **Guardrails** — scheme/host/private-network navigation policy, optional API key, CORS off by default, request size limits, optional SQLite audit log.
- **MCP tools** — session lifecycle, navigation, content (`browse_get_content`), waiting (`browse_wait_for`), network (`browse_get_network`), extraction, screenshots by selector, telemetry and restart.
- **Packaging** — multi-stage Dockerfile, systemd unit, `publish.ps1`; smoke-tested on Windows, Linux (WSL 2) and Docker. Published image: `ghcr.io/ash96534/agentbrowser:latest`.

## Verified

- 65 unit + 32 integration tests (xUnit), including a real-API/real-Chromium E2E test and a live MCP stdio tool test.
- CI green on Windows.
- Docker image build + container smoke test passes.

## Requirements

- .NET 10 SDK (or the .NET 10 ASP.NET Core runtime for published binaries)
- Chromium is downloaded automatically on first use

## Quickstart

```bash
git clone https://github.com/Ash96534/agent-browser.git
cd agent-browser && dotnet run --project src/AgentBrowser.Api   # http://localhost:5000
```

```bash
docker run -d --name agentbrowser -p 8080:8080 ghcr.io/ash96534/agentbrowser:latest
# or from source:
docker build -f packaging/Dockerfile -t agentbrowser .
docker run -d --name agentbrowser -p 8080:8080 agentbrowser
```

MCP client configuration and the full API/MCP reference are in the [README](https://github.com/Ash96534/agent-browser#readme).

## Known limitations

- Single tab per session.
- No request/response modification (resource-type blocking + request logging only).
- Network events are polled via the network log, not pushed over WebSocket.
- macOS is untested.
