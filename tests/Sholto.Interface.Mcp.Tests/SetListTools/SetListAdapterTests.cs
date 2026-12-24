using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Mcp.SetListTools;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tests.Doubles;
using Sholto.Interface.Mcp.Tests.Endpoint;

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
            new RecordingLogFactory(), TimeProvider.System, phraseTransitions: true, setLists: true, screenshots: true).Create();

        adapter.Start();
        adapter.Dispose();

        Assert.Empty(failures.Failures);
    }

    /// <summary>The AI assistant switch builds a new adapter each time it is turned on, so nothing of the old one may stay on the bus.</summary>
    [Fact]
    public void A_stopped_adapter_leaves_nothing_subscribed()
    {
        var subscriber = new CountingSubscriber(new DataBus(new RecordingFailureSink()));
        var answers = new SetListReplies(subscriber, Options.Create(new McpOptions()), TimeProvider.System);
        var adapter = new McpAdapter(new AppSnapshot(subscriber, phraseTransitions: false), new FakeToolRunner(), new SilentEndpoint(), answers);
        adapter.Start();
        _ = answers.Expect(Guid.NewGuid());
        Assert.NotEqual(0, subscriber.Held);

        adapter.Dispose();

        Assert.Equal(0, subscriber.Held);
    }
}
