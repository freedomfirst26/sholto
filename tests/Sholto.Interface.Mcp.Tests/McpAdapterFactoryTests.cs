using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Mcp.Tests.Doubles;

namespace Sholto.Interface.Mcp.Tests;

/// <summary>The whole adapter is composed over a real bus.</summary>
public sealed class McpAdapterFactoryTests
{
    [Fact]
    public void The_skeleton_adapter_starts_and_stops()
    {
        var failures = new RecordingFailureSink();
        var bus = new DataBus(failures);
        var factory = new McpAdapterFactory(bus, bus, bus, new ImmediateAppThread(),
            new ManualFrameClock(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)), Options.Create(new McpOptions()),
            new RecordingLogFactory(), TimeProvider.System, phraseTransitions: false, setLists: false, screenshots: false);

        var adapter = factory.Create();
        Assert.NotNull(adapter.Start()); // no socket path
        adapter.Dispose();

        Assert.Empty(failures.Failures);
    }

    /// <summary>What being on costs with nobody connected: the frame tick, and the copy of each event.</summary>
    [Fact]
    public void A_frame_with_no_pending_call_allocates_nothing()
    {
        var bus = new DataBus(new RecordingFailureSink());
        var clock = new ManualFrameClock(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        using var adapter = new McpAdapterFactory(bus, bus, bus, new ImmediateAppThread(), clock, Options.Create(new McpOptions()),
            new RecordingLogFactory(), TimeProvider.System, phraseTransitions: false, setLists: false, screenshots: false).Create();
        adapter.Start();
        var frame = new DeckFrame();
        Frames(10);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Frames(1000);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());

        void Frames(int count)
        {
            for (var i = 0; i < count; i++)
            {
                bus.Publish(in frame);
                clock.Tick();
            }
        }
    }
}
