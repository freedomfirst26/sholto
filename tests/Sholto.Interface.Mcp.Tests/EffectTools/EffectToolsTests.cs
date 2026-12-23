using System.Text.Json;
using Sholto.Data.BeatFx;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
using Sholto.Interface.Mcp.EffectTools;
using Sholto.Interface.Mcp.Tests.Doubles;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.EffectTools;

/// <summary>set_beat_fx, queue_transition and cancel_transition: what they send, and when they send nothing.</summary>
public sealed class EffectToolsTests
{
    private readonly FakeAppSnapshot _snapshot = new();
    private readonly RecordingToolReplies _replies = new();
    private readonly ToolHarness _harness = new();
    private readonly SteppingBeatFxSender _sender;
    private readonly Origin _fxOrigin = new(InterfaceIds.Mcp, "set_beat_fx", "call");

    public EffectToolsTests()
    {
        _snapshot.Mix.BeatFx = new BeatFxChanged("echo", "Echo", 0, 4, 1, 0.5, false, BeatFxChannel.Deck1);
        _snapshot.Mix.PhraseTransitionsOn = true;
        _sender = new SteppingBeatFxSender(_snapshot.Mix, ["echo", "reverb", "flanger", "filter"]);
    }

    [Theory]
    [InlineData(false, "true")]
    [InlineData(true, "false")]
    public void Turning_fx_the_other_way_sends_one_ToggleBeatFx(bool isOn, string wanted)
    {
        SetOn(isOn);

        var outcome = Invoke("set_beat_fx", $$"""{"on":{{wanted}}}""");

        Assert.Equal([new ToggleBeatFx(_fxOrigin)], _sender.Sent);
        Assert.Null(outcome.Result);
        _harness.Finish(outcome);
        Assert.Equal(["effects"], _replies.Calls);
    }

    [Theory]
    [InlineData(true, "true")]
    [InlineData(false, "false")]
    public void Turning_fx_the_way_it_already_is_is_a_no_op(bool isOn, string wanted)
    {
        SetOn(isOn);

        _harness.Finish(Invoke("set_beat_fx", $$"""{"on":{{wanted}}}"""));

        Assert.Empty(_sender.Sent);
        Assert.Equal(["effects"], _replies.Calls);
    }

    [Theory]
    [InlineData("deck1", BeatFxChannel.Deck1)]
    [InlineData("deck2", BeatFxChannel.Deck2)]
    [InlineData("both", BeatFxChannel.Both)]
    public void Level_and_channel_send_their_commands(string channel, BeatFxChannel expected)
    {
        Invoke("set_beat_fx", $$"""{"level":0.4,"channel":"{{channel}}"}""");

        Assert.Equal([new SetBeatFxLevel(0.4, _fxOrigin), new SetBeatFxChannel(expected, _fxOrigin)], _sender.Sent);
    }

    [Fact]
    public void Selecting_an_effect_steps_until_it_is_current()
    {
        Invoke("set_beat_fx", """{"effect":"Flanger"}""");

        Assert.Equal([new StepBeatFxSelect(1, _fxOrigin), new StepBeatFxSelect(1, _fxOrigin)], _sender.Sent);
        Assert.Equal("flanger", _snapshot.Mix.BeatFx.EffectId);
    }

