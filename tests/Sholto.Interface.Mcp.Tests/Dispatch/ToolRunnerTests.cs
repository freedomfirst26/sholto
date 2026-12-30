using Sholto.TestSupport.Allocation;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Sholto.Data.Assistant;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.Mcp.Dispatch;
using Sholto.Interface.Mcp.Tests.Doubles;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.Dispatch;

/// <summary>A call hops to the app thread, settles or waits on the frame clock, and always ends in an answer.</summary>
public sealed class ToolRunnerTests
{
    private readonly QueuedAppThread _appThread = new();
    private readonly ManualFrameClock _clock = new(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    private readonly RecordingToolReplies _replies = new();
    private readonly RecordingLogFactory _logs = new();
    private readonly McpOptions _options = new();
    private readonly ToolResult _answer = new(false, """{"done":true}""");
    private readonly List<bool> _thens = [];

    private ToolRunner Runner(params IMcpTool[] tools)
    {
        var runner = new ToolRunner(new ToolCatalog(tools), _appThread, _clock, _replies, Options.Create(_options),
            TimeProvider.System, _logs.Create("Mcp"));
        runner.Start();
        return runner;
    }

    private static Task<ToolResult> Run(ToolRunner runner, string name, CancellationToken? cancel = null)
    {
        using var document = JsonDocument.Parse("{}");
        return runner.RunAsync(name, document.RootElement, cancel ?? TestContext.Current.CancellationToken);
    }

    /// <summary>The answer reaches the caller through the thread pool, so a test waits for it.</summary>
    private static Task<ToolResult> Answer(Task<ToolResult> call) =>
        call.WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

    private ToolResult Then(bool ready)
    {
        _thens.Add(ready);
        return _answer;
    }

    [Fact]
    public async Task A_finished_outcome_completes_once_the_app_thread_runs()
    {
        using var runner = Runner(new StubTool("now", _ => new ToolOutcome(_answer)));

        var call = Run(runner, "now");
        Assert.False(call.IsCompleted);
        _appThread.Drain();

        Assert.Same(_answer, await Answer(call));
    }

    [Fact]
    public async Task The_tool_runs_on_the_app_thread()
    {
        var onAppThread = false;
        using var runner = Runner(new StubTool("now", _ =>
        {
            onAppThread = _appThread.IsCurrent;
            return new ToolOutcome(_answer);
        }));

        var call = Run(runner, "now");
        _appThread.Drain();
        await Answer(call);

        Assert.True(onAppThread);
    }

    [Fact]
    public async Task A_settle_outcome_completes_on_the_second_tick()
    {
        using var runner = Runner(new StubTool("settle", _ => new ToolOutcome(() => Then(true))));

        var call = Run(runner, "settle");
        _appThread.Drain();
        _clock.Tick();
        Assert.Empty(_thens);
        Assert.False(call.IsCompleted);
        _clock.Tick();

        Assert.Same(_answer, await Answer(call));
        Assert.Single(_thens);
    }

    [Fact]
    public async Task A_wait_completes_on_the_first_tick_its_condition_holds()
    {
        var evaluations = 0;
        using var runner = Runner(new StubTool("wait",
            _ => new ToolOutcome(() => ++evaluations > 2, TimeSpan.FromSeconds(3), Then)));

        var call = Run(runner, "wait");
        _appThread.Drain();
        for (var tick = 0; tick < 3; tick++) _clock.Tick();
        Assert.Equal(2, evaluations);
        Assert.Empty(_thens);
        _clock.Tick();

        Assert.Same(_answer, await Answer(call));
        Assert.Equal([true], _thens);
    }

    [Fact]
    public async Task A_wait_that_never_comes_true_ends_at_its_timeout()
    {
        using var runner = Runner(new StubTool("wait",
            _ => new ToolOutcome(() => false, TimeSpan.FromSeconds(3), Then)));

        var call = Run(runner, "wait");
        _appThread.Drain();
        for (var second = 1; second <= 3; second++)
        {
            Assert.Empty(_thens);
            _clock.Advance(TimeSpan.FromSeconds(1));
            _clock.Tick();
        }

        Assert.Same(_answer, await Answer(call));
        Assert.Equal([false], _thens);
    }

    [Fact]
    public async Task Calls_waiting_together_each_get_their_own_answer()
    {
        var firstReady = false;
        var second = new ToolResult(false, """{"second":true}""");
        using var runner = Runner(
            new StubTool("first", _ => new ToolOutcome(() => firstReady, TimeSpan.FromSeconds(3), Then)),
            new StubTool("second", _ => new ToolOutcome(() => second)));

        var firstCall = Run(runner, "first");
        var secondCall = Run(runner, "second");
        _appThread.Drain();
        _clock.Tick();
        _clock.Tick();
        Assert.Same(second, await Answer(secondCall));
        Assert.Empty(_thens);
        firstReady = true;
        _clock.Tick();

        Assert.Same(_answer, await Answer(firstCall));
    }

    [Fact]
    public async Task A_tool_that_rejects_its_arguments_becomes_an_error_result()
    {
        using var runner = Runner(new StubTool("play", _ => throw new ToolArgumentException("deck must be 1 or 2")));

        var call = Run(runner, "play");
        _appThread.Drain();
        var result = await Answer(call);

        Assert.True(result.IsError);
        Assert.Equal(["error:deck must be 1 or 2"], _replies.Calls);
        Assert.Empty(_logs.Lines);
    }

    [Fact]
    public async Task A_tool_that_throws_becomes_an_error_result_and_is_logged()
    {
        using var runner = Runner(new StubTool("boom", _ => throw new InvalidOperationException("kaput")));

        var call = Run(runner, "boom");
        _appThread.Drain();
        var result = await Answer(call);

        Assert.True(result.IsError);
        Assert.Equal(["error:'boom' failed inside Sholto: kaput"], _replies.Calls);
        Assert.Equal(LogLevel.Error, Assert.Single(_logs.Lines).Level);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_wait_that_throws_becomes_an_error_result_and_is_not_polled_again(bool readyThrows)
    {
        var polls = 0;
        using var runner = Runner(new StubTool("boom", _ => new ToolOutcome(
            () => { polls++; return readyThrows ? throw new InvalidOperationException("kaput") : true; },
            TimeSpan.FromSeconds(3),
            _ => throw new InvalidOperationException("kaput"))));

        var call = Run(runner, "boom");
        _appThread.Drain();
        for (var tick = 0; tick < 4; tick++) _clock.Tick();
        var result = await Answer(call);

        Assert.True(result.IsError);
        Assert.Equal(1, polls);
        Assert.Equal(["error:'boom' failed inside Sholto: kaput"], _replies.Calls);
        Assert.Equal(LogLevel.Error, Assert.Single(_logs.Lines).Level);
    }

    [Fact]
    public async Task An_unknown_tool_is_an_error_result()
    {
        using var runner = Runner();

        var call = Run(runner, "nope");
        _appThread.Drain();
        var result = await Answer(call);

        Assert.True(result.IsError);
        Assert.Equal(["error:unknown tool 'nope'"], _replies.Calls);
    }

    [Fact]
    public async Task A_call_the_app_thread_never_picks_up_ends_at_the_ceiling()
    {
        _options.CallCeilingSeconds = 0.1;
        var tool = new StubTool("slow", _ => new ToolOutcome(_answer));
        using var runner = Runner(tool);

        var result = await Run(runner, "slow").WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);

        Assert.True(result.IsError);
        Assert.Equal(["error:Sholto did not answer 'slow' within 0.1 s"], _replies.Calls);
        _appThread.Drain();
        Assert.Equal(0, tool.Invocations);
    }

    [Fact]
    public async Task A_cancelled_call_is_an_error_result_and_is_not_polled_again()
    {
        using var cancel = new CancellationTokenSource();
        var polls = 0;
        using var runner = Runner(new StubTool("wait",
            _ => new ToolOutcome(() => { polls++; return false; }, TimeSpan.FromSeconds(3), Then)));

        var call = Run(runner, "wait", cancel.Token);
        _appThread.Drain();
        await cancel.CancelAsync();
        var result = await Answer(call);
        for (var tick = 0; tick < 4; tick++) _clock.Tick();

        Assert.True(result.IsError);
        Assert.Equal(["error:cancelled"], _replies.Calls);
        Assert.Equal(0, polls);
        Assert.Empty(_thens);
    }

    [Fact]
    public async Task A_call_cancelled_before_it_starts_never_reaches_the_app_thread()
    {
        using var runner = Runner(new StubTool("now", _ => new ToolOutcome(_answer)));

        var result = await Run(runner, "now", new CancellationToken(canceled: true));

        Assert.True(result.IsError);
        Assert.Equal(["error:cancelled"], _replies.Calls);
        Assert.Equal(0, _appThread.Pending);
    }

    [Fact]
    public async Task Arguments_are_cloned_before_the_hop()
    {
        var deck = -1;
        using var runner = Runner(new StubTool("play", arguments =>
        {
            deck = arguments.Deck();
            return new ToolOutcome(_answer);
        }));

        Task<ToolResult> call;
        using (var document = JsonDocument.Parse("""{"deck":2}"""))
            call = runner.RunAsync("play", document.RootElement, TestContext.Current.CancellationToken);
        _appThread.Drain();

        Assert.False((await Answer(call)).IsError);
        Assert.Equal(1, deck);
    }

    [Fact]
    public async Task Dispose_ends_pending_calls()
    {
        var runner = Runner(new StubTool("wait", _ => new ToolOutcome(() => false, TimeSpan.FromSeconds(3), Then)));

        var call = Run(runner, "wait");
        _appThread.Drain();
        runner.Dispose();
        var result = await Answer(call);

        Assert.True(result.IsError);
        Assert.Equal(["error:Sholto is closing, or its AI assistant switch was turned off"], _replies.Calls);
    }

    [Fact]
    public async Task A_call_still_queued_at_dispose_is_answered_without_running_the_tool()
    {
        var tool = new StubTool("now", _ => new ToolOutcome(_answer));
        var runner = Runner(tool);

        var call = Run(runner, "now");
        runner.Dispose();
        _appThread.Drain();
        var result = await Answer(call);

        Assert.True(result.IsError);
        Assert.Equal(["error:Sholto is closing, or its AI assistant switch was turned off"], _replies.Calls);
        Assert.Equal(0, tool.Invocations);
    }

    [Fact]
    public void An_idle_frame_tick_allocates_nothing()
    {
        using var runner = Runner(new StubTool("settle", _ => new ToolOutcome(() => Then(true))));
        _ = Run(runner, "settle");
        _appThread.Drain();
        for (var tick = 0; tick < 3; tick++) _clock.Tick();
        Assert.Single(_thens);
        var now = _clock.Now;

        var result = new AllocationWindows(1000).Measure(() => runner.OnFrame(now));

        Assert.Equal(0, result.AllocatingWindows);
    }

    [Fact]
    public async Task A_call_publishes_activity_true_then_false()
    {
        var publisher = new RecordingPublisher();
        using var runner = new ToolRunner(new ToolCatalog([new StubTool("now", _ => new ToolOutcome(_answer))]),
            _appThread, _clock, _replies, Options.Create(_options), TimeProvider.System, _logs.Create("Mcp"), publisher);
        runner.Start();

        var call = Run(runner, "now");
        Assert.Empty(publisher.Activity);

        _appThread.Drain();
        Assert.Equal([true], publisher.Activity);

        await Answer(call);
        _appThread.Drain();

        Assert.Equal([true, false], publisher.Activity);
    }

    private sealed class RecordingPublisher : IEventPublisher
    {
        public List<bool> Activity { get; } = [];

        public void Publish<T>(in T e) where T : struct, IEvent
        {
            if (e is McpActivityChanged change) Activity.Add(change.Active);
        }
    }
}
