using Microsoft.Extensions.Options;
using Sholto.Data.Assistant;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests.ViewModels;

public class McpActivityViewModelTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly HandClock _time = new();
    private readonly McpActivityViewModel _vm;

    public McpActivityViewModelTests() =>
        _vm = new McpActivityViewModel(_bus, new ImmediateAppThread(), _time, Options.Create(new McpActivityOptions()));

    [Fact]
    public void Dark_until_the_assistant_is_on_and_a_call_starts()
    {
        Assert.False(_vm.IsLit);
        Assert.Equal("AI assistant is off", _vm.Tooltip);

        _bus.Publish(new AssistantAccessChanged(true, null));
        Assert.False(_vm.IsLit);
        Assert.Equal("AI assistant is on, no activity", _vm.Tooltip);

        _bus.Publish(new McpActivityChanged(true));
        Assert.True(_vm.IsLit);
        Assert.Equal("AI assistant is working", _vm.Tooltip);
    }

    [Fact]
    public void The_robot_stays_lit_for_two_seconds_after_a_call_ends()
    {
        _bus.Publish(new McpActivityChanged(true));
        _bus.Publish(new McpActivityChanged(false));

        Assert.True(_vm.IsLit);
        _time.Advance(TimeSpan.FromSeconds(1.9));
        _vm.Refresh();
        Assert.True(_vm.IsLit);

        _time.Advance(TimeSpan.FromSeconds(0.2));
        _vm.Refresh();
        Assert.False(_vm.IsLit);
        Assert.Equal("AI assistant is off", _vm.Tooltip);
        Assert.Equal(1, _time.Created);
        Assert.Equal(1, _time.Disposed);
    }

    [Fact]
    public void A_call_during_the_hold_disposes_the_timer_and_starts_a_fresh_hold_when_it_ends()
    {
        _bus.Publish(new McpActivityChanged(true));
        _bus.Publish(new McpActivityChanged(false));
        Assert.Equal(1, _time.Created);

        _time.Advance(TimeSpan.FromSeconds(1));
        _bus.Publish(new McpActivityChanged(true));
        Assert.Equal(1, _time.Disposed);

        _time.Advance(TimeSpan.FromSeconds(10));
        _vm.Refresh();
        Assert.True(_vm.IsLit);

        _bus.Publish(new McpActivityChanged(false));
        Assert.Equal(2, _time.Created);

        _time.Advance(TimeSpan.FromSeconds(1.9));
        _vm.Refresh();
        Assert.True(_vm.IsLit);

        _time.Advance(TimeSpan.FromSeconds(0.2));
        _vm.Refresh();
        Assert.False(_vm.IsLit);
        Assert.Equal(2, _time.Disposed);
    }

    [Fact]
    public void Defaults_of_the_activity_options()
    {
        var options = new McpActivityOptions();

        Assert.Equal(TimeSpan.FromSeconds(2), options.Hold);
        Assert.Equal(TimeSpan.FromMilliseconds(250), options.RefreshInterval);
    }

    /// <summary>A clock a test moves by hand; its timers never fire (the test calls Refresh itself).</summary>
    private sealed class HandClock : TimeProvider
    {
        private readonly List<NoTimer> _timers = [];
        private DateTimeOffset _now = new(2026, 12, 16, 21, 0, 0, TimeSpan.Zero);

        public int Created => _timers.Count;
        public int Disposed => _timers.Count(timer => timer.IsDisposed);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new NoTimer();
            _timers.Add(timer);
            return timer;
        }
    }

    private sealed class NoTimer : ITimer
    {
        public bool IsDisposed { get; private set; }

        public bool Change(TimeSpan dueTime, TimeSpan period) => true;

        public void Dispose() => IsDisposed = true;

        public ValueTask DisposeAsync()
        {
            IsDisposed = true;
            return ValueTask.CompletedTask;
        }
    }
}
