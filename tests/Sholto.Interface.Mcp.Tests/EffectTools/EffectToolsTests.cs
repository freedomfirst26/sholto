using System.Text.Json;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
using Sholto.Interface.Mcp.EffectTools;
using Sholto.Interface.Mcp.Tests.Doubles;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.EffectTools;

/// <summary>queue_transition and cancel_transition: what they send, and when they send nothing.</summary>
public sealed class EffectToolsTests
{
    private readonly FakeAppSnapshot _snapshot = new();
    private readonly RecordingToolReplies _replies = new();
    private readonly ToolHarness _harness = new();
    private readonly RecordingCommandSender _sender = new();

    public EffectToolsTests()
    {
        _snapshot.Mix.PhraseTransitionsOn = true;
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

        Assert.Equal(["queue_transition", "cancel_transition"], tools.Select(tool => tool.Descriptor.Name));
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

    private void SetTransition(TransitionStage stage, int toDeck, TransitionRefusal why = TransitionRefusal.None) =>
        _snapshot.Mix.Transition = new TransitionChanged(stage, 1 - toDeck, toDeck, 0, 0, 0, 0, 0, false, why);
}