    [Fact]
    public void Selecting_the_current_effect_sends_nothing()
    {
        Invoke("set_beat_fx", """{"effect":"ECHO"}""");

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void An_unknown_effect_is_refused_and_the_selection_returns_to_where_it_was()
    {
        var outcome = Invoke("set_beat_fx", """{"effect":"phaser","level":0.4,"on":true}""");

        Assert.True(outcome.Result!.IsError);
        Assert.Equal(4, _sender.Sent.Count);
        Assert.All(_sender.Sent, sent => Assert.Equal(new StepBeatFxSelect(1, _fxOrigin), sent));
        Assert.Equal("echo", _snapshot.Mix.BeatFx.EffectId);
        Assert.Equal(["error:no Beat FX called 'phaser' (the unit has 4 effects; the current one is 'echo')"], _replies.Calls);
    }

    [Fact]
    public void On_is_sent_after_the_set_up()
    {
        Invoke("set_beat_fx", """{"effect":"reverb","level":0.5,"on":true}""");

        Assert.Equal(
            [new StepBeatFxSelect(1, _fxOrigin), new SetBeatFxLevel(0.5, _fxOrigin), new ToggleBeatFx(_fxOrigin)],
            _sender.Sent);
    }

    [Fact]
    public void Set_beat_fx_with_nothing_is_refused()
    {
        var outcome = Invoke("set_beat_fx", "{}");

        Assert.True(outcome.Result!.IsError);
        Assert.Equal(["error:give effect, on, level or channel"], _replies.Calls);
        Assert.Empty(_sender.Sent);
    }

    [Theory]
    [InlineData("""{"effect":"reverb","level":2}""")]
    [InlineData("""{"effect":"reverb","channel":"deck3"}""")]
    [InlineData("""{"effect":"reverb","on":"yes"}""")]
    public void A_bad_argument_is_thrown_before_anything_is_sent(string arguments)
    {
        Assert.Throws<ToolArgumentException>(() => Invoke("set_beat_fx", arguments));

        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void Queue_with_the_feature_off_is_refused_and_sends_nothing()
    {
        _snapshot.Mix.PhraseTransitionsOn = false;

        var outcome = Invoke("queue_transition", """{"to_deck":2}""");

        Assert.True(outcome.Result!.IsError);
        Assert.Equal(
            ["error:phrase transitions are off: set \"Features\": { \"PhraseTransitions\": true } in ~/.config/sholto/settings.json and restart Sholto"],
            _replies.Calls);
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void Queue_sends_QueueTransition_once()
    {
        var outcome = Invoke("queue_transition", """{"to_deck":2}""");

        Assert.Equal([new QueueTransition(1, new Origin(InterfaceIds.Mcp, "queue_transition", "call", 1))], _sender.Sent);
        SetTransition(TransitionStage.Armed, 1);
        _harness.Finish(outcome);
        Assert.Equal(["transition"], _replies.Calls);
    }

    [Theory]
    [InlineData(TransitionStage.Armed)]
    [InlineData(TransitionStage.PreRoll)]
    public void Queue_when_already_queued_for_that_deck_is_a_no_op(TransitionStage stage)
    {
        SetTransition(stage, 1);

        var outcome = Invoke("queue_transition", """{"to_deck":2}""");

        Assert.False(outcome.Result!.IsError);
        Assert.Empty(_sender.Sent);
        Assert.Equal(["transition"], _replies.Calls);
    }

    [Theory]
    [InlineData(TransitionStage.Running, 1)]
    [InlineData(TransitionStage.Running, 0)]
    [InlineData(TransitionStage.Armed, 0)]
    [InlineData(TransitionStage.PreRoll, 0)]
    public void Queue_while_running_or_queued_for_the_other_deck_is_refused(TransitionStage stage, int toDeck)
    {
        SetTransition(stage, toDeck);

        var outcome = Invoke("queue_transition", """{"to_deck":2}""");

        Assert.True(outcome.Result!.IsError);
        Assert.Empty(_sender.Sent);
        Assert.Equal(["error:a transition is already under way"], _replies.Calls);
    }

    [Fact]
    public void A_refused_transition_is_an_error_with_the_reason()
    {
        var outcome = Invoke("queue_transition", """{"to_deck":2}""");
        SetTransition(TransitionStage.Refused, 1, TransitionRefusal.NotLoaded);

        Assert.True(_harness.Finish(outcome).IsError);
        Assert.Equal(["error:the app refused the transition: NotLoaded"], _replies.Calls);
    }

    [Theory]
    [InlineData(TransitionStage.Armed)]
    [InlineData(TransitionStage.PreRoll)]
    public void Cancel_when_queued_sends_QueueTransition_for_the_queued_deck(TransitionStage stage)
    {
        SetTransition(stage, 1);

        var outcome = Invoke("cancel_transition", "{}");

        Assert.Equal([new QueueTransition(1, new Origin(InterfaceIds.Mcp, "cancel_transition", "call", 1))], _sender.Sent);
        _harness.Finish(outcome);
        Assert.Equal(["transition"], _replies.Calls);
    }

    [Theory]
    [InlineData(TransitionStage.Idle)]
    [InlineData(TransitionStage.Running)]
    [InlineData(TransitionStage.Refused)]
    public void Cancel_when_idle_is_a_no_op(TransitionStage stage)
    {
        SetTransition(stage, 1);

        var outcome = Invoke("cancel_transition", "{}");

        Assert.NotNull(outcome.Result);
        Assert.Empty(_sender.Sent);
        Assert.Equal(["transition"], _replies.Calls);
    }

    [Fact]
    public void Every_tool_has_a_schema_that_parses()
    {
        var tools = Tools();

        Assert.Equal(["set_beat_fx", "queue_transition", "cancel_transition"], tools.Select(tool => tool.Descriptor.Name));
        Assert.All(tools, tool =>
        {
            using var schema = JsonDocument.Parse(tool.Descriptor.InputSchema);
            Assert.Equal("object", schema.RootElement.GetProperty("type").GetString());
            Assert.Matches("^[a-z_]+$", tool.Descriptor.Name);
            Assert.NotEmpty(tool.Descriptor.Description);
        });
    }

    private IReadOnlyList<IMcpTool> Tools() => new EffectToolsFactory(_sender, _snapshot, _replies).Create();

    private ToolOutcome Invoke(string name, string arguments) =>
        Tools().Single(tool => tool.Descriptor.Name == name).Invoke(_harness.Args(arguments));

    private void SetOn(bool on) => _snapshot.Mix.BeatFx = _snapshot.Mix.BeatFx with { On = on };

    private void SetTransition(TransitionStage stage, int toDeck, TransitionRefusal why = TransitionRefusal.None) =>
        _snapshot.Mix.Transition = new TransitionChanged(stage, 1 - toDeck, toDeck, 0, 0, 0, 0, 0, false, why);
}
