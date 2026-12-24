using Sholto.Interface.Mcp.Dispatch;
using Sholto.Interface.Mcp.Endpoint;
using Sholto.Interface.Mcp.Snapshot;

namespace Sholto.Interface.Mcp;

/// <summary>Starts the adapter's parts so that the socket opens last, when state and runner are ready, and stops them in
/// the reverse order.</summary>
/// <param name="setListReplies">What the set list tools hold on the bus, let go of with the adapter: turning the AI assistant switch
/// off and on builds a new adapter each time. Null while set lists are off.</param>
public sealed class McpAdapter(IAppSnapshotFeed feed, IToolRunner runner, IMcpEndpoint endpoint, IDisposable? setListReplies) : IMcpAdapter
{
    private readonly IAppSnapshotFeed _feed = feed;
    private readonly IToolRunner _runner = runner;
    private readonly IMcpEndpoint _endpoint = endpoint;
    private readonly IDisposable? _setListReplies = setListReplies;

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
        _setListReplies?.Dispose();
        _feed.Dispose();
    }
}
