namespace Sholto.Interface.Mcp;

/// <summary>The running MCP interface: state subscriptions, tool runner and socket. App thread only.</summary>
public interface IMcpAdapter : IDisposable
{
    /// <summary>Starts listening. Returns why it is not listening, in a sentence for the DJ, or null when it is.</summary>
    string? Start();
}
