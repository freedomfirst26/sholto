using Sholto.Interface.Mcp.Dispatch;
using Sholto.Interface.Mcp.Endpoint;
using Sholto.Interface.Mcp.Snapshot;

namespace Sholto.Interface.Mcp;

/// <summary>Starts the adapter's parts so that the socket opens last, when state and runner are ready, and stops them in
/// the reverse order.</summary>
public sealed class McpAdapter(IAppSnapshotFeed feed, IToolRunner runner, IMcpEndpoint endpoint) : IMcpAdapter
{
    private readonly IAppSnapshotFeed _feed = feed;
    private readonly IToolRunner _runner = runner;
    private readonly IMcpEndpoint _endpoint = endpoint;

    public string? Start()
    {
        _feed.Start();
        _runner.Start();
        return _endpoint.Start();
    }

    public void Dispose()
    {
        _endpoint.Dispose();
        _runner.Dispose();
        _feed.Dispose();
    }
}
