namespace Sholto.Interface.Mcp.Endpoint;

/// <summary>Where the bridge reaches the app. Dispose stops listening.</summary>
public interface IMcpEndpoint : IDisposable
{
    void Start();
}
