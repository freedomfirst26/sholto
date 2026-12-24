using Sholto.Interface.Mcp.Endpoint;

namespace Sholto.Interface.Mcp.Tests.SetListTools;

/// <summary>An endpoint that opens nothing.</summary>
internal sealed class SilentEndpoint : IMcpEndpoint
{
    public string? Start() => null;

    public void Dispose()
    {
    }
}
