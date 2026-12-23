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

/// <summary>The memory cue and saved loop tools: what each sends, refuses and answers. Everything happens on deck 2.</summary>
public sealed class MemoryCueToolsTests
{
    private const int Deck = 1;

    private readonly ToolHarness _harness = new();
    private readonly RecordingCommandSender _sender = new();
    private readonly FakeAppSnapshot _snapshot = new();
    private readonly RecordingToolReplies _replies = new();
    private readonly MemoryPoint _cue = new(7, 64, null, CueColour.Red, "Drop", false);
    private readonly MemoryPoint _loop = new(9, 80, 84, CueColour.Orange, "Hook", true);
    private readonly MemoryPoint _newCue = new(-1, 32, null, CueColour.Red, null, false);
    private readonly MemoryPoint _newLoop = new(-2, 80, 88, CueColour.Orange, null, false);

    public MemoryCueToolsTests() =>
        _snapshot.Deck(Deck).Content = new DeckContentChanged(
            Deck, new DeckTrack("/m/a.flac", "A", "X", TimeSpan.FromMinutes(5)), DeckLoadState.Loaded, true, null);

    [Fact]
    public void Set_memory_cue_answers_once_the_library_has_given_it_its_id()
    {
        Points(_cue);
        var app = App(_newCue);

        var outcome = Invoke("set_memory_cue", """{"deck":2}""", app);

        Assert.Equal([new AddMarker(Deck, From("set_memory_cue"))], _sender.Sent);
        Assert.Equal(TimeSpan.FromSeconds(new McpOptions().CueSaveWaitSeconds), outcome.Timeout);
        Assert.False(outcome.Ready!());   // provisional id
        app.Confirm(Deck, 12);
        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["deck:1:memory cue 12 set at 32.0 s"], _replies.Calls);
    }

    [Fact]
    public void Set_saved_loop_saves_the_running_loop()
    {
        Points(_loop);   // starts where the new one does, and is another loop
        RunLoop(80, 88);
        var app = App(_newLoop);

        var outcome = Invoke("set_saved_loop", """{"deck":2}""", app);

        Assert.Equal([new AddMarker(Deck, From("set_saved_loop"))], _sender.Sent);
        Assert.False(outcome.Ready!());
        app.Confirm(Deck, 13);
        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["deck:1:saved loop 13 set from 80.0 s to 88.0 s"], _replies.Calls);
    }

    [Theory]
    [InlineData("\"name\":\"Vocals\",\"colour\":\"blue\"", "Vocals", CueColour.Blue)]
    [InlineData("\"name\":\"Vocals\"", "Vocals", CueColour.Red)]
    [InlineData("\"colour\":\"blue\"", null, CueColour.Blue)]
    public void A_name_or_colour_goes_to_the_new_point_under_its_provisional_id(string given, string? name, CueColour colour)
    {
        Points(_cue);
        var app = App(_newCue);

        var outcome = Invoke("set_memory_cue", $$"""{"deck":2,{{given}}}""", app);

        Assert.Equal(2, _sender.Sent.Count);
        Assert.Equal(new UpdateMemoryPoint(Deck, _newCue with { Name = name, Colour = colour }, From("set_memory_cue")), _sender.Sent[1]);
        Assert.False(outcome.Ready!());
        app.Confirm(Deck, 12);
        Assert.True(outcome.Ready!());
    }

    [Fact]
    public void A_save_the_library_does_not_confirm_in_time_says_so()
    {
        var outcome = Invoke("set_memory_cue", """{"deck":2}""", App(_newCue));

        Assert.False(_harness.Finish(outcome, ready: false).IsError);
        Assert.Equal(["deck:1:the memory cue shows on the deck, but the library has not confirmed it yet; read get_state for its id"],
            _replies.Calls);
    }

    [Fact]
    public void A_save_whose_track_left_the_deck_is_an_error()
    {
        var outcome = Invoke("set_memory_cue", """{"deck":2}""", App(_newCue));
        Points();

        Assert.True(_harness.Finish(outcome, ready: false).IsError);
        Assert.Equal(["error:the memory cue is no longer on deck 2; was its track replaced?"], _replies.Calls);
    }

    [Fact]
    public void A_cue_the_app_did_not_save_is_reported()
    {
        Points(_cue);

        Assert.True(Invoke("set_memory_cue", """{"deck":2,"name":"x"}""").Result!.IsError);

        Assert.IsType<AddMarker>(Assert.Single(_sender.Sent));
        Assert.Equal(["error:the app saved nothing: this spot may already have a memory cue, or the track's cues are not ready yet"],
            _replies.Calls);
    }

    [Fact]
    public void A_loop_the_app_did_not_save_is_reported()
    {
        Points(_loop);
        RunLoop(80, 84);

        Assert.True(Invoke("set_saved_loop", """{"deck":2}""").Result!.IsError);

        Assert.Equal(["error:the app saved nothing: this loop may already be saved, or the track's cues are not ready yet"], _replies.Calls);
    }

    [Fact]
    public void Set_memory_cue_while_looping_is_refused()
    {
        RunLoop(80, 84);

        AssertRefused(Invoke("set_memory_cue", """{"deck":2}"""),
            "deck 2 is looping, so this would save the loop; use set_saved_loop for that, or exit_loop first");
    }

    [Fact]
    public void Set_saved_loop_with_no_loop_running_is_refused() =>
        AssertRefused(Invoke("set_saved_loop", """{"deck":2}"""), "deck 2 has no loop running; use set_loop first");

    [Theory]
    [InlineData("set_memory_cue", "")]
    [InlineData("set_saved_loop", "")]
    [InlineData("edit_memory_cue", "\"id\":7,")]
    public void A_name_over_64_characters_is_refused(string tool, string id)
    {
        Points(_cue);
        if (tool == "set_saved_loop") RunLoop(80, 88);
        var arguments = $$"""{"deck":2,{{id}}"name":"{{new string('n', 65)}}"}""";

        var refusal = Assert.Throws<ToolArgumentException>(() => Invoke(tool, arguments));

        Assert.Equal("name must be 64 characters or fewer", refusal.Message);
        Assert.Empty(_sender.Sent);
    }

    [Theory]
    [InlineData("jump_to_memory_cue", "")]
    [InlineData("edit_memory_cue", ",\"name\":\"x\"")]
    [InlineData("delete_memory_cue", ",\"confirm\":true")]
    public void An_unknown_id_is_refused(string tool, string more)
    {
        Points(_loop);

        AssertRefused(Invoke(tool, $$"""{"deck":2,"id":7{{more}}}"""),
            "deck 2 has no memory cue or saved loop with id 7; get_state lists them");
    }

    [Fact]
    public void Jump_calls_the_memory_cue_and_waits_for_the_playhead()
    {
        Points(_cue, _loop);

        var outcome = Invoke("jump_to_memory_cue", """{"deck":2,"id":7}""");

        Assert.Equal([new CallMemoryPoint(Deck, 7, From("jump_to_memory_cue"))], _sender.Sent);
        Assert.False(outcome.Ready!());
        PlayheadAt(64.01);
        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["deck:1:at memory cue 7"], _replies.Calls);
    }

    [Fact]
    public void Jump_on_a_playing_deck_needs_while_playing()
    {
        Points(_cue);
        _snapshot.Deck(Deck).Play = new DeckPlayStateChanged(Deck, PlayPhase.Playing, false);

        AssertRefused(Invoke("jump_to_memory_cue", """{"deck":2,"id":7}"""),
            "deck 2 is playing and a jump would cut what is heard; call it again with while_playing: true");

        var outcome = Invoke("jump_to_memory_cue", """{"deck":2,"id":7,"while_playing":true}""");
        Assert.IsType<CallMemoryPoint>(Assert.Single(_sender.Sent));
        PlayheadAt(64.2);   // it has played on since the seek
        Assert.True(outcome.Ready!());
        PlayheadAt(90);
        Assert.False(outcome.Ready!());
    }

    [Fact]
    public void A_jump_that_never_lands_is_reported()
    {
        Points(_cue);

        var outcome = Invoke("jump_to_memory_cue", """{"deck":2,"id":7}""");

        Assert.Equal(TimeSpan.FromSeconds(new McpOptions().SeekWaitSeconds), outcome.Timeout);
        Assert.True(_harness.Finish(outcome, ready: false).IsError);
        Assert.Equal(["error:the playhead did not reach memory cue 7 within 1 s"], _replies.Calls);
    }

    [Fact]
    public void A_jump_to_a_saved_loop_lands_anywhere_inside_it_once_it_runs()
    {
        Points(_loop);

        var outcome = Invoke("jump_to_memory_cue", """{"deck":2,"id":9}""");

        PlayheadAt(79);
        Assert.False(outcome.Ready!());
        PlayheadAt(83.5);
        Assert.True(outcome.Ready!());
        PlayheadAt(84.5);
        Assert.False(outcome.Ready!());
        RunLoop(80.00001, 83.99999);   // whole samples
        PlayheadAt(83.5);
        Assert.False(_harness.Finish(outcome).IsError);
        Assert.Equal(["deck:1:at saved loop 9, looping"], _replies.Calls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_saved_loop_that_did_not_start_is_reported(bool anotherRuns)
    {
        Points(_loop);
        if (anotherRuns) RunLoop(80, 88);

        var outcome = Invoke("jump_to_memory_cue", """{"deck":2,"id":9}""");

        PlayheadAt(80);
        Assert.True(_harness.Finish(outcome).IsError);
        Assert.Equal(["error:the playhead moved to saved loop 9 but the loop did not start; loops need the track's stems, which may not be loaded yet"],
            _replies.Calls);
    }

    [Theory]
    [InlineData("\"name\":\"Break\"", "Break", CueColour.Orange)]
    [InlineData("\"colour\":\"green\"", "Hook", CueColour.Green)]
    [InlineData("\"name\":\"\"", null, CueColour.Orange)]
    [InlineData("\"name\":\"Break\",\"colour\":\"green\"", "Break", CueColour.Green)]
    public void Edit_changes_the_name_and_colour_and_keeps_the_place_and_the_star(string given, string? name, CueColour colour)
    {
        Points(_cue, _loop);

        var outcome = Invoke("edit_memory_cue", $$"""{"deck":2,"id":9,{{given}}}""");

        Assert.Equal([new UpdateMemoryPoint(Deck, new MemoryPoint(9, 80, 84, colour, name, true), From("edit_memory_cue"))], _sender.Sent);
        _harness.Finish(outcome);
        Assert.Equal(["deck:1:saved loop 9 changed"], _replies.Calls);
    }

    [Fact]
    public void Edit_with_neither_name_nor_colour_is_refused()
    {
        Points(_cue);

        var refusal = Assert.Throws<ToolArgumentException>(() => Invoke("edit_memory_cue", """{"deck":2,"id":7}"""));

        Assert.Equal("give a name, a colour or both", refusal.Message);
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void Delete_without_confirm_is_refused()
    {
        Points(_cue);

        AssertRefused(Invoke("delete_memory_cue", """{"deck":2,"id":7}"""),
            "delete_memory_cue removes the saved cue from the library; call it again with confirm: true");
    }

    [Theory]
    [InlineData(7, "memory cue 7 deleted")]
    [InlineData(9, "saved loop 9 deleted")]
    public void Delete_with_confirm_sends_DeleteMemoryPoint(int id, string note)
    {
        Points(_cue, _loop);

        var outcome = Invoke("delete_memory_cue", $$"""{"deck":2,"id":{{id}},"confirm":true}""");

        Assert.Equal([new DeleteMemoryPoint(Deck, id, From("delete_memory_cue"))], _sender.Sent);
        _harness.Finish(outcome);
        Assert.Equal([$"deck:1:{note}"], _replies.Calls);
    }

    private MemorySavingCommandSender App(MemoryPoint saves) => new(_sender, _snapshot, saves);

    private ToolOutcome Invoke(string tool, string arguments, ICommandSender? sender = null) =>
        new CueToolsFactory(sender ?? _sender, _snapshot, _replies, Options.Create(new McpOptions())).Create()
            .Single(candidate => candidate.Descriptor.Name == tool).Invoke(_harness.Args(arguments));

    private void AssertRefused(ToolOutcome outcome, string message)
    {
        Assert.True(outcome.Result!.IsError);
        Assert.Empty(_sender.Sent);
        Assert.Equal([$"error:{message}"], _replies.Calls);
    }

    private Origin From(string tool) => new(InterfaceIds.Mcp, tool, "call", Deck);

    private void Points(params MemoryPoint[] points) => _snapshot.Deck(Deck).MemoryPoints = points;

    private void PlayheadAt(double seconds) =>
        _snapshot.Deck(Deck).Frame = new DeckFrame(Deck, seconds / 300, seconds, 1, false, false, -1);

    private void RunLoop(double start, double end) => _snapshot.Deck(Deck).Loop = new DeckLoopChanged(Deck, true, start, end);
}
