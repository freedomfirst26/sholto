using Sholto.McpBridge.Connection;
using Sholto.McpBridge.Relay;
using Sholto.McpBridge.Serving;
using Sholto.McpBridge.Tests.Doubles;

namespace Sholto.McpBridge.Tests.Relay;

public sealed class ReachabilityWatchTests
{
    private readonly BridgeOptions _options = new() { WatchSeconds = 0.02 };
    private readonly StringWriter _errors = new();

    [Fact]
    public async Task The_callback_runs_when_the_tool_list_changes()
    {
        var two = FakeAppClient.Listing("play", "pause");
        var app = new FakeAppClient(FakeAppClient.Unreachable(), two, two, FakeAppClient.Unreachable());
        var listedAtCallback = new List<int>();

        await RunUntilListedAsync(app, 8, () =>
        {
            listedAtCallback.Add(app.Listed);
            return Task.CompletedTask;
        });

        Assert.Equal([2, 4], listedAtCallback); // up, down; nothing for the repeat or for the looks after it
        Assert.Equal("", _errors.ToString());
    }

    [Fact]
    public async Task A_failing_callback_does_not_stop_the_watch()
    {
        var app = new FakeAppClient(FakeAppClient.Listing("play"), FakeAppClient.Unreachable());
        var callbacks = 0;

        await RunUntilListedAsync(app, 4, () =>
        {
            callbacks++;
            throw new InvalidOperationException("no client");
        });

        Assert.Equal(2, callbacks);
        Assert.Contains("no client", _errors.ToString());
    }

    private async Task RunUntilListedAsync(FakeAppClient app, int count, Func<Task> listChanged)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var running = new ReachabilityWatch(app, _options, _errors).RunAsync(listChanged, stop.Token);
        while (app.Listed < count)
            await Task.Delay(5, TestContext.Current.CancellationToken);
        await stop.CancelAsync();
        await running;
    }
}
