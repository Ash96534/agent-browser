# Reddit launch variants

Use one per subreddit; follow each subreddit's self-promotion rules (flair, no link-only posts, be present in comments).

## r/LocalLLaMA

**Title:** I built a self-hosted browser control service for agents — REST + WebSocket + MCP (no cloud, .NET 10)

**Body:**

Running an agent that needs a web browser usually means stitching together a Playwright/Puppeteer script and an MCP server, and then you still can't see what requests the page made or what the console said.

I built **AgentBrowser**: a local Chromium service with three surfaces over the same controller — REST API, WebSocket events, and an MCP stdio server. Point Claude Desktop / Claude Code / OpenCode at it with the MCP config in the README.

Things it does:
- navigate, click/type (waits for the element to be visible), execute JS, fill forms by label
- read text/markdown/HTML, with `maxChars`/`offset` slicing so big pages don't blow your context window
- structured extraction: prices, links, forms, images, metadata, invoice fields
- per-session console, page errors and **network request log**, plus optional `blockedResourceTypes` to drop images/fonts
- safety: scheme/host/private-network rules on navigation, a confirm-gated `click-safe` that refuses "Place order"/"Pay now" labels, optional API key
- idle session reaper + restart/health

Quickstart (needs .NET 10; Chromium downloads on first use):

```bash
git clone https://github.com/Ash96534/agent-browser.git
cd agent-browser && dotnet run --project src/AgentBrowser.Api   # http://localhost:5000
```

Demo GIF + full docs: https://github.com/Ash96534/agent-browser

It's MVP-level (single tab, no request interception/modification yet) but actually tested: unit + integration + real-API/real-Chromium E2E + live MCP stdio, green on Windows and Linux/WSL 2. Happy to answer questions or take feature requests.

## r/AI_Agents

**Title:** I made a self-hosted browser tool for agents that works over MCP and plain REST

**Body:**

A browser tool for your agent that keeps one controller behind three surfaces:

- **MCP stdio** — `browse_create_session`, `browse_navigate`, `browse_click`, `browse_get_content`, `browse_wait_for`, `browse_get_network`, extraction tools…
- **REST** — the same operations (e.g. `POST /session/{id}/dom/click`, `GET /session/{id}/extract/prices`)
- **WebSocket** — console, load-complete and page-error events per session

What makes it different from the browser MCP servers you might have tried:

- content slicing and structured extraction (prices/forms/links/images/metadata) built in
- a network request log and resource-type blocking so you can see failures and speed up page loads
- session health, restart-keeping-URL, and an idle reaper so abandoned agents don't leak Chromium
- safety rules: blocked schemes, optional host allowlist/private-network block, confirm-gated `click-safe`

GitHub: https://github.com/Ash96534/agent-browser (README has the MCP config for Claude Desktop / Claude Code / OpenCode and a 60-second quickstart). Feedback welcome — specifically, what would you want the tool to return for your agent workflows?

## r/dotnet

**Title:** AgentBrowser — a .NET 10 / PuppeteerSharp browser-control service for AI agents (REST + WebSocket + MCP)

**Body:**

Sharing an open-source project I've been building: a local Chromium control service in C# targeting .NET 10, using PuppeteerSharp 19 and the official ModelContextProtocol C# SDK.

- One `BrowserManager` (per-session semaphore, lazy Chromium launch, page event subscriptions) exposed as an ASP.NET Core REST API, a WebSocket event stream, and an MCP stdio server.
- Middleware: correlation IDs, API version header, structured error contracts, API-key auth, CORS allowlist, request-size limit, optional SQLite operation audit log.
- Extras: content slicing, network log + resource blocking, session reaper (`BackgroundService`), health/restart, extraction via page-side JS.
- Tests: 65 unit + 32 integration (xUnit + Moq + WebApplicationFactory), including real-Chromium E2E and a live MCP stdio test. CI on Windows for unit/browser/MCP/smoke steps.
- Packaging: multi-stage Dockerfile, systemd unit, publish script; verified on Windows, Linux (WSL 2) and Docker.

Feedback on the C# architecture/API design especially welcome.

https://github.com/Ash96534/agent-browser

## r/selfhosted

**Title:** AgentBrowser – self-hosted browser control for AI agents (REST API, WebSocket, MCP), single .NET service + Docker

**Body:**

If you self-host agent tooling, AgentBrowser gives your agents a Chromium browser without a cloud service:

- single .NET 10 service (Docker image in the repo, systemd unit included)
- three interfaces: REST, WebSocket events, MCP stdio server
- observability: console logs, page errors, network request log per session
- guardrails: scheme/host/private-network navigation policy, optional API key, CORS off by default, request size limits
- resource blocking per session (e.g. images/fonts) and an idle-session reaper

```bash
docker build -f packaging/Dockerfile -t agentbrowser .
docker run -d --name agentbrowser -p 8080:8080 agentbrowser
```

Note: inside a container create sessions with `"args":["--no-sandbox"]`. First session downloads Chromium (~60s).

Repo: https://github.com/Ash96534/agent-browser — MIT licensed. Would love feedback from anyone running agents on their own box.
