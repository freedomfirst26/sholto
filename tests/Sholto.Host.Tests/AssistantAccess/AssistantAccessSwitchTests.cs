using Sholto.Data.Assistant;
using Sholto.Data.Logging;

namespace Sholto.Host.Tests.AssistantAccess;

/// <summary>What the switch does with the adapter, the saved choice and the state event.</summary>
public sealed class AssistantAccessSwitchTests
{
    private readonly ScriptedAdapterFactory _adapters = new();

    [Theory]
    [InlineData("1", false, true)]
    [InlineData("1", true, true)]
    [InlineData("0", true, false)]
    [InlineData("0", false, false)]
    [InlineData(null, true, true)]
    [InlineData(null, false, false)]
    [InlineData("nonsense", true, true)]
    public void The_saved_choice_wins_over_settings_json(string? saved, bool settingsJson, bool on)
    {
        using var rig = new SwitchRig(_adapters, saved, settingsJson);

        rig.Switch.Start();

        Assert.Equal(new AssistantAccessChanged(on, null), rig.State);
        Assert.Equal(on ? 1 : 0, _adapters.Made.Count);
    }

    [Fact]
    public void Nothing_opens_before_start()
    {
        using var rig = new SwitchRig(_adapters, "1");

        rig.Turn(true);

        Assert.Empty(_adapters.Made);
        Assert.Empty(rig.States.Received);
    }

    [Fact]
    public void Starting_does_not_save_a_choice()
    {
        using var rig = new SwitchRig(_adapters);

        rig.Switch.Start();

        Assert.Null(rig.Saved.Value);
    }

    [Fact]
    public async Task A_saved_off_that_could_not_be_read_early_still_turns_it_off()
    {
        using var rig = new SwitchRig(_adapters, "0");
        rig.Saved.Peek = () => null;

        rig.Switch.Start();

        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(10));
        while (_adapters.Open > 0)
        {
            rig.AppThread.Drain();
            await Task.Delay(5, limit.Token);
        }
        Assert.Equal(1, _adapters.Made[0].Disposals);
    }

    [Fact]
    public async Task Off_drops_the_adapter_and_is_saved()
    {
        using var rig = new SwitchRig(_adapters);
        rig.Switch.Start();

        rig.Turn(false);

        Assert.Equal(1, _adapters.Made[0].Disposals);
        Assert.Equal(new AssistantAccessChanged(false, null), rig.State);
        await rig.SavedAsync("0");
    }

    [Fact]
    public async Task On_makes_a_new_adapter_and_is_saved()
    {
        using var rig = new SwitchRig(_adapters, "0");
        rig.Switch.Start();

        rig.Turn(true);

        Assert.Equal(1, _adapters.Open);
        Assert.Equal(new AssistantAccessChanged(true, null), rig.State);
        await rig.SavedAsync("1");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_repeated_value_does_nothing(bool on)
    {
        using var rig = new SwitchRig(_adapters, on ? "1" : "0");
        rig.Switch.Start();
        var made = _adapters.Made.Count;

        rig.Turn(on);

        Assert.Equal(made, _adapters.Made.Count);
        Assert.Single(rig.States.Received);
    }

    [Fact]
    public void On_again_tries_again_while_there_is_a_problem()
    {
        _adapters.OnStart = () => "taken";
        using var rig = new SwitchRig(_adapters);
        rig.Switch.Start();
        Assert.Equal(new AssistantAccessChanged(true, "taken"), rig.State);
        Assert.Equal(1, _adapters.Made[0].Disposals);

        _adapters.OnStart = () => null;
        rig.Turn(true);

        Assert.Equal(new AssistantAccessChanged(true, null), rig.State);
        Assert.Equal(1, _adapters.Open);
    }

    [Fact]
    public void A_factory_that_throws_is_a_problem_and_a_log_line()
    {
        _adapters.OnCreate = () => throw new InvalidOperationException("no parts");
        using var rig = new SwitchRig(_adapters);

        rig.Switch.Start();

        Assert.True(rig.State.On);
        Assert.NotNull(rig.State.Problem);
        Assert.Contains(rig.Logs.Lines, line => line.Level == LogLevel.Error && line.Message.Contains("no parts"));
    }

    [Fact]
    public void A_start_that_throws_is_a_problem_and_the_half_built_adapter_is_disposed()
    {
        _adapters.OnStart = () => throw new InvalidOperationException("no socket");
        _adapters.OnDispose = () => throw new InvalidOperationException("nor a clean end");
        using var rig = new SwitchRig(_adapters);

        rig.Switch.Start();

        Assert.NotNull(rig.State.Problem);
        Assert.Equal(1, _adapters.Made[0].Disposals);
        Assert.Contains(rig.Logs.Lines, line => line.Level == LogLevel.Error && line.Message.Contains("no socket"));
    }

    [Fact]
    public void Turning_it_off_never_throws()
    {
        _adapters.OnDispose = () => throw new InvalidOperationException("stuck");
        using var rig = new SwitchRig(_adapters);
        rig.Switch.Start();

        rig.Turn(false);

        Assert.Equal(new AssistantAccessChanged(false, null), rig.State);
        Assert.Contains(rig.Logs.Lines, line => line.Level == LogLevel.Error && line.Message.Contains("stuck"));
    }

    [Fact]
    public void Dispose_drops_the_adapter_once_and_nothing_opens_after_it()
    {
        var rig = new SwitchRig(_adapters);
        rig.Switch.Start();

        rig.Switch.Dispose();
        rig.Switch.Dispose();
        rig.Turn(false);
        rig.Turn(true);

        Assert.Equal(1, Assert.Single(_adapters.Made).Disposals);
        Assert.Null(rig.Saved.Value);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(21)]
    public async Task The_last_of_many_quick_flicks_wins(int flicks)
    {
        using var rig = new SwitchRig(_adapters);
        rig.Switch.Start();

        var on = true;
        for (var i = 0; i < flicks; i++) rig.Turn(on = !on);

        Assert.Equal(on, rig.State.On);
        Assert.Equal(on ? 1 : 0, _adapters.Open);
        await Task.Delay(TimeSpan.FromMilliseconds(flicks * 10), TestContext.Current.CancellationToken);
        await rig.SavedAsync(on ? "1" : "0");
        await Task.Delay(50, TestContext.Current.CancellationToken);
        Assert.Equal(on ? "1" : "0", rig.Saved.Value);
    }
}
