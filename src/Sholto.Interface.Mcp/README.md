# Sholto.Interface.Mcp

The MCP interface: tool calls arrive on a per-user Unix socket and become Commands and Queries; state Events become the replies.
Off unless `"Features": { "Mcp": true }` is in `settings.json`. Setup and the tool list: [Driving Sholto from Claude Code](../../docs/developers.md#driving-sholto-from-claude-code-mcp).

- **Depends on:** Data (plus Microsoft.Extensions.Options).
- **Runs on:** The thread pool for the socket and JSON; the UI thread for every tool call.
- **Layer:** [Interface adapters](../../docs/architecture/interface-adapters.md), part of the [architecture overview](../../docs/architecture/README.md).
