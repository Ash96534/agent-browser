# Show HN: AgentBrowser – give your AI agent a real browser (REST, WebSocket, MCP)

**Title:** Show HN: AgentBrowser – self-hosted browser control for AI agents (REST, WebSocket, MCP)

---

Hi HN,

I built AgentBrowser because wiring a browser into an agent kept turning into the same ragtag setup: a Node MCP server here, a Puppeteer script there, no standard way to inspect what the page actually loaded, and nothing stopping an agent from clicking "Place order".

AgentBrowser is a local Chromium control service written in C# (.NET 10, PuppeteerSharp) that exposes **one browser controller three ways**: a REST API, a WebSocket event stream, and an MCP stdio server. Whichever your agent framework speaks, the results are the same shapes.

What's in it:

- **Navigation + reading** — navigate, read text/markdown/HTML with `maxChars`/`offset` slicing so long pages don't flood a context window.
- **Interaction** — click/type wait for the element to be visible (`waitTimeoutMs`), execute JS, fill forms by label, list clickable elements.
- **Extraction** — prices (including `data-price` and thousands separators), links, forms, images, metadata, JSON-LD, invoice fields.
- **Observability** — console logs, page errors, and a per-session network request log (URL, method, resource type, status, error, blocked). Optional `blockedResourceTypes` (e.g. block images/fonts) to speed things up.
- **Guardrails** — scheme/host/private-network rules on navigation, confirm-gated `click-safe` that refuses whole-word purchase/payment labels, optional API key, CORS off by default, request size limits.
- **Session ops** — health, restart preserving the URL, and an idle-session reaper so an agent crash doesn't leave Chromium processes behind.

**Quickstart**

```bash
git clone https://github.com/Ash96534/agent-browser.git
cd agent-browser && dotnet run --project src/AgentBrowser.Api   # http://localhost:5000
```

or Docker:

```bash
docker run -d --name agentbrowser -p 8080:8080 ghcr.io/ash96534/agentbrowser:latest
# or build it yourself: docker build -f packaging/Dockerfile -t agentbrowser .
```

MCP client config is in the README (Claude Desktop / Claude Code / OpenCode).

**What's verified:** 65 unit + 32 integration tests, including a no-mocks end-to-end test that drives the public HTTP API against real Chromium and a stdio test that calls the MCP tools for real. CI is green, and I smoke-tested it on Windows, Linux (WSL 2) and Docker.

**Limitations I know about:** single tab per session; no request/response modification; network events are polled (no WS push yet); macOS untested.

The demo GIF and full API/MCP docs are in the README. I'd love feedback on the API shapes and what would make it fit your agent stack. What would it need before you'd use it?

https://github.com/Ash96534/agent-browser
