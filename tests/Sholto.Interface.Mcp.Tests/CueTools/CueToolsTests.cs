using System.Text.Json;
using Microsoft.Extensions.Options;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.CueTools;
using Sholto.Interface.Mcp.Tests.Doubles;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.CueTools;

/// <summary>The cue and loop tools: what each sends, refuses and answers.</summary>
public sealed class CueToolsTests
{
    private readonly ToolHarness _harness = new();
    private readonly RecordingCommandSender _sender = new();
    private readonly FakeAppSnapshot _snapshot = new();
    private readonly RecordingToolReplies _replies = new();

    public CueToolsTests()
    {
        Load(0);
        Load(1);
    }

    [Fact]
    public void Cue_sends_press_then_release()
    {
        var outcome = Invoke("cue", """{"deck":2}""");

        var origin = From("cue", 1);
        Assert.Equal([new PressCue(1, true, origin), new PressCue(1, false, origin)], _sender.Sent);
        _harness.Finish(outcome);
        Assert.Equal(["deck:1"], _replies.Calls);
    }

    [Theory]
    [InlineData("cue", """{"deck":2}""")]
    [InlineData("set_hot_cue", """{"deck":2,"pad":3}""")]
    [InlineData("set_loop", """{"deck":2,"beats":4}""")]
    [InlineData("edit_hot_cue", """{"deck":2,"pad":3,"name":"x"}""")]
    [InlineData("set_memory_cue", """{"deck":2}""")]
    [InlineData("set_saved_loop", """{"deck":2}""")]
    [InlineData("jump_to_memory_cue", """{"deck":2,"id":7}""")]
    [InlineData("edit_memory_cue", """{"deck":2,"id":7,"name":"x"}""")]
    [InlineData("delete_memory_cue", """{"deck":2,"id":7,"confirm":true}""")]
    public void An_empty_deck_is_refused(string tool, string arguments)
    {
        _snapshot.Deck(1).Content = default;

        AssertRefused(Invoke(tool, arguments), "deck 2 has no track loaded");
    }

    [Fact]
    public void Set_hot_cue_on_a_free_pad_sends_SetHotCueAtPlayhead()
    {
        var outcome = Invoke("set_hot_cue", """{"deck":2,"pad":3}""");

        Assert.Equal([new SetHotCueAtPlayhead(1, 2, From("set_hot_cue", 1))], _sender.Sent);
        _snapshot.Deck(1).HotCues = [new HotCue(2, 64.0, CueColour.Pink)];
        _harness.Finish(outcome);
        Assert.Equal(["deck:1:hot cue 3 set at 64.0 s"], _replies.Calls);
    }

    [Fact]
    public void Set_hot_cue_on_a_taken_pad_is_refused()
    {
        SaveCueOnPadThree();

        AssertRefused(Invoke("set_hot_cue", """{"deck":2,"pad":3}"""),
            "pad 3 already holds a cue at 64.0 s; delete it first or use another pad");
    }

    [Fact]
    public void A_name_or_colour_is_applied_once_the_cue_exists()
    {
        InvokeWithCuesReady("""{"deck":2,"pad":3,"name":"drop","colour":"red"}""");

        Assert.Equal(2, _sender.Sent.Count);
        Assert.Equal(new UpdateHotCue(1, 2, CueColour.Red, "drop", From("set_hot_cue", 1)), _sender.Sent[1]);
    }

    [Fact]
    public void A_name_alone_keeps_the_cues_colour()
    {
        InvokeWithCuesReady("""{"deck":2,"pad":3,"name":"drop"}""");

        Assert.Equal(CueColour.Pink, Assert.IsType<UpdateHotCue>(_sender.Sent[1]).Colour);
    }

    [Theory]
    [InlineData("pink", CueColour.Pink)]
    [InlineData("red", CueColour.Red)]
    [InlineData("orange", CueColour.Orange)]
    [InlineData("yellow", CueColour.Yellow)]
    [InlineData("green", CueColour.Green)]
    [InlineData("aqua", CueColour.Aqua)]
    [InlineData("blue", CueColour.Blue)]
    [InlineData("purple", CueColour.Purple)]
    public void Every_colour_in_the_schema_is_taken(string name, CueColour colour)
    {
        InvokeWithCuesReady($$"""{"deck":2,"pad":3,"colour":"{{name}}"}""");

        Assert.Equal(colour, Assert.IsType<UpdateHotCue>(_sender.Sent[1]).Colour);
        Assert.Contains($"\"{name}\"", Tool("set_hot_cue").Descriptor.InputSchema);
    }

