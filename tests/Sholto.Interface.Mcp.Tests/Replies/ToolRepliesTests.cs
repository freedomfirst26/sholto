using System.Text.Json;
using Sholto.Data.Analysis;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Library;
using Sholto.Data.Loading;
using Sholto.Data.Mixer;
using Sholto.Data.Transitions;
using Sholto.Interface.Mcp.Replies;
using Sholto.Interface.Mcp.Tests.Doubles;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.Replies;

/// <summary>The JSON Claude sees.</summary>
public sealed class ToolRepliesTests
{
    private readonly FakeAppSnapshot _snapshot = new();
    private readonly ToolReplies _replies;

    public ToolRepliesTests() => _replies = new ToolReplies(_snapshot);

    [Fact]
    public void Deck_numbers_and_pads_are_shown_from_one()
    {
        _snapshot.Deck(1).HotCues = [new HotCue(0, 12.5, CueColour.Green)];

        var deck = Json(_replies.Deck(1)).GetProperty("deck");

        Assert.Equal(2, deck.GetProperty("deck").GetInt32());
        var cue = deck.GetProperty("hot_cues")[0];
        Assert.Equal(1, cue.GetProperty("pad").GetInt32());
        Assert.Equal(12.5, cue.GetProperty("seconds").GetDouble());
        Assert.Equal("green", cue.GetProperty("colour").GetString());
        Assert.Equal("play", cue.GetProperty("mode").GetString());
        Assert.Equal(JsonValueKind.Null, cue.GetProperty("name").ValueKind);
    }

    [Fact]
    public void Memory_cues_and_saved_loops_are_listed_apart_with_their_ids()
    {
        _snapshot.Deck(1).MemoryPoints =
        [
            new MemoryPoint(7, 12.5, null, CueColour.Red, "Vocals", false),
            new MemoryPoint(9, 20, 24, CueColour.Orange, null, true),
        ];

        var deck = Json(_replies.Deck(1)).GetProperty("deck");

        Assert.Equal("""[{"id":7,"seconds":12.5,"name":"Vocals","colour":"red"}]""", deck.GetProperty("memory_cues").GetRawText());
        Assert.Equal("""[{"id":9,"start_seconds":20,"end_seconds":24,"name":null,"colour":"orange","active":true}]""",
            deck.GetProperty("saved_loops").GetRawText());
        var empty = Json(_replies.Deck(0)).GetProperty("deck");
        Assert.Equal(0, empty.GetProperty("memory_cues").GetArrayLength());
        Assert.Equal(0, empty.GetProperty("saved_loops").GetArrayLength());
    }

    [Fact]
    public void A_playing_loaded_deck_reports_track_position_and_tempo()
    {
        var state = _snapshot.Deck(0);
        state.Content = new DeckContentChanged(0, new DeckTrack("/m/a.flac", "Café & Co", "X", TimeSpan.FromMinutes(5)),
            DeckLoadState.Loaded, true, new DeckAnalysis(null, 128, [], [], null, true, new KeyRef(0, true)));
        state.Play = new DeckPlayStateChanged(0, PlayPhase.Playing, false);
        state.Frame = new DeckFrame(0, 0.2, 60.12345, 1, false, false, -1);
        state.Tempo = new DeckTempoChanged(0, 128, 1, 130.5, 1.02, 0.06, true, false);

        var result = _replies.Deck(0);
        var deck = Json(result).GetProperty("deck");

        Assert.False(result.IsError);
        Assert.Contains("Café & Co", result.Json);
        Assert.True(deck.GetProperty("loaded").GetBoolean());
        Assert.Equal("loaded", deck.GetProperty("load_state").GetString());
        Assert.Equal("Café & Co", deck.GetProperty("track").GetProperty("title").GetString());
        Assert.Equal(300, deck.GetProperty("track").GetProperty("duration_seconds").GetDouble());
        Assert.True(deck.GetProperty("playing").GetBoolean());
        Assert.Equal(60.123, deck.GetProperty("position_seconds").GetDouble());
        Assert.Equal(130.5, deck.GetProperty("bpm").GetDouble());
        Assert.Equal(6, deck.GetProperty("tempo_range_percent").GetDouble());
        Assert.Equal("8B", deck.GetProperty("key").GetString());
        Assert.True(deck.GetProperty("stems").GetProperty("ready").GetBoolean());
        Assert.Equal(JsonValueKind.Null, deck.GetProperty("bar").ValueKind);
    }

    [Fact]
    public void Sections_carry_their_start_in_seconds()
    {
        _snapshot.Deck(0).Sections = new DeckSectionsChanged(0, [new DeckSection(DeckSectionKind.Drop, 16, 8)],
            new DeckPhraseGrid(0, 8), 0.5, 2.0, 100);
        _snapshot.Deck(0).Frame = new DeckFrame(0, 0, 4.5, 1, false, false, -1);

        var deck = Json(_replies.Deck(0)).GetProperty("deck");

        var section = deck.GetProperty("sections")[0];
        Assert.Equal("drop", section.GetProperty("kind").GetString());
        Assert.Equal(16, section.GetProperty("start_bar").GetInt32());
        Assert.Equal(8, section.GetProperty("bars").GetInt32());
        Assert.Equal(32.5, section.GetProperty("start_seconds").GetDouble());
        Assert.Equal(2, deck.GetProperty("bar").GetDouble());
    }

    [Fact]
    public void Before_the_first_downbeat_the_bar_is_negative()
    {
        _snapshot.Deck(0).Sections = new DeckSectionsChanged(0, [], new DeckPhraseGrid(0, 8), 0.5, 2.0, 100);
        _snapshot.Deck(0).Frame = new DeckFrame(0, 0, 0, 1, false, false, -1);

        Assert.Equal(-0.25, Json(_replies.Deck(0)).GetProperty("deck").GetProperty("bar").GetDouble());
    }

