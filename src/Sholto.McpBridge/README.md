# Sholto.McpBridge

`sholto-mcp`: the small stdio MCP server Claude Code launches. It relays tool calls to the running Sholto over a per-user
Unix socket (`src/Sholto.Interface.Mcp` listens there).

- **Depends on:** the MCP C# SDK (`ModelContextProtocol.Core`) only; no Sholto project.
- **Runs as:** its own process. `Sholto.Host` must not reference it.
