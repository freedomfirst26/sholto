using Microsoft.Extensions.Options;
using Sholto.Data.Logging;
using Sholto.Interface.Mcp.Dispatch;
using Sholto.Interface.Mcp.Tooling;
using Sholto.Interface.Mcp.Wire;

namespace Sholto.Interface.Mcp.Endpoint;

/// <summary>Listens on the per-user Unix socket. Skeleton: it opens nothing.</summary>
public sealed class SocketEndpoint(IToolCatalog catalog, IToolRunner runner, IWireCodec codec,
    IOptions<McpOptions> options, ILog log) : IMcpEndpoint
{
    private readonly IToolCatalog _catalog = catalog;
    private readonly IToolRunner _runner = runner;
    private readonly IWireCodec _codec = codec;
    private readonly McpOptions _options = options.Value;
    private readonly ILog _log = log;

    public void Start()
    {
    }

    public void Dispose()
    {
    }
}
