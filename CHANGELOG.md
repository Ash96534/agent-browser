# Changelog

## Unreleased — working MVP

### Added

- Single-page Chromium sessions for AI agents.
- REST endpoints for sessions, navigation, HTML/content, DOM operations, JavaScript, screenshots, and hidden-data extraction.
- MCP stdio server using the official C# SDK.
- Browser events: console, load-complete, page-error.
- `/diagnostics` and `/capabilities` for runtime health and API feature manifests.
- Correlation IDs and API version headers.
- Optional API-key authentication and CORS allow-list.
- Request size limits.
- Exact error contracts: `ErrorKind`, `TraceId`, `Retryable`.
- SQLite operation audit log, opt-in via `AGENTBROWSER_PERSISTENCE=true`.
- Optional `AGENTBROWSER_ALLOWED_HOSTS`, `AGENTBROWSER_BLOCK_PRIVATE_NETWORKS`, and `AGENTBROWSER_BLOCKED_SCHEMES`.
- Markdown content retrieval and link/image/form/price limits.
- Clickable element discovery, label-based form fill, confirm-gated safe clicks, and invoice extraction.
- Screenshot maximum-byte enforcement and image metadata in the response.
- Browser smoke tests using local `data:` URLs.
- End-to-end test driving the public HTTP API against a real Chromium session (no mocks).

### Fixed

- `POST /session` and MCP `browse_create_session` now flow their cancellation token to Chromium launch.
- Session restart reuses the original `headless`/`args` launch settings and re-applies the private-network navigation policy.
- The session's reported `userAgent` now matches the user agent actually set on the page.
- Private-network blocking now catches trailing-dot hostnames (`localhost.`) and IPv4-mapped IPv6 (`::ffff:127.0.0.1`); `data:` respects `AGENTBROWSER_BLOCKED_SCHEMES` when explicitly listed.
- `sameOrigin` link filtering compares scheme, host and port.
- WebSocket event sends are serialized per connection, so concurrent browser events are not lost or rejected; a replaced connection no longer removes its successor.
- `/capabilities` reports the real persistence state instead of always `true`.
- `click-safe` uses whole-word matching for purchase labels ("Reorder" is allowed; "Pay now" and "Place order" are blocked).
- `dotnet run` listens on the documented port 5000 again (launch profile previously forced 5031).
- Price extraction parses thousands separators correctly (`$1,234.50` was returned as `1.23`).
- Form extraction reports `type: "text"` for `<input>` elements without a type attribute.
- `waitUntil` on `/navigate` accepts the documented string names (`"Load"`, `"DOMContentLoaded"`, `"NetworkIdle0"`, `"NetworkIdle2"`) instead of only enum integers.

### Supported

- Windows, .NET 10, PuppeteerSharp 19.0.0.

### Not supported

- Multi-tab sessions.
- Network interception, request modification, mocking, or blocking.
- DOM mutation events.
- Persistent sessions across process restarts.
- Multi-instance coordination.
- Production Docker deployment or service management.
