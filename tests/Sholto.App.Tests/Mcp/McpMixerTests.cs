using System.Text.Json;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.Mixer;
using Sholto.App.Tests.Performance;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Timing;
using Sholto.Interface.Controller.Gestures;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;
using Sholto.Interface.Mcp.MixerTools;
using Sholto.Interface.Mcp.Replies;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.App.Tests.Mcp;

/// <summary>What an assistant is told about a deck's EQ and filter, with the real controller input, command handlers, decks
/// and bus behind it. Only the audio and the device are scripted.</summary>
public sealed class McpMixerTests : IDisposable
{
    private static readonly Track SomeTrack = new("/music/a.mp3", "A", "Artist", TimeSpan.FromMinutes(3));

    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly EmittingControlSurface _controller = new();
    private readonly IDeckSession _deck1;
    private readonly AppSnapshot _snapshot;
    private readonly ToolReplies _replies;
    private readonly IReadOnlyList<IMcpTool> _tools;

    public McpMixerTests()
    {
        _deck1 = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create()), bus: _bus).Session;
        var deck2 = new DeckSessionRig(new ScriptedPorts(new TestDeckFactory().Create()), index: 1, _bus).Session;
        var handlers = new MixerCommandHandlers(new DeckPair(_deck1, deck2), new StubMixer());
        _bus.Register<SetEq>(handlers);
        _bus.Register<SetFilter>(handlers);
        _bus.Register<SetTrim>(handlers);
        new ControllerInputFactory(new RecordingLogFactory()).Create(_controller, _bus, new ImmediateAppThread(), new ManualFrameClock()).Start();

        _snapshot = new AppSnapshot(_bus, phraseTransitions: false);
        _snapshot.Start();
        _replies = new ToolReplies(_snapshot);
        _tools = new MixerToolsFactory(_bus, _snapshot, _replies).Create();
    }

    public void Dispose() => _snapshot.Dispose();

    [Fact]
    public void Before_anything_is_touched_both_decks_are_flat_with_the_filter_off()
    {
        AssertChannel(_replies.Deck(0), """{"low":0.5,"mid":0.5,"high":0.5}""", 0.5);
        AssertChannel(_replies.Deck(1), """{"low":0.5,"mid":0.5,"high":0.5}""", 0.5);
    }

    [Fact]
    public void A_knob_the_DJ_turns_after_the_assistant_set_it_is_what_the_assistant_then_reads()
    {
        Call("set_eq", """{"deck":1,"band":"low","value":0.2}""");
        Call("set_filter", """{"deck":1,"position":0.7}""");

        _controller.Emit(new ControllerEvent.EqMoved(0, EqBand.Low, 0.9));
        _controller.Emit(new ControllerEvent.FilterMoved(0, 0.1));

        AssertChannel(_replies.Deck(0), """{"low":0.9,"mid":0.5,"high":0.5}""", 0.1);
        AssertChannel(_replies.Deck(1), """{"low":0.5,"mid":0.5,"high":0.5}""", 0.5);
    }

    [Fact]
    public void The_answer_to_a_set_carries_the_new_value_beside_the_knobs_the_DJ_turned()
    {
        _controller.Emit(new ControllerEvent.EqMoved(1, EqBand.High, 0));

        var eq = Call("set_eq", """{"deck":2,"band":"mid","value":0.25}""");
        var filter = Call("set_filter", """{"deck":2,"position":0.75}""");

        AssertChannel(eq, """{"low":0.5,"mid":0.25,"high":0}""", 0.5);
        AssertChannel(filter, """{"low":0.5,"mid":0.25,"high":0}""", 0.75);
    }

    [Fact]
    public void Loading_a_track_sets_what_the_assistant_reads_back_to_flat()
    {
        Call("set_eq", """{"deck":1,"band":"low","value":0}""");
        Call("set_filter", """{"deck":1,"position":1}""");

        _deck1.BeginLoad(SomeTrack);

        AssertChannel(_replies.Deck(0), """{"low":0.5,"mid":0.5,"high":0.5}""", 0.5);
    }

    private ToolResult Call(string tool, string arguments)
    {
        using var json = JsonDocument.Parse(arguments);
        var outcome = _tools.Single(t => t.Descriptor.Name == tool).Invoke(new ToolArguments(json.RootElement));
        return outcome.Result ?? outcome.Then!(true);
    }

    private void AssertChannel(ToolResult reply, string eq, double filter)
    {
        Assert.False(reply.IsError);
        var deck = JsonElement.Parse(reply.Json).GetProperty("deck");
        Assert.Equal(eq, deck.GetProperty("eq").GetRawText());
        Assert.Equal(filter, deck.GetProperty("filter").GetDouble());
    }
}
