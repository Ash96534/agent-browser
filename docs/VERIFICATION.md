# Verification

> This record tracks the checks required before the MVP is considered verified.

## API verification checklist

- [x] Every route in `src/AgentBrowser.Api/Controllers` is covered by an integration test or deliberately verified manually.
- [x] Every documented MCP tool exists in `src/AgentBrowser.MCP/Tools/BrowserTools.cs`.
- [x] Chromium operates end-to-end: navigate, type, click, wait, screenshot, extract.
- [x] Browser tests avoid the public network and use local `data:` URLs.
- [x] `dotnet build AgentBrowser.sln --nologo -warnaserror` succeeds with 0 warnings and 0 errors.
- [x] `dotnet test AgentBrowser.sln --no-build --nologo` passes.

## Latest run

Date: 2026-12-31

- `dotnet restore AgentBrowser.sln --nologo`: passed.
- `dotnet build AgentBrowser.sln --nologo -warnaserror`: 0 warnings, 0 errors.
- `dotnet test AgentBrowser.sln --no-build --nologo`:
  - Unit: 65 passed
  - Integration: 32 passed, including `EndToEnd/AgentBrowserEndToEndTests` (public HTTP API, real Chromium, no mocks: create → navigate → text/metadata/prices/links/forms → content slicing → network log → type + click + JS check → screenshot → console → restart → close; and a second run with `blockedResourceTypes: ["image"]` confirming the blocked request appears in the network log) and `StdioToolCallTests` (real MCP stdio server calling `browse_create_session` → `browse_navigate` → `browse_get_content` (full + slice) → `browse_wait_for` → `browse_get_network` → `browse_execute_js` → `browse_close_session` against real Chromium).
- WSL 2 native Linux (Ubuntu 24.04, kernel 6.18, .NET SDK 10.0.405): clean build; 65 unit and 32 integration tests passed as a non-root user; `linux-x64` publish succeeded and the published API passed health → session → navigate → content (`WSL2 OK`) → delete without Docker. Note: Chromium refuses to start sandboxed as root, so browser tests and sessions must run as a non-root Linux user (or pass `args: ["--no-sandbox"]`).
- Packaging: `docker build -f packaging/Dockerfile` succeeds; container `/health`, session create with `args: ["--no-sandbox"]`, navigate (`data:` URL), `content`, and delete all passed; `packaging/publish.ps1` produces `out/AgentBrowser.Api` for `linux-x64`; systemd unit reviewed statically (not executed on Windows). First Docker build failed until the restore target was changed from the solution to the API project; that fix is in this commit.
- Independent agent check (2026-12-31): a separate QA subagent drove the live API (`http://localhost:5000`) against a real Chromium "Agent Check" fixture and reported **15/15 PASS** (session, navigate, content, metadata, prices incl. `$1,234.50 → 1234.50`, links, forms, type, click, execute JS → `"clicked:hello"`, PNG screenshot, console log, health, restart preserving id/URL, delete).
- Follow-ups from that run: `/navigate` now accepts string `waitUntil` values (`"Load"`, `"DOMContentLoaded"`, ...) instead of only enum integers.
- Update batch verified: content slicing (`maxChars`/`offset`, `totalChars`, `truncated`), network log, blocked resource types, visible-wait click/type, idle reaper unit tests, MCP tools `browse_get_content` / `browse_wait_for` / `browse_get_network`.

## Notes

- Chromium is installed on first use into `.agentbrowser-cache` under the host application's output directory.
- Set `AGENTBROWSER_BROWSER_CACHE` to override the default cache path.
- Optional SQLite operation auditing is disabled by default. Enable with `AGENTBROWSER_PERSISTENCE=true`.
- CORS is denied by default. Set `AGENTBROWSER_CORS_ORIGINS` to allow specific origins.
- API key authentication is disabled by default. Set `AGENTBROWSER_API_KEY` to enable it.
