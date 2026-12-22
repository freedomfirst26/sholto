# Sholto.Interface.Mcp

The MCP interface: tool calls arrive on a per-user Unix socket and become Commands; state Events become the replies.
Off unless `"Features": { "Mcp": true }` is in `settings.json`.

- **Depends on:** Data (plus Microsoft.Extensions.Options).
- **Runs on:** The thread pool for the socket and JSON; the UI thread for every tool call.
- **Layer:** [Interface adapters](../../docs/architecture/interface-adapters.md), part of the [architecture overview](../../docs/architecture/README.md).
