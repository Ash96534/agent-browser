# X / Twitter thread

1/ I built AgentBrowser: give your AI agent a real browser — self-hosted, observable, safe.

One Chromium controller, three surfaces: REST API + WebSocket + MCP server.
.NET 10, MIT.

![demo GIF](https://raw.githubusercontent.com/Ash96534/agent-browser/master/docs/demo/demo.gif)

2/ Your agent can:

→ navigate, click/type (waits until visible)
→ read text/markdown/HTML with maxChars/offset slicing
→ extract prices, links, forms, images, metadata, invoice fields
→ screenshot viewport / full page / element

3/ What most browser MCP servers don't give you:

• per-session network log (status, resource type, error, blocked)
• block images/fonts per session to speed up loads
• console + page error capture
• confirm-gated click-safe that refuses "Place order"/"Pay now"
• session health, restart, idle reaper

4/ Install in 60 seconds

```bash
git clone https://github.com/Ash96534/agent-browser.git
cd agent-browser && dotnet run --project src/AgentBrowser.Api
```

or Docker:

```bash
docker build -f packaging/Dockerfile -t agentbrowser .
docker run -d -p 8080:8080 agentbrowser
```

5/ MCP client config (Claude Desktop / Claude Code / OpenCode):

```json
{"mcpServers":{"agentbrowser":{"command":"dotnet","args":["run","--project","C:/path/to/agent-browser/src/AgentBrowser.MCP"]}}}
```

Then ask: "Create a browser session, open https://example.com and read the page."

6/ Verified, not just claimed:

• 65 unit + 32 integration tests
• real-API + real-Chromium E2E (no mocks)
• live MCP stdio test calling the tools
• CI green • smoke-tested on Windows, Linux (WSL 2), Docker

If it saves you a build, a ⭐ helps:
https://github.com/Ash96534/agent-browser
