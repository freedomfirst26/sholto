using Microsoft.Extensions.Options;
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
            new RecordingLogFactory(), TimeProvider.System, phraseTransitions: false, setLists: false);

        var adapter = factory.Create();
        adapter.Start();
        adapter.Dispose();

        Assert.Empty(failures.Failures);
    }
}
