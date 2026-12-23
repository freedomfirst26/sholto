using ModelContextProtocol.Protocol;

namespace Sholto.McpBridge.Relay;

/// <summary>Turns MCP tool requests into requests to the app, and the app's replies into MCP results.</summary>
public interface IToolRelay
{
    Task<ListToolsResult> ListAsync(CancellationToken cancel);

    Task<CallToolResult> CallAsync(string name, string argumentsJson, CancellationToken cancel);
}
