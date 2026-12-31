# Awesome-list submissions

Submit each as a small focused PR (or an issue if the list only takes suggestions). Keep the entry format identical to the surrounding lines and sort alphabetically where the list is sorted.

## 1. punkpeye/awesome-mcp-servers (section: 🌐 Browser Automation, or 🛠️ Developer Tools)

**Entry (HTML comment style as required by the list):**

```markdown
- [agent-browser](https://github.com/Ash96534/agent-browser) - Self-hosted Chromium control for AI agents: REST API, WebSocket events and MCP tools for navigation, extraction, screenshots, network log and safe clicking. (.NET 10, MIT)
```

**PR title:** Add agent-browser (self-hosted browser control MCP server)

**PR body:**

Adds agent-browser, a local Chromium control service exposing MCP stdio tools alongside a REST API and WebSocket event stream. Single .NET 10 service; Docker/systemd included; MIT.

- MCP tools: `browse_create_session`, `browse_navigate`, `browse_click`, `browse_type`, `browse_get_content`, `browse_wait_for`, `browse_get_network`, extraction tools, safe click.
- Repo: https://github.com/Ash96534/agent-browser

## 2. e2b-dev/awesome-ai-agents (category: Tools / Browser)

```markdown
- [AgentBrowser](https://github.com/Ash96534/agent-browser) - Self-hosted browser control for autonomous agents (REST + WebSocket + MCP), with safety policy, network log and structured extraction.
```

**PR title:** Add AgentBrowser to autonomous agent tooling

## 3. quozd/awesome-dotnet (section: Web / Tools)

```markdown
* [AgentBrowser](https://github.com/Ash96534/agent-browser) - Local Chromium browser-control service for AI agents (REST API, WebSocket events and MCP stdio server) built on PuppeteerSharp.
```

**PR title:** Add AgentBrowser under Tools

## 4. awesome-web-scraping / awesome-browser-automation

```markdown
- [AgentBrowser](https://github.com/Ash96534/agent-browser) - Self-hosted Chromium control service with REST, WebSocket and MCP interfaces; built for AI agents (extraction, screenshots, network log, resource blocking).
```

## 5. Directory listings (no PR needed)

- **Smithery** — https://smithery.ai (submit server URL/command)
- **mcp.so** — https://mcp.so/submit
- **Glama** — https://glama.ai/mcp/servers
- **PulseMCP** — https://www.pulsemcp.com/submit
- **mcpservers.org** — submit form

For each: name `agent-browser`, command `dotnet run --project <path>/src/AgentBrowser.MCP`, description from the repo description, repo URL `https://github.com/Ash96534/agent-browser`.
