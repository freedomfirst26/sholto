# Sholto.McpBridge

`sholto-mcp`: the small stdio MCP server Claude Code launches. It relays tool calls to the running Sholto over a per-user
Unix socket (`src/Sholto.Interface.Mcp` listens there). It ships in the release archive. Registering it, or building your own:
[Driving Sholto from Claude Code](../../docs/developers.md#driving-sholto-from-claude-code-mcp).

- **Depends on:** the MCP C# SDK (`ModelContextProtocol.Core`) only; no Sholto project.
- **Runs on:** Its own process, started by Claude Code. `Sholto.Host` must not reference it: a running bridge would hold files in the Host's build folder.
- **Layer:** None: a separate program beside the app. See the [architecture overview](../../docs/architecture/README.md).
