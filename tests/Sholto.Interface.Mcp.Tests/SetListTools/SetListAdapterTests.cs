using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Mcp.Tests.Doubles;

namespace Sholto.Interface.Mcp.Tests.SetListTools;

/// <summary>The adapter is composed with the song and set list tools in it: no two tools share a name.</summary>
public sealed class SetListAdapterTests
{
    [Fact]
    public void The_adapter_starts_and_stops_with_set_lists_on()
    {
        var failures = new RecordingFailureSink();
        var bus = new DataBus(failures);
        var adapter = new McpAdapterFactory(bus, bus, bus, new ImmediateAppThread(), new ManualFrameClock(), Options.Create(new McpOptions()),
            new RecordingLogFactory(), TimeProvider.System, phraseTransitions: true, setLists: true).Create();

        adapter.Start();
        adapter.Dispose();

        Assert.Empty(failures.Failures);
    }
}
