using Sholto.Interface.Mcp;

namespace Sholto.Host.Configuration;

/// <summary>Builds the MCP adapter's options.</summary>
public interface IMcpOptionsFactory
{
    McpOptions Create();
}