    [Fact]
    public void A_cue_the_app_did_not_set_is_reported()
    {
        var outcome = Invoke("set_hot_cue", """{"deck":2,"pad":3,"name":"drop"}""");

        Assert.True(_harness.Finish(outcome).IsError);
        Assert.Equal(["error:the app did not set the cue; hot cues are not ready for this track yet"], _replies.Calls);
        Assert.IsType<SetHotCueAtPlayhead>(Assert.Single(_sender.Sent));
    }

    [Theory]
    [InlineData("set_hot_cue")]
    [InlineData("edit_hot_cue")]
    public void A_hot_cue_name_over_64_characters_is_refused(string tool)
    {
        if (tool == "edit_hot_cue") SaveCueOnPadThree();
        var arguments = $$"""{"deck":2,"pad":3,"name":"{{new string('n', 65)}}"}""";

        var refusal = Assert.Throws<ToolArgumentException>(() => Invoke(tool, arguments));

        Assert.Equal("name must be 64 characters or fewer", refusal.Message);
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void A_name_of_64_characters_is_taken()
    {
        var name = new string('n', 64);

        InvokeWithCuesReady($$"""{"deck":2,"pad":3,"name":"{{name}}"}""");

        Assert.Equal(name, Assert.IsType<UpdateHotCue>(_sender.Sent[1]).Name);
    }

    [Theory]
    [InlineData("\"name\":\"Hook\"", CueColour.Pink, "Hook")]
    [InlineData("\"colour\":\"blue\"", CueColour.Blue, "Drop")]
    [InlineData("\"name\":\"\"", CueColour.Pink, null)]
    [InlineData("\"name\":\"Hook\",\"colour\":\"aqua\"", CueColour.Aqua, "Hook")]
    public void Edit_hot_cue_changes_what_is_given_and_keeps_the_rest(string given, CueColour colour, string? name)
    {
        _snapshot.Deck(1).HotCues = [new HotCue(2, 64.0, CueColour.Pink, "Drop")];

        var outcome = Invoke("edit_hot_cue", $$"""{"deck":2,"pad":3,{{given}}}""");

        Assert.Equal([new UpdateHotCue(1, 2, colour, name, From("edit_hot_cue", 1))], _sender.Sent);
        _harness.Finish(outcome);
        Assert.Equal(["deck:1:hot cue 3 changed"], _replies.Calls);
    }

    [Fact]
    public void Edit_hot_cue_with_neither_name_nor_colour_is_refused()
    {
        SaveCueOnPadThree();

        var refusal = Assert.Throws<ToolArgumentException>(() => Invoke("edit_hot_cue", """{"deck":2,"pad":3}"""));

        Assert.Equal("give a name, a colour or both", refusal.Message);
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void Edit_of_an_empty_pad_is_refused() =>
        AssertRefused(Invoke("edit_hot_cue", """{"deck":2,"pad":3,"name":"x"}"""), "pad 3 has no cue");

    [Fact]
    public void Jump_seeks_to_the_cues_position()
    {
        SaveCueOnPadThree();

        var outcome = Invoke("jump_to_hot_cue", """{"deck":2,"pad":3}""");

        Assert.Equal([new SeekDeck(1, 64.0, From("jump_to_hot_cue", 1))], _sender.Sent);
        Assert.DoesNotContain(_sender.Sent, command => command is PressHotCue);
        Assert.False(outcome.Ready!());
        PlayheadAt(64.01);
        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["deck:1:at hot cue 3"], _replies.Calls);
    }

    [Fact]
    public void A_jump_that_never_lands_is_reported()
    {
        SaveCueOnPadThree();

        var outcome = Invoke("jump_to_hot_cue", """{"deck":2,"pad":3}""");

        Assert.Equal(TimeSpan.FromSeconds(new McpOptions().SeekWaitSeconds), outcome.Timeout);
        Assert.True(_harness.Finish(outcome, ready: false).IsError);
        Assert.Equal(["error:the playhead did not reach hot cue 3 within 1 s"], _replies.Calls);
    }

    [Fact]
    public void Jump_to_an_empty_pad_is_refused() =>
        AssertRefused(Invoke("jump_to_hot_cue", """{"deck":2,"pad":3}"""), "pad 3 has no cue");

    [Fact]
    public void Jump_on_a_playing_deck_needs_while_playing()
    {
        SaveCueOnPadThree();
        _snapshot.Deck(1).Play = new DeckPlayStateChanged(1, PlayPhase.Playing, false);

        AssertRefused(Invoke("jump_to_hot_cue", """{"deck":2,"pad":3}"""),
            "deck 2 is playing and a jump would cut what is heard; call it again with while_playing: true");

        var outcome = Invoke("jump_to_hot_cue", """{"deck":2,"pad":3,"while_playing":true}""");
        Assert.IsType<SeekDeck>(Assert.Single(_sender.Sent));
        PlayheadAt(64.2);   // it has played on since the seek
        Assert.True(outcome.Ready!());
        PlayheadAt(90);
        Assert.False(outcome.Ready!());
    }

    [Fact]
    public void Delete_without_confirm_is_refused_and_sends_nothing()
    {
        SaveCueOnPadThree();

        AssertRefused(Invoke("delete_hot_cue", """{"deck":2,"pad":3}"""),
            "delete_hot_cue removes the saved cue from the library; call it again with confirm: true");
    }

    [Fact]
    public void Delete_with_confirm_sends_DeleteHotCue()
    {
        SaveCueOnPadThree();

        var outcome = Invoke("delete_hot_cue", """{"deck":2,"pad":3,"confirm":true}""");

        Assert.Equal([new DeleteHotCue(1, 2, From("delete_hot_cue", 1))], _sender.Sent);
        _harness.Finish(outcome);
        Assert.Equal(["deck:1:hot cue 3 deleted"], _replies.Calls);
    }

    [Fact]
    public void Delete_of_an_empty_pad_is_refused() =>
        AssertRefused(Invoke("delete_hot_cue", """{"deck":2,"pad":3,"confirm":true}"""), "pad 3 has no cue");

    [Fact]
    public void The_delete_tools_are_flagged_destructive() =>
        Assert.Equal(["delete_hot_cue", "delete_memory_cue"], Tools().Where(tool => tool.Descriptor.Destructive).Select(tool => tool.Descriptor.Name));

    [Fact]
    public void Set_loop_sends_a_beat_length_toggle()
    {
        var outcome = Invoke("set_loop", """{"deck":1,"beats":4}""");

        Assert.Equal([new ToggleBeatLoop(0, 0, From("set_loop", 0), 4)], _sender.Sent);
        RunLoop(10.0, 12.0);
        _harness.Finish(outcome);
        Assert.Equal(["deck:0:looping 4 beats"], _replies.Calls);
    }

    [Fact]
    public void A_loop_the_app_did_not_start_is_reported()
    {
        Assert.True(_harness.Finish(Invoke("set_loop", """{"deck":1,"beats":0.25}""")).IsError);
        Assert.Equal(["error:the app did not start a loop; the deck is not ready for loops yet (no beat grid, or its audio is still loading)"],
            _replies.Calls);
    }

    [Fact]
    public void Set_loop_of_the_running_length_is_a_no_op()
    {
        RunLoop(10.0, 12.0);

        Assert.NotNull(Invoke("set_loop", """{"deck":1,"beats":4}""").Result);

        Assert.Empty(_sender.Sent);
        Assert.Equal(["deck:0:already looping 4 beats"], _replies.Calls);
    }

    [Fact]
    public void Set_loop_of_another_length_resizes()
    {
        RunLoop(10.0, 12.0);

        Invoke("set_loop", """{"deck":1,"beats":8}""");

        Assert.Equal([new ToggleBeatLoop(0, 0, From("set_loop", 0), 8)], _sender.Sent);
    }

    [Theory]
    [InlineData("3")]
    [InlineData("64")]
    [InlineData("0")]
    [InlineData("\"four\"")]
    public void An_unlisted_loop_length_is_refused(string beats)
    {
        var refusal = Assert.Throws<ToolArgumentException>(() => Invoke("set_loop", $$"""{"deck":1,"beats":{{beats}}}"""));

        Assert.Equal("beats must be one of: 0.25, 0.5, 1, 2, 4, 8, 16, 32", refusal.Message);
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void A_missing_loop_length_is_refused() =>
        Assert.Equal("beats is required", Assert.Throws<ToolArgumentException>(() => Invoke("set_loop", """{"deck":1}""")).Message);

    [Fact]
    public void Exit_loop_with_no_loop_is_a_no_op()
    {
        Assert.NotNull(Invoke("exit_loop", """{"deck":1}""").Result);

        Assert.Empty(_sender.Sent);
        Assert.Equal(["deck:0:no loop running"], _replies.Calls);
    }

    [Fact]
    public void Exit_loop_sends_the_four_beat_toggle()
    {
        RunLoop(10.0, 12.0);

        var outcome = Invoke("exit_loop", """{"deck":1}""");

        Assert.Equal([new ToggleBeatLoop(0, 4, From("exit_loop", 0))], _sender.Sent);
        Assert.True(_harness.Finish(outcome).IsError);
        _snapshot.Deck(0).Loop = default;
        _harness.Finish(outcome);
        Assert.Equal(["error:the loop is still running", "deck:0:loop off"], _replies.Calls);
    }

    [Fact]
    public void Every_tool_has_a_schema_that_parses()
    {
        var tools = Tools();
        Assert.Equal(
            [
                "cue", "set_hot_cue", "edit_hot_cue", "jump_to_hot_cue", "delete_hot_cue", "set_memory_cue", "set_saved_loop",
                "edit_memory_cue", "jump_to_memory_cue", "delete_memory_cue", "set_loop", "exit_loop",
            ],
            tools.Select(tool => tool.Descriptor.Name));
        foreach (var descriptor in tools.Select(tool => tool.Descriptor))
        {
            using var schema = JsonDocument.Parse(descriptor.InputSchema);
            Assert.Equal("object", schema.RootElement.GetProperty("type").GetString());
            Assert.Matches("^[a-z_]+$", descriptor.Name);
            Assert.NotEmpty(descriptor.Description);
        }
    }

    private IReadOnlyList<IMcpTool> Tools(ICommandSender? sender = null) =>
        new CueToolsFactory(sender ?? _sender, _snapshot, _replies, Options.Create(new McpOptions())).Create();

    private IMcpTool Tool(string name, ICommandSender? sender = null) => Tools(sender).Single(tool => tool.Descriptor.Name == name);

    private ToolOutcome Invoke(string tool, string arguments) => Tool(tool).Invoke(_harness.Args(arguments));

    private void InvokeWithCuesReady(string arguments) =>
        Tool("set_hot_cue", new CueSettingCommandSender(_sender, _snapshot, new HotCue(2, 64.0, CueColour.Pink)))
            .Invoke(_harness.Args(arguments));

    private void AssertRefused(ToolOutcome outcome, string message)
    {
        Assert.True(outcome.Result!.IsError);
        Assert.Empty(_sender.Sent);
        Assert.Equal([$"error:{message}"], _replies.Calls);
    }

    private Origin From(string tool, int deck) => new(InterfaceIds.Mcp, tool, "call", deck);

    private void Load(int deck)
    {
        _snapshot.Deck(deck).Content = new DeckContentChanged(
            deck, new DeckTrack("/m/a.flac", "A", "X", TimeSpan.FromMinutes(5)), DeckLoadState.Loaded, true, null);
        _snapshot.Deck(deck).Tempo = new DeckTempoChanged(deck, 120, 1, 120, 1, 0.06, false, false);
    }

    private void SaveCueOnPadThree() => _snapshot.Deck(1).HotCues = [new HotCue(2, 64.0, CueColour.Pink)];

    private void PlayheadAt(double seconds) => _snapshot.Deck(1).Frame = new DeckFrame(1, seconds / 300, seconds, 1, false, false, -1);

    private void RunLoop(double start, double end) => _snapshot.Deck(0).Loop = new DeckLoopChanged(0, true, start, end);
}