    [Fact]
    public void Eq_and_filter_are_null_until_the_app_announces_them()
    {
        var before = Json(_replies.Deck(0)).GetProperty("deck");
        Assert.Equal(JsonValueKind.Null, before.GetProperty("eq").GetProperty("mid").ValueKind);
        Assert.Equal(JsonValueKind.Null, before.GetProperty("filter").ValueKind);

        _snapshot.Deck(0).Channel = new DeckChannelChanged(0, 0.1, 0.7, 0.9, 0.3, 0.6);

        var deck = Json(_replies.Deck(0)).GetProperty("deck");
        Assert.Equal("""{"low":0.1,"mid":0.7,"high":0.9}""", deck.GetProperty("eq").GetRawText());
        Assert.Equal(0.3, deck.GetProperty("filter").GetDouble());
    }

    [Fact]
    public void A_note_comes_first()
    {
        var reply = Json(_replies.Deck(0, "playing"));

        Assert.Equal(["note", "deck", "mixer"], reply.EnumerateObject().Select(member => member.Name));
        Assert.Equal("playing", reply.GetProperty("note").GetString());
    }

    [Fact]
    public void An_error_is_marked_and_escaped()
    {
        var result = _replies.Error("no \"x\"");

        Assert.True(result.IsError);
        Assert.Equal("no \"x\"", Json(result).GetProperty("error").GetString());
    }

    [Fact]
    public void State_has_every_top_level_member()
    {
        var state = Json(_replies.State());

        Assert.Equal(["ready", "decks", "mixer", "transition", "load_confirm", "library", "recording"],
            state.EnumerateObject().Select(member => member.Name));
        Assert.Equal(2, state.GetProperty("decks").GetArrayLength());
    }

    [Fact]
    public void Mixer_effects_and_transition_each_answer_alone()
    {
        _snapshot.Mix.Crossfader = new CrossfaderChanged(0.25);

        Assert.Equal("""{"mixer":{"crossfader":0.25,"magnet":"off"}}""", _replies.Mixer().Json);
        Assert.Equal("transition", Assert.Single(Json(_replies.Transition()).EnumerateObject()).Name);
    }

    [Fact]
    public void Transition_and_load_confirm_name_their_decks_only_while_there_is_one()
    {
        var idle = Json(_replies.State());
        Assert.Equal(JsonValueKind.Null, idle.GetProperty("transition").GetProperty("to_deck").ValueKind);
        Assert.Equal(JsonValueKind.Null, idle.GetProperty("load_confirm").GetProperty("deck").ValueKind);

        _snapshot.Mix.Transition = new TransitionChanged(TransitionStage.Armed, 0, 1, 32, 0, 16, 4, 0, false, TransitionRefusal.None);
        _snapshot.Mix.LoadConfirm = new LoadConfirmPending(true, 0, "In", "Out", 60);

        var busy = Json(_replies.State());
        Assert.Equal("armed", busy.GetProperty("transition").GetProperty("stage").GetString());
        Assert.Equal(1, busy.GetProperty("transition").GetProperty("from_deck").GetInt32());
        Assert.Equal(2, busy.GetProperty("transition").GetProperty("to_deck").GetInt32());
        Assert.Equal(1, busy.GetProperty("load_confirm").GetProperty("deck").GetInt32());
        Assert.Equal("In", busy.GetProperty("load_confirm").GetProperty("incoming").GetString());
    }

    [Theory]
    [InlineData(TransitionStage.Armed, "in")]
    [InlineData(TransitionStage.PreRoll, "in")]
    [InlineData(TransitionStage.Running, "out")]
    [InlineData(TransitionStage.Done, null)]
    public void Transition_says_its_length_and_which_marker_it_counts_to(TransitionStage stage, string? marker)
    {
        _snapshot.Mix.Transition = new TransitionChanged(stage, 0, 1, 32, 0, 16, 4, 0, false, TransitionRefusal.None);

        var transition = Json(_replies.Transition()).GetProperty("transition");

        Assert.Equal(16, transition.GetProperty("length_bars").GetInt32());
        Assert.Equal(marker, transition.GetProperty("next_marker").GetString());
        Assert.Equal(4, transition.GetProperty("bars_to_go").GetInt32());
    }

    [Fact]
    public void A_number_JSON_cannot_carry_is_null()
    {
        _snapshot.Deck(0).Tempo = new DeckTempoChanged(0, double.NaN, 1, double.PositiveInfinity, 1, 0.06, false, false);

        var deck = Json(_replies.Deck(0)).GetProperty("deck");

        Assert.Equal(JsonValueKind.Null, deck.GetProperty("bpm").ValueKind);
        Assert.Equal(JsonValueKind.Null, deck.GetProperty("source_bpm").ValueKind);
    }

    [Fact]
    public void Body_wraps_the_members_in_one_object()
    {
        var result = _replies.Body(json => json.WriteNumber("n", 1));

        Assert.False(result.IsError);
        Assert.Equal("""{"n":1}""", result.Json);
    }

    [Fact]
    public void A_never_published_snapshot_renders()
    {
        var deck = Json(_replies.State()).GetProperty("decks")[0];

        Assert.Equal(JsonValueKind.Array, deck.GetProperty("sections").ValueKind);
        Assert.Equal(0, deck.GetProperty("sections").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, deck.GetProperty("track").ValueKind);
        Assert.Equal("idle", deck.GetProperty("load_state").GetString());
    }

    private JsonElement Json(ToolResult result)
    {
        using var document = JsonDocument.Parse(result.Json);
        return document.RootElement.Clone();
    }
}
