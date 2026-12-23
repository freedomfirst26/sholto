using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace Sholto.McpBridge.Serving;

/// <summary>Builds the MCP server that Claude Code talks to.</summary>
public interface IBridgeServerFactory
{
    McpServer Create(ITransport transport);
}
