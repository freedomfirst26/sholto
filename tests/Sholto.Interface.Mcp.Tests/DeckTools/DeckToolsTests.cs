using System.Text.Json;
using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
using Sholto.Interface.Mcp.DeckTools;
using Sholto.Interface.Mcp.Tests.Doubles;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.DeckTools;

/// <summary>play, pause, seek, set_tempo and sync: what each sends, refuses and waits for.</summary>
public sealed class DeckToolsTests
{
    private readonly RecordingCommandSender _sender = new();
    private readonly FakeAppSnapshot _snapshot = new();
    private readonly RecordingToolReplies _replies = new();
    private readonly ToolHarness _harness = new();
    private readonly IReadOnlyList<IMcpTool> _tools;

    public DeckToolsTests() =>
        _tools = new DeckToolsFactory(_sender, _snapshot, _replies, Options.Create(new McpOptions())).Create();

    // ---- play and pause ------------------------------------------------------------------------

    [Fact]
    public void Play_on_a_stopped_loaded_deck_sends_one_TogglePlay_from_mcp_and_waits_for_playing()
    {
        Load(1);

        var outcome = Call("play", """{"deck":2}""");

        var sent = Assert.IsType<TogglePlay>(Assert.Single(_sender.Sent));
        Assert.Equal(1, sent.Deck);
        Assert.Equal(new Origin(InterfaceIds.Mcp, "play", "call", 1), sent.Origin);
        Assert.Equal(TimeSpan.FromSeconds(3), outcome.Timeout);
        Assert.False(outcome.Ready!());
        SetPhase(1, PlayPhase.Playing);
        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["deck:1:playing"], _replies.Calls);
    }

    [Theory]
    [InlineData(PlayPhase.Playing)]
    [InlineData(PlayPhase.Ending)]
    public void Play_while_playing_is_a_no_op(PlayPhase phase)
    {
        Load(1);
        SetPhase(1, phase);

        var outcome = Call("play", """{"deck":2}""");

        Assert.Empty(_sender.Sent);
        Assert.Equal(["deck:1:already playing"], _replies.Calls);
        Assert.NotNull(outcome.Result);
    }

    [Fact]
    public void Play_near_the_end_of_the_track_counts_as_playing()
    {
        Load(1);

        var outcome = Call("play", """{"deck":2}""");
        SetPhase(1, PlayPhase.Ending);

        Assert.True(outcome.Ready!());
    }

    [Fact]
    public void Play_on_an_empty_deck_is_refused()
    {
        Call("play", """{"deck":2}""");

        AssertRefused("deck 2 has no track loaded");
    }

    [Fact]
    public void Play_that_never_starts_reports_it()
    {
        Load(1);

        _harness.Finish(Call("play", """{"deck":2}"""), ready: false);

        Assert.Equal(["error:deck 2 did not start playing within 3 s"], _replies.Calls);
    }

    [Fact]
    public void Pause_while_stopped_is_a_no_op()
    {
        Load(0);

        var outcome = Call("pause", """{"deck":1}""");

        Assert.Empty(_sender.Sent);
        Assert.Equal(["deck:0:already paused"], _replies.Calls);
        Assert.NotNull(outcome.Result);
    }

    [Theory]
    [InlineData(PlayPhase.Playing)]
    [InlineData(PlayPhase.Ending)]
    public void Pause_sends_one_TogglePlay_and_waits_for_stopped(PlayPhase phase)
    {
        Load(0);
        SetPhase(0, phase);

        var outcome = Call("pause", """{"deck":1}""");

        Assert.Equal(new TogglePlay(0, new Origin(InterfaceIds.Mcp, "pause", "call", 0)), Assert.Single(_sender.Sent));
        Assert.False(outcome.Ready!());
        SetPhase(0, PlayPhase.Stopped);
        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["deck:0:paused"], _replies.Calls);
    }

    [Fact]
    public void Pause_that_never_stops_reports_it()
    {
        Load(0);
        SetPhase(0, PlayPhase.Playing);

        _harness.Finish(Call("pause", """{"deck":1}"""), ready: false);

        Assert.Equal(["error:deck 1 did not stop within 3 s"], _replies.Calls);
    }

    // ---- seek ----------------------------------------------------------------------------------

    [Fact]
    public void Seek_by_seconds_sends_SeekDeck()
    {
        Load(0);

        var outcome = Call("seek", """{"deck":1,"seconds":64.5}""");

        Assert.Equal(new SeekDeck(0, 64.5, new Origin(InterfaceIds.Mcp, "seek", "call", 0)), Assert.Single(_sender.Sent));
        Assert.False(outcome.Ready!());
        SetPlayhead(0, 64.52);
        Assert.True(outcome.Ready!());
        SetPlayhead(0, 64.6);
        Assert.False(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["deck:0:at 64.5 s"], _replies.Calls);
    }

    [Fact]
    public void Seek_that_never_lands_reports_it()
    {
        Load(0);

        _harness.Finish(Call("seek", """{"deck":1,"seconds":64.5}"""), ready: false);

        Assert.Equal(["error:deck 1 did not reach 64.5 s"], _replies.Calls);
    }

    [Fact]
    public void Seek_by_bar_uses_the_bar_grid()
    {
        Load(0);
        _snapshot.Deck(0).Sections = new DeckSectionsChanged(0, [], default!, 0.5, 2.0, 150);

        Call("seek", """{"deck":1,"bar":16}""");

        Assert.Equal(32.5, Assert.IsType<SeekDeck>(Assert.Single(_sender.Sent)).Seconds);
    }

    [Fact]
    public void Seek_past_the_end_is_clamped_to_the_duration()
    {
        Load(0);

        Call("seek", """{"deck":1,"seconds":900}""");

        Assert.Equal(300, Assert.IsType<SeekDeck>(Assert.Single(_sender.Sent)).Seconds);
    }

    [Fact]
    public void Seek_with_no_known_duration_is_left_to_the_app_to_clamp()
    {
        Load(0, TimeSpan.Zero);

        Call("seek", """{"deck":1,"seconds":64.5}""");

        Assert.Equal(64.5, Assert.IsType<SeekDeck>(Assert.Single(_sender.Sent)).Seconds);
    }

    [Theory]
    [InlineData("""{"deck":1}""")]
    [InlineData("""{"deck":1,"seconds":10,"bar":4}""")]
    public void Seek_with_both_or_neither_is_refused(string arguments)
    {
        Load(0);

        var refusal = Assert.Throws<ToolArgumentException>(() => Call("seek", arguments));

        Assert.Equal("give exactly one of seconds or bar", refusal.Message);
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void Seek_on_an_empty_deck_is_refused()
    {
        Call("seek", """{"deck":1,"seconds":10}""");

        AssertRefused("deck 1 has no track loaded");
    }

    [Fact]
    public void Seek_by_bar_without_a_grid_is_refused()
    {
        Load(0);

        Call("seek", """{"deck":1,"bar":4}""");

        AssertRefused("deck 1 has no beat grid yet");
    }

    [Fact]
    public void Seek_on_a_playing_deck_needs_while_playing()
    {
        Load(0);
        SetPhase(0, PlayPhase.Playing);

        Call("seek", """{"deck":1,"seconds":10}""");
        AssertRefused("deck 1 is playing; pass while_playing: true to move the audible playhead");

        var outcome = Call("seek", """{"deck":1,"seconds":10,"while_playing":true}""");
        Assert.IsType<SeekDeck>(Assert.Single(_sender.Sent));
        SetPlayhead(0, 9.9);
        Assert.False(outcome.Ready!());
        SetPlayhead(0, 10.6);   // it has played on since it landed
        Assert.True(outcome.Ready!());
        SetPlayhead(0, 11.2);
        Assert.False(outcome.Ready!());
    }

    // ---- set_tempo -----------------------------------------------------------------------------

    [Fact]
    public void Set_tempo_sends_the_BPM_asked_for()
    {
        SetTempo(0, effectiveBpm: 120);

        var outcome = Call("set_tempo", """{"deck":1,"bpm":126}""");

        Assert.Equal(new SetTempoBpm(0, 126, new Origin(InterfaceIds.Mcp, "set_tempo", "call", 0)), Assert.Single(_sender.Sent));
        SetTempo(0, effectiveBpm: 126, speed: 1.05);
        _harness.Finish(outcome);
        Assert.Equal(["deck:0:tempo set"], _replies.Calls);
    }

    [Fact]
    public void Set_tempo_measures_the_range_from_the_middle_of_the_fader_when_the_deck_is_already_shifted()
    {
        SetTempo(0, effectiveBpm: 126, speed: 1.05);

        Call("set_tempo", """{"deck":1,"bpm":114}""");

        Assert.Equal(114, SentBpm());
    }

    [Fact]
    public void Set_tempo_aims_at_the_BPM_the_deck_shows_when_its_BPM_is_halved()
    {
        // The app's figures for a halved 120 BPM track: half speed, and the multiplier counted again in the BPM.
        SetTempo(0, effectiveBpm: 30, speed: 0.5, multiplier: 0.5);

        Call("set_tempo", """{"deck":1,"bpm":31.5}""");

        Assert.Equal(31.5, SentBpm());
    }

    [Fact]
    public void Set_tempo_without_a_live_BPM_uses_the_analysed_one()
    {
        SetTempo(0, effectiveBpm: 0, speed: 0);

        Call("set_tempo", """{"deck":1,"bpm":126}""");

        Assert.Equal(126, SentBpm());
    }

    [Theory]
    [InlineData("""{"deck":1,"bpm":108}""", 108)]
    [InlineData("""{"deck":1,"bpm":132}""", 132)]
    public void Set_tempo_reaches_both_ends_of_the_range(string arguments, double bpm)
    {
        SetTempo(0, effectiveBpm: 120);

        Call("set_tempo", arguments);

        Assert.Equal(bpm, SentBpm());
    }

    [Fact]
    public void Set_tempo_outside_the_range_is_refused()
    {
        SetTempo(0, effectiveBpm: 120);

        Call("set_tempo", """{"deck":1,"bpm":140}""");

        AssertRefused("140.00 BPM is outside deck 1's tempo range (108.00 to 132.00 BPM)");
    }

    [Fact]
    public void Set_tempo_without_an_analysed_tempo_is_refused()
    {
        Load(0);

        Call("set_tempo", """{"deck":1,"bpm":126}""");

        AssertRefused("deck 1 has no analysed tempo yet");
    }

    [Fact]
    public void Set_tempo_that_did_not_take_says_where_the_deck_stayed()
    {
        SetTempo(0, effectiveBpm: 120);

        _harness.Finish(Call("set_tempo", """{"deck":1,"bpm":126}"""));

        Assert.Equal(["error:deck 1 stayed at 120.00 BPM"], _replies.Calls);
    }

    [Theory]
    [InlineData(TransitionStage.Armed, "deck 2 is queued to come in on deck 1 and will take its tempo: cancel the transition first, or set deck 1's tempo")]
    [InlineData(TransitionStage.PreRoll, "deck 2 is queued to come in on deck 1 and will take its tempo: cancel the transition first, or set deck 1's tempo")]
    [InlineData(TransitionStage.Running, "deck 2 is coming in on deck 1 and takes its tempo: wait for the transition to finish, or set deck 1's tempo")]
    public void Set_tempo_is_refused_on_the_deck_a_transition_brings_in(TransitionStage stage, string why)
    {
        SetTempo(1, effectiveBpm: 120);
        SetTransition(stage, toDeck: 1);

        Call("set_tempo", """{"deck":2,"bpm":126}""");

        AssertRefused(why);
    }

    [Theory]
    [InlineData(TransitionStage.Armed)]
    [InlineData(TransitionStage.PreRoll)]
    [InlineData(TransitionStage.Running)]
    public void Set_tempo_is_allowed_on_the_deck_a_transition_takes_out(TransitionStage stage)
    {
        SetTempo(0, effectiveBpm: 120);
        SetTransition(stage, toDeck: 1);

        Call("set_tempo", """{"deck":1,"bpm":126}""");

        Assert.Equal(126, SentBpm());
    }

    [Theory]
    [InlineData(TransitionStage.Idle)]
    [InlineData(TransitionStage.Done)]
    [InlineData(TransitionStage.Cancelled)]
    [InlineData(TransitionStage.Refused)]
    public void Set_tempo_is_allowed_when_no_transition_is_under_way(TransitionStage stage)
    {
        SetTempo(1, effectiveBpm: 120);
        SetTransition(stage, toDeck: 1);

        Call("set_tempo", """{"deck":2,"bpm":126}""");

        Assert.Equal(126, SentBpm());
    }

    // ---- sync ----------------------------------------------------------------------------------

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Sync_needs_both_decks_analysed(int analysed)
    {
        SetTempo(analysed, effectiveBpm: 120);

        Call("sync", """{"deck":2}""");

        AssertRefused("both decks need a loaded, analysed track to sync");
    }

    [Fact]
    public void Sync_sends_SyncDeck()
    {
        SetTempo(0, effectiveBpm: 120);
        SetTempo(1, effectiveBpm: 124);

        var outcome = Call("sync", """{"deck":2}""");

        Assert.Equal(new SyncDeck(1, new Origin(InterfaceIds.Mcp, "sync", "call", 1)), Assert.Single(_sender.Sent));
        _harness.Finish(outcome);
        Assert.Equal(["deck:1"], _replies.Calls);
    }

    // ---- all -----------------------------------------------------------------------------------

    [Fact]
    public void Every_tool_has_a_schema_that_parses()
    {
        Assert.Equal(["play", "pause", "seek", "set_tempo", "sync"], _tools.Select(tool => tool.Descriptor.Name));
        Assert.All(_tools, tool =>
        {
            using var schema = JsonDocument.Parse(tool.Descriptor.InputSchema);
            Assert.Equal("object", schema.RootElement.GetProperty("type").GetString());
            Assert.Matches("^[a-z_]+$", tool.Descriptor.Name);
            Assert.NotEmpty(tool.Descriptor.Description);
        });
    }

    private ToolOutcome Call(string tool, string arguments) =>
        _tools.Single(candidate => candidate.Descriptor.Name == tool).Invoke(_harness.Args(arguments));

    private void AssertRefused(string message)
    {
        Assert.Empty(_sender.Sent);
        Assert.Equal([$"error:{message}"], _replies.Calls);
    }

    private double SentBpm() => Assert.IsType<SetTempoBpm>(Assert.Single(_sender.Sent)).Bpm;

    private void SetTransition(TransitionStage stage, int toDeck) =>
        _snapshot.Mix.Transition = new TransitionChanged(stage, 1 - toDeck, toDeck, 0, 0, 0, 0, 0, false, TransitionRefusal.None);

    private void Load(int deck, TimeSpan? duration = null) =>
        _snapshot.Deck(deck).Content = new DeckContentChanged(deck,
            new DeckTrack("/m/a.flac", "A", "X", duration ?? TimeSpan.FromMinutes(5)), DeckLoadState.Loaded, true, null);

    private void SetPhase(int deck, PlayPhase phase) =>
        _snapshot.Deck(deck).Play = new DeckPlayStateChanged(deck, phase, false);

    private void SetPlayhead(int deck, double seconds) =>
        _snapshot.Deck(deck).Frame = new DeckFrame(deck, 0, seconds, 1, false, false, -1);

    /// <summary>A 120 BPM track with a 10 % fader.</summary>
    private void SetTempo(int deck, double effectiveBpm, double speed = 1, double multiplier = 1) =>
        _snapshot.Deck(deck).Tempo = new DeckTempoChanged(deck, 120, multiplier, effectiveBpm, speed, 0.10, false, false);
}
