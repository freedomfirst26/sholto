namespace Sholto.Interface.Mcp;

/// <summary>The running MCP interface: state subscriptions, tool runner and socket. App thread only.</summary>
public interface IMcpAdapter : IDisposable
{
    void Start();
}
