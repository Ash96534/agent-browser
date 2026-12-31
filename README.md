# AgentBrowser

[![build](https://github.com/Ash96534/agent-browser/actions/workflows/ci.yml/badge.svg)](https://github.com/Ash96534/agent-browser/actions/workflows/ci.yml)
[![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![PuppeteerSharp 19.0.0](https://img.shields.io/badge/PuppeteerSharp-19.0.0-2671A9?logo=googlechrome)](https://github.com/hardkoded/puppeteer-sharp)
[![MCP SDK](https://img.shields.io/badge/ModelContextProtocol-2.3.1-blue)](https://github.com/modelcontextprotocol/csharp-sdk)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

**Give your AI agent a real browser — self-hosted, observable, and safe.**

AgentBrowser is a local Chromium control service for autonomous agents. One controller is exposed three ways — a REST API, a WebSocket event stream, and an MCP stdio server — so your agent can navigate, type and click with visibility waits, read text/markdown/HTML (with slicing), extract prices/links/forms/images/metadata, capture screenshots, and watch console output, page errors and network requests.

No cloud and no Node toolchain: one .NET 10 service, Chromium downloaded on first use, and a safety policy that blocks dangerous schemes, unknown hosts and private networks when you ask it to.

![AgentBrowser demo — navigate, type, click, extract prices](docs/demo/demo.gif)

*Recorded by [`docs/demo/record-demo.ps1`](docs/demo/record-demo.ps1) against the real API and real Chromium.*

## Why AgentBrowser?

- **One browser, three surfaces.** REST + WebSocket + MCP share the same controller, so the behavior and result shapes match whichever your agent framework speaks.
- **Built for agent loops.** Visible-wait click/type, content slicing (`maxChars`/`offset`, `totalChars`, `truncated`), structured extraction, session health/restart, and an idle-session reaper so abandoned sessions don't leak Chromium.
- **Observability.** Console logs, page errors, a per-session network log (URL, method, resource type, status, error, blocked), and optional resource-type blocking to speed up loads.
- **Guardrails.** Navigation policy (scheme blocklist, host allowlist, private-network blocking), whole-word purchase-label detection with confirm-gated `click-safe`, optional API key, CORS off by default, request size limits.
- **Verified, not just claimed.** Unit + integration + real-API/real-Chromium E2E + live MCP stdio tests, CI on every `master` push, smoke-tested on Windows, Linux (WSL 2) and Docker.

### How it compares

| | AgentBrowser | Typical browser MCP server |
|---|---|---|
| Surfaces | REST API + WebSocket + MCP | MCP only |
| Deployment | one .NET service; Docker, systemd, PowerShell publish | Node or Python runtime |
| Safety policy | scheme/host/private-network rules, confirm-gated click | varies / none |
| Extraction | prices, links, forms, images, metadata, invoice JSON-LD | usually page text only |
| Network visibility | per-session request log + resource blocking | usually unavailable |
| Session ops | health, restart, idle reaper | usually one long-lived browser |

Feature sets change — compare before choosing. Not here yet: multi-tab, request/response modification, WebSocket push of network events.

## Install in 60 seconds

**Docker** (published image, or build it yourself)

```bash
docker run -d --name agentbrowser -p 8080:8080 ghcr.io/ash96534/agentbrowser:latest
curl -s http://localhost:8080/health

# or from source:
docker build -f packaging/Dockerfile -t agentbrowser .
docker run -d --name agentbrowser -p 8080:8080 agentbrowser
```

**.NET** (requires the .NET 10 SDK; Chromium downloads on first use)

```bash
git clone https://github.com/Ash96534/agent-browser.git
cd agent-browser && dotnet run --project src/AgentBrowser.Api   # http://localhost:5000
```

**MCP client** (Claude Desktop, Claude Code, OpenCode — see [MCP client configuration](#mcp-client-configuration))

```json
{"mcpServers":{"agentbrowser":{"command":"dotnet","args":["run","--project","C:/path/to/agent-browser/src/AgentBrowser.MCP"]}}}
```

Then ask your agent: *"Create a browser session, open https://example.com and read the page."*

⭐ **If AgentBrowser saves you a build, a star helps others find it.**

## Table of contents

- [Why AgentBrowser?](#why-agentbrowser)
- [Install in 60 seconds](#install-in-60-seconds)
- [Features](#features)
- [Requirements](#requirements)
- [Quick start (60 seconds)](#quick-start-60-seconds)
- [Configuration](#configuration)
- [HTTP API](#http-api)
  - [Session management](#session-management)
  - [Navigation](#navigation)
  - [DOM and JavaScript](#dom-and-javascript)
  - [Advanced DOM](#advanced-dom)
  - [Screenshots](#screenshots)
  - [Extraction](#extraction)
  - [Browser telemetry and health](#browser-telemetry-and-health)
  - [Meta](#meta)
- [WebSocket events](#websocket-events)
- [MCP tools](#mcp-tools)
- [Safety policy](#safety-policy)
- [Authentication](#authentication)
- [Packaging](#packaging)
- [Security](#security)
- [Troubleshooting](#troubleshooting)
- [Contributing](#contributing)
- [License](#license)

## Features

### Browser control
- Create, list, get, and close browser sessions
- One Chromium browser per session, one active page per session
- Session health check and restart for crashed or closed browsers
- Navigation to absolute URLs with configurable wait states (`Load`, `DOMContentLoaded`, `NetworkIdle0`, `NetworkIdle2`)
- Rendered HTML and visible body text retrieval
- Content output in `text`, `html`, or `markdown` formats
- `maxChars`/`offset` content slicing (`totalChars`, `truncated`) for long pages
- Idle sessions are closed automatically (`AGENTBROWSER_IDLE_TIMEOUT_SECONDS`, default 900, `0` disables)
- Chromium processes are released when the host shuts down

### DOM interaction
- Click elements by CSS selector with configurable button, delay, click count, and visibility wait (`waitTimeoutMs`, default 30000)
- Type text into elements with optional clear-first, keystroke delay, and the same visibility wait
- Execute arbitrary JavaScript expressions and return typed results
- Wait for a selector with configurable timeout
- Fill form fields by visible label text
- List visible, actionable elements with tag, type, role, text, selector, and URL

### Screenshots
- Viewport, full-page, and element screenshots
- PNG, JPEG, and WebP formats
- Quality control for lossy formats
- Optional `maxBytes` guard to prevent oversized captures

### Hidden-data extraction
- Metadata: `<title>`, `<meta description>`, `<link rel="canonical">`, Open Graph tags, Twitter Card tags, JSON-LD, `<meta>` tags
- Prices: `data-price`, `itemprop="price"`, and visible currency patterns
- Images: src, alt, title, natural dimensions, captions, parent context
- Forms: action, method, fields, labels, placeholders, required attributes
- Links: absolute href, text, title, rel, target, same-origin filtering
- Invoice schema: vendor, invoice number, issue/due dates, total, currency, source (from JSON-LD)

### Browser telemetry
- Console log messages per session
- Page error messages per session
- Network request log per session (URL, method, resource type, status, error, blocked)
- Optional resource-type blocking per session via `blockedResourceTypes`
- Session health: active, browser-closed, page-closed
- Diagnostics endpoint: uptime, active sessions, Chromium availability

### MCP server
- stdio transport using the official `ModelContextProtocol` C# SDK
- Tools for session lifecycle, navigation, DOM interaction, screenshots, extraction, telemetry (including network log), health, and restart
- `browse_get_content` (text/markdown/html with optional slicing), `browse_wait_for`, `browse_get_network`, and element screenshots by selector
- Logs go to stderr; stdout contains only MCP protocol frames

### Safety and security
- API key authentication (optional, via `AGENTBROWSER_API_KEY`)
- CORS allowlist (denied by default)
- Request size limits (default 1 MB)
- Blocked URL schemes (`file`, `chrome`, `about` by default)
- Optional private-network blocking
- Correlation IDs on every response

## Requirements

- .NET 10 SDK (10.0.301 or later); the published binary needs the .NET 10 ASP.NET Core runtime
- Chromium, downloaded automatically on first use by PuppeteerSharp
- Windows and Linux are verified (Linux natively in WSL 2 and via the Docker image); macOS is untested
- Sufficient disk space and system dependencies for Chromium

## Quick start (60 seconds)

Clone, build and start the API — no configuration required:

```bash
git clone https://github.com/Ash96534/agent-browser.git
cd agent-browser

dotnet build AgentBrowser.sln --nologo -warnaserror
dotnet run --project src/AgentBrowser.Api
```

The API listens on `http://localhost:5000` by default (change it with `ASPNETCORE_URLS`).

Health check, in a second terminal:

```bash
curl http://localhost:5000/health
```

Create a session, navigate, and extract prices in one flow:

```bash
# Create a session
SESSION=$(curl -s -X POST http://localhost:5000/session \
  -H "Content-Type: application/json" \
  -d '{"headless":true}' | python3 -c "import sys,json; print(json.load(sys.stdin)['id'])")

# Navigate
curl -s -X POST http://localhost:5000/session/$SESSION/navigate \
  -H "Content-Type: application/json" \
  -d '{"url":"https://example.com"}'

# Extract prices
curl -s http://localhost:5000/session/$SESSION/extract/prices

# Close the session
curl -s -X DELETE http://localhost:5000/session/$SESSION
```

Run the MCP server:

```bash
dotnet run --project src/AgentBrowser.MCP
```

MCP communicates over stdio. Logs go to stderr; stdout contains only JSON-RPC protocol frames.

### MCP client configuration

Add the server to your client's `mcpServers` block (use an absolute project path):

```json
{
  "mcpServers": {
    "agentbrowser": {
      "command": "dotnet",
      "args": ["run", "--project", "C:/path/to/agent-browser/src/AgentBrowser.MCP"]
    }
  }
}
```

Where the block goes:

- **Claude Desktop** — `%APPDATA%\Claude\claude_desktop_config.json` (Windows) or `~/Library/Application Support/Claude/claude_desktop_config.json` (macOS)
- **Claude Code / OpenCode** — `.mcp.json` at the project root, or `~/.config/opencode/mcp.json`

Restart the client, then ask it to call `browse_create_session`, `browse_navigate` and `browse_get_content`. The server keeps one Chromium process per session; call `browse_close_session` (or `browse_close_all_sessions`) when done.

## Configuration

All configuration is via environment variables. None are required for local development.

| Variable | Description | Default |
|----------|-------------|---------|
| `AGENTBROWSER_API_KEY` | Enable API-key authentication. Require `X-Api-Key` or `Authorization: Bearer` on every request. | unset |
| `AGENTBROWSER_ALLOWED_HOSTS` | Comma-separated host allowlist for navigation. `*` allows all hosts. | unset (no restriction) |
| `AGENTBROWSER_BLOCKED_SCHEMES` | Comma-separated scheme blocklist. | `file,chrome,about` |
| `AGENTBROWSER_BLOCK_PRIVATE_NETWORKS` | `true` to block private IP addresses and `localhost`. | unset |
| `AGENTBROWSER_CORS_ORIGINS` | Comma-separated CORS origins. CORS is disabled by default. | unset |
| `AGENTBROWSER_MAX_REQUEST_BYTES` | Maximum HTTP request body size in bytes. | `1000000` |
| `AGENTBROWSER_PERSISTENCE` | Set `true` to enable SQLite operation audit log. | unset |
| `AGENTBROWSER_SQLITE_PATH` | Override the SQLite operation database path. | `<output dir>/agentbrowser-operations.db` |
| `AGENTBROWSER_BROWSER_CACHE` | Override the Chromium cache path. | `<output dir>/.agentbrowser-cache` |
| `AGENTBROWSER_IDLE_TIMEOUT_SECONDS` | Close sessions unused for this many seconds (`0` disables the idle reaper). | `900` |
| `ASPNETCORE_URLS` | Address the API listens on (standard ASP.NET Core setting). `dotnet run` uses the launch profile's `http://localhost:5000`. | `http://localhost:5000` |

Read [SECURITY.md](SECURITY.md) for the full threat model.

## HTTP API

### Session management

| Method | Route | Description |
|--------|-------|-------------|
| `POST` | `/session` | Create a new browser session. Body accepts `headless`, `viewport`, `userAgent`, `args`, and `blockedResourceTypes` (e.g. `["image","font"]`) |
| `GET` | `/session` | List all active sessions |
| `GET` | `/session/{id}` | Get session state |
| `DELETE` | `/session/{id}` | Close a session |

### Navigation

| Method | Route | Description |
|--------|-------|-------------|
| `POST` | `/session/{sessionId}/navigate` | Navigate to an absolute URL |
| `GET` | `/session/{sessionId}/html?maxChars=...&offset=...` | Get rendered HTML |
| `GET` | `/session/{sessionId}/content?format=text\|html\|markdown&maxChars=...&offset=...` | Get page content |

Responses contain the payload in `content` with `format`, `totalChars` (length before slicing) and `truncated` (`true` while more characters follow). `maxChars` caps how many characters are returned and `offset` skips from the start; both are optional.

### DOM and JavaScript

| Method | Route | Description |
|--------|-------|-------------|
| `POST` | `/session/{sessionId}/dom/click` | Click an element by CSS selector (waits for it to be visible) |
| `POST` | `/session/{sessionId}/dom/type` | Type text into an element (waits for it to be visible) |
| `POST` | `/session/{sessionId}/dom/execute` | Execute JavaScript |
| `GET` | `/session/{sessionId}/dom/wait?selector=...&timeout=...` | Wait for a selector |
| `POST` | `/session/{sessionId}/dom/fill` | Fill fields by visible label text |

### Advanced DOM

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `/session/{sessionId}/clickable-elements` | List visible, actionable elements |
| `POST` | `/session/{sessionId}/click-safe` | Click an element only with explicit `confirm`; purchase/payment labels are refused |

### Screenshots

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `/session/{sessionId}/screenshot` | Capture a screenshot (PNG, JPEG, WebP) |
| `GET` | `/session/{sessionId}/screenshot/base64` | Capture a screenshot as base64 |

Screenshot query parameters: `type` (`viewport`, `fullpage`, `element`), `selector` (for element), `fullPage`, `format` (`png`, `jpeg`, `jpg`, `webp`), `quality` (0–100), `maxBytes`.

### Extraction

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `/session/{sessionId}/extract/metadata` | Metadata (title, description, canonical, Open Graph, Twitter, JSON-LD, meta tags) |
| `GET` | `/session/{sessionId}/extract/prices?max=...` | Prices from `data-price`, `itemprop`, and currency patterns |
| `GET` | `/session/{sessionId}/extract/images?max=...` | Images with alt, title, dimensions, captions, parent context |
| `GET` | `/session/{sessionId}/extract/forms?max=...` | Forms with action, method, fields, labels |
| `GET` | `/session/{sessionId}/extract/links?max=...&sameOrigin=true` | Links with absolute href, text, title, rel, target |
| `GET` | `/session/{sessionId}/extract/invoice` | Invoice fields from JSON-LD |

### Browser telemetry and health

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `/session/{sessionId}/console` | Recent console log messages |
| `GET` | `/session/{sessionId}/errors` | Recent page error messages |
| `GET` | `/session/{sessionId}/network` | Recent network requests: URL, method, resource type, status, error, blocked |
| `GET` | `/session/{sessionId}/health` | Session health: active, browser-closed, page-closed |
| `POST` | `/session/{sessionId}/restart` | Recycle the browser and page, preserving session ID |

### Meta

| Method | Route | Description |
|--------|-------|-------------|
| `GET` | `/health` | Service health |
| `GET` | `/capabilities` | API version, feature manifest, endpoint list |
| `GET` | `/diagnostics` | Uptime, active sessions, Chromium status |
| `GET` | `/docs` | Lightweight HTML API overview |

## WebSocket events

Endpoint: `/ws/session/{sessionId}`

| Event type | Description |
|------------|-------------|
| `console` | Console log message from the page |
| `load-complete` | Page load completed |
| `error` | Page error |

DOM mutation and network events are not pushed over the WebSocket; use `GET /session/{sessionId}/network` to poll the network log.

## MCP tools

The MCP server uses stdio and the standard `initialize`, `tools/list`, and `tools/call` handshake. Logs go to stderr; stdout contains only protocol frames.

| Tool | Description |
|------|-------------|
| `browse_create_session` | Create a new browser session |
| `browse_close_session` | Close a browser session |
| `browse_close_all_sessions` | Close every active session |
| `browse_list_sessions` | List active sessions |
| `browse_healthcheck` | Service diagnostics |
| `browse_get_session_health` | Session health state |
| `browse_restart_session` | Recycle a session's browser |
| `browse_navigate` | Navigate to a URL |
| `browse_click` | Click an element |
| `browse_type` | Type text into an element |
| `browse_get_html` | Get rendered HTML |
| `browse_get_content` | Get text, markdown or html content (optional `maxChars`/`offset`) |
| `browse_wait_for` | Wait for a CSS selector to appear |
| `browse_get_network` | Recent network requests for a session |
| `browse_get_screenshot` | Capture a viewport, full-page or element (`selector`) screenshot |
| `browse_execute_js` | Execute JavaScript |
| `browse_get_metadata` | Extract metadata |
| `browse_get_prices` | Extract prices |
| `browse_get_images` | Extract images |
| `browse_get_forms` | Extract forms |
| `browse_get_links` | Extract links |
| `browse_get_invoice` | Extract invoice fields |
| `browse_get_console_logs` | Get console logs |
| `browse_get_page_errors` | Get page errors |
| `browse_clickable_elements` | List clickable elements |
| `browse_fill_by_label` | Fill fields by label |
| `browse_visual_diff` | Compare current screenshot to previous |
| `browse_click_safe` | Confirm-gated click; payment/purchase labels blocked |

## Safety policy

Navigation URLs are validated before the browser loads them:

- Must be absolute URLs.
- `data:` URLs are allowed for local testing.
- `file:`, `chrome:`, and `about:` schemes are blocked by default.
- Optional host allowlist via `AGENTBROWSER_ALLOWED_HOSTS`.
- Optional private-network blocking via `AGENTBROWSER_BLOCK_PRIVATE_NETWORKS`.

Invalid or blocked navigation returns `400 Bad Request` with an error kind of `NavigationFailure`.

## Authentication

Set `AGENTBROWSER_API_KEY` to enable authentication. Provide the key via the `X-Api-Key` header or an `Authorization: Bearer <key>` header. Without a key configured, no authentication is required.

## Packaging

See:

- [packaging/Dockerfile](packaging/Dockerfile) — container image
- [packaging/agentbrowser.service](packaging/agentbrowser.service) — systemd unit
- [packaging/publish.ps1](packaging/publish.ps1) — .NET publish script

### Docker

```bash
docker build -f packaging/Dockerfile -t agentbrowser .
docker run -d --name agentbrowser -p 8080:8080 agentbrowser
curl http://localhost:8080/health
```

The container listens on port 8080. Chromium is downloaded on the first session (needs outbound network, ~60 s) into `/app/.agentbrowser-cache`; mount a volume there to keep it across restarts. Inside a container Chromium's sandbox usually cannot start, so create sessions with `--no-sandbox`:

```bash
curl -s -X POST http://localhost:8080/session \
  -H "Content-Type: application/json" \
  -d '{"headless":true,"args":["--no-sandbox"]}'
```

### systemd

1. Run `powershell -File packaging/publish.ps1` (or `pwsh -File ...`) to produce `out/AgentBrowser.Api` for `linux-x64`.
2. Copy that folder to `/opt/agentbrowser` and install the .NET 10 ASP.NET Core runtime on the host.
3. Create an `agentbrowser` user, edit `AGENTBROWSER_API_KEY` in `packaging/agentbrowser.service`, copy the unit to `/etc/systemd/system/`, then `systemctl enable --now agentbrowser`.

A PowerShell helper is included at [scripts/agentbrowser.ps1](scripts/agentbrowser.ps1):

```powershell
pwsh ./scripts/agentbrowser.ps1 -Command session-create
```

## Security

AgentBrowser is a local browser-control service. It is not a public-facing service and must not be exposed to the internet without careful consideration.

Read [SECURITY.md](SECURITY.md) for the full threat model, configuration guidance, and safety restrictions.

## Troubleshooting

| Problem | Likely cause | Fix |
|---------|--------------|-----|
| `503 BrowserLaunchException` | Chromium not found or cannot launch | Verify `AGENTBROWSER_BROWSER_CACHE` and system dependencies; delete the cache and retry |
| `401 Unauthorized` | API key required | Set `AGENTBROWSER_API_KEY` and provide it on requests |
| `400 NavigationFailure` | Blocked scheme or host | Check URL scheme and `AGENTBROWSER_ALLOWED_HOSTS` |
| `413 Request entity too large` | Request body exceeds limit | Reduce payload or raise `AGENTBROWSER_MAX_REQUEST_BYTES` |
| Session missing | Session closed, expired, or reaped after `AGENTBROWSER_IDLE_TIMEOUT_SECONDS` | Create a new session |
| Element click/type timeout | Element never became visible | Confirm the selector, or lower/raise `waitTimeoutMs` |

Browser tests use local `data:` URLs and do not access the public network. They require a downloaded Chromium binary.

## Contributing

Build and test before contributing:

```bash
dotnet build AgentBrowser.sln --nologo -warnaserror
dotnet test AgentBrowser.sln --no-build --nologo
```

Browser tests require Chromium and run against local `data:` URLs only.

See [CONTRIBUTING.md](CONTRIBUTING.md) for the contribution guide, code style, and verification checklist.

## License

This project is licensed under the [MIT License](LICENSE).
