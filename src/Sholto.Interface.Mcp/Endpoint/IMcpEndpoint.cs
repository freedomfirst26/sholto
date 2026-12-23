namespace Sholto.Interface.Mcp.Endpoint;

/// <summary>Where the bridge reaches the app. Dispose stops listening.</summary>
public interface IMcpEndpoint : IDisposable
{
    /// <summary>Starts listening. Returns why it is not listening, in a sentence for the DJ, or null when it is.</summary>
    string? Start();
}
