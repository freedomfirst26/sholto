using System.Text.Json;
using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Library;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Data.Tracklist;
using Sholto.Interface.Mcp.LibraryTools;
using Sholto.Interface.Mcp.Tests.Doubles;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Tests.LibraryTools;

/// <summary>What each library and load tool asks for, sends, refuses and answers.</summary>
public sealed class LibraryToolsTests
{
    private const string Path = "/m/a.flac";
    private const string TrackId = "0b8f6a52-6f0e-4a55-9d0c-3f1f0a4b7c11";

    private readonly RecordingCommandSender _sender = new();
    private readonly ScriptedQueryAsker _asker = new();
    private readonly FakeAppSnapshot _snapshot = new();
    private readonly RecordingToolReplies _replies = new();
    private readonly ToolHarness _harness = new();
    private readonly IReadOnlyList<IMcpTool> _tools;

    public LibraryToolsTests()
    {
        _tools = new LibraryToolsFactory(_sender, _asker, _snapshot, _replies, Options.Create(new McpOptions()), setLists: true).Create();
        _asker.Answers[typeof(SuggestLoadTarget)] = 1;
        Script(Row(new TrackSummary(Path, "A", "X", TimeSpan.FromMinutes(5))));
    }

    [Fact]
    public void The_factory_makes_the_six_tools() =>
        Assert.Equal(["search_library", "load_track", "undo_load", "set_track_rating", "add_track_tag", "remove_track_tag"],
            _tools.Select(tool => tool.Descriptor.Name));

    [Fact]
    public void Search_asks_RankTracks_for_the_named_deck()
    {
        Invoke("search_library", """{"query":"daft","for_deck":2}""");

        var asked = Assert.IsType<RankTracks>(Assert.Single(_asker.Asked));
        Assert.Equal("daft", asked.Query);
        Assert.Equal(1, asked.TargetDeck);
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void Search_without_a_deck_asks_for_the_suggested_one()
    {
        Invoke("search_library", "{}");

        Assert.IsType<SuggestLoadTarget>(_asker.Asked[0]);
        var asked = Assert.IsType<RankTracks>(_asker.Asked[1]);
        Assert.Equal("", asked.Query);
        Assert.Equal(1, asked.TargetDeck);
    }

    [Fact]
    public void Search_returns_rows_with_path_id_tempo_and_key()
    {
        var key = new KeyRef(9, false);
        Script(Row(new TrackSummary(Path, "A", "X", TimeSpan.FromMinutes(5))
        {
            Bpm = 126, MusicalKey = key, TrackId = Guid.Parse(TrackId), Tags = ["techno"], Rating = 4, StemsReady = true,
        }) with { Fit = FitLevel.Good, TempoDeltaPercent = 1.5 });

        var outcome = Invoke("search_library", """{"for_deck":2}""");
        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);

        var body = Body();
        Assert.Equal(2, body.GetProperty("for_deck").GetInt32());
        Assert.Equal(1, body.GetProperty("found").GetInt32());
        Assert.Equal(1, body.GetProperty("shown").GetInt32());
        var track = body.GetProperty("tracks")[0];
        Assert.Equal(Path, track.GetProperty("file_path").GetString());
        Assert.Equal(TrackId, track.GetProperty("track_id").GetString());
        Assert.Equal(126, track.GetProperty("bpm").GetDouble());
        Assert.Equal(key.ToCamelot(), track.GetProperty("key").GetString());
        Assert.Equal(300, track.GetProperty("duration_seconds").GetDouble());
        Assert.Equal("techno", track.GetProperty("tags")[0].GetString());
        Assert.Equal("good", track.GetProperty("fit").GetString());
        Assert.Equal(1.5, track.GetProperty("tempo_delta_percent").GetDouble());
        Assert.True(track.GetProperty("stems_ready").GetBoolean());
        Assert.False(track.GetProperty("played").GetBoolean());
    }

    [Fact]
    public void Search_shows_the_tempo_with_the_half_or_double_choice_applied()
    {
        Script(Row(new TrackSummary(Path, "A", "X", TimeSpan.FromMinutes(5)) { Bpm = 87, BpmMultiplier = 2 }));

        _harness.Finish(Invoke("search_library", "{}"));

        Assert.Equal(174, Body().GetProperty("tracks")[0].GetProperty("bpm").GetDouble());
    }

    [Fact]
    public void Search_writes_null_for_what_is_not_known()
    {
        _harness.Finish(Invoke("search_library", "{}"));

        var body = Body();
        Assert.Equal(JsonValueKind.Null, body.GetProperty("reference_bpm").ValueKind);
        Assert.Equal(JsonValueKind.Null, body.GetProperty("reference_key").ValueKind);
        var track = body.GetProperty("tracks")[0];
        Assert.All(["bpm", "key", "track_id", "tempo_delta_percent"],
            name => Assert.Equal(JsonValueKind.Null, track.GetProperty(name).ValueKind));
    }

    [Fact]
    public void Search_caps_the_rows_at_the_limit()
    {
        Script([.. Enumerable.Range(0, 30).Select(i => Row(new TrackSummary($"/m/{i}.flac", "A", "X", TimeSpan.FromMinutes(5))))]);

        _harness.Finish(Invoke("search_library", "{}"));

        Assert.Equal(10, Body().GetProperty("tracks").GetArrayLength());
        Assert.Equal(10, Body().GetProperty("shown").GetInt32());
        Assert.Equal(30, Body().GetProperty("found").GetInt32());
        var refusal = Assert.Throws<ToolArgumentException>(() => Invoke("search_library", """{"limit":100}"""));
        Assert.Equal("limit must be a whole number from 1 to 50", refusal.Message);
    }

    [Fact]
    public void Search_without_after_track_id_replies_exactly_as_before()
    {
        Script(Row(new TrackSummary(Path, "A", "X", TimeSpan.FromMinutes(5)) { TrackId = Guid.Parse(TrackId) }) with { IsReference = true });

        _harness.Finish(Invoke("search_library", """{"for_deck":2}"""));

        Assert.Equal(
            """{"for_deck":2,"reference_bpm":null,"reference_key":null,"shown":1,"found":1,"tracks":[{"title":"A","artist":"X","bpm":null,"key":null,"duration_seconds":300,"rating":0,"genre":"","tags":[],"file_path":"/m/a.flac","track_id":"0b8f6a52-6f0e-4a55-9d0c-3f1f0a4b7c11","fit":"none","tempo_delta_percent":null,"stems_ready":false,"played":false}]}""",
            _replies.LastBody);
    }

    [Fact]
    public void Search_after_a_song_ranks_against_it_and_leaves_it_out()
    {
        var song = Row(new TrackSummary(Path, "A", "X", TimeSpan.FromMinutes(5)) { TrackId = Guid.Parse(TrackId) }) with { IsReference = true };
        var next = Row(new TrackSummary("/m/b.flac", "B", "X", TimeSpan.FromMinutes(5)));
        _asker.Answers[typeof(RankTracks)] = Task.FromResult(new RankedTracks([next, song], -1, new KeyRef(9, false), 124, true, []));

        _harness.Finish(Invoke("search_library", $$"""{"query":"b","after_track_id":"{{TrackId}}"}"""));

        var asked = Assert.IsType<RankTracks>(Assert.Single(_asker.Asked));
        Assert.Equal("b", asked.Query);
        Assert.Equal(Guid.Parse(TrackId), asked.ReferenceTrackId);
        var body = Body();
        Assert.Equal(TrackId, body.GetProperty("after_track_id").GetString());
        Assert.False(body.TryGetProperty("for_deck", out _));
        Assert.Equal(124, body.GetProperty("reference_bpm").GetDouble());
        Assert.Equal(1, body.GetProperty("found").GetInt32());
        Assert.Equal(1, body.GetProperty("shown").GetInt32());
        Assert.Equal(["B"], body.GetProperty("tracks").EnumerateArray().Select(track => track.GetProperty("title").GetString()));
    }

    [Fact]
    public void Search_after_a_song_the_library_does_not_have_is_an_error()
    {
        _harness.Finish(Invoke("search_library", $$"""{"after_track_id":"{{TrackId}}"}"""));

        Assert.Equal(["error:after_track_id is not a song in the library; use a track_id from search_library"], _replies.Calls);
    }

    [Theory]
    [InlineData("""{"after_track_id":"0b8f6a52-6f0e-4a55-9d0c-3f1f0a4b7c11","for_deck":1}""", "give after_track_id or for_deck, not both")]
    [InlineData("""{"after_track_id":"seven"}""", "after_track_id must be the track_id from search_library")]
    [InlineData("""{"after_track_id":"00000000-0000-0000-0000-000000000000"}""", "after_track_id must be the track_id from search_library")]
    public void Search_after_a_song_refuses_bad_arguments(string arguments, string message)
    {
        var refusal = Assert.Throws<ToolArgumentException>(() => Invoke("search_library", arguments));

        Assert.Equal(message, refusal.Message);
        Assert.Empty(_asker.Asked);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Search_offers_after_track_id_only_with_set_lists_on(bool setLists)
    {
        var search = new LibraryToolsFactory(_sender, _asker, _snapshot, _replies, Options.Create(new McpOptions()), setLists).Create()
            .Single(tool => tool.Descriptor.Name == "search_library").Descriptor;

        var properties = JsonElement.Parse(search.InputSchema).GetProperty("properties").EnumerateObject().Select(property => property.Name);

        string[] expected = setLists ? ["query", "for_deck", "after_track_id", "limit"] : ["query", "for_deck", "limit"];
        Assert.Equal(expected, properties);
        Assert.Equal(setLists, search.Description.Contains("after a given song"));
    }

    [Fact]
    public void A_search_the_app_cannot_answer_is_an_error()
    {
        _asker.Answers[typeof(RankTracks)] = Task.FromResult<RankedTracks>(null!);

        _harness.Finish(Invoke("search_library", "{}"));

        Assert.Equal(["error:the library is not ready to search yet"], _replies.Calls);
    }

    [Fact]
    public void A_search_that_faults_is_an_error()
    {
        _asker.Answers[typeof(RankTracks)] = Task.FromException<RankedTracks>(new InvalidOperationException("no database"));

        var outcome = Invoke("search_library", "{}");

        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["error:the library is not ready to search yet"], _replies.Calls);
    }

    [Fact]
    public void A_search_that_never_finishes_reports_it()
    {
        _asker.Answers[typeof(RankTracks)] = new TaskCompletionSource<RankedTracks>().Task;

        var outcome = Invoke("search_library", "{}");

        Assert.False(outcome.Ready!());
        Assert.Equal(TimeSpan.FromSeconds(10), outcome.Timeout);
        _harness.Finish(outcome, ready: false);
        Assert.Equal(["error:the search did not finish within 10 s"], _replies.Calls);
    }

    [Fact]
    public void Load_sends_LoadTrackIntoDeck_and_clears_the_last_outcome()
    {
        _snapshot.Deck(1).LastLoadAccepted = new LoadAccepted(1, Path, "A", "X");
        _snapshot.Deck(1).LastLoadFailure = new TrackLoadFailed(1, Path, "A");
        _snapshot.Deck(1).LastAlreadyOnDeck = new TrackAlreadyOnDeck(1, Path);

        Load();

        Assert.Equal(new LoadTrackIntoDeck(1, Path, false, From("load_track", 1)), Assert.Single(_sender.Sent));
        Assert.Null(_snapshot.Deck(1).LastLoadAccepted);
        Assert.Null(_snapshot.Deck(1).LastLoadFailure);
        Assert.Null(_snapshot.Deck(1).LastAlreadyOnDeck);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_track_already_on_the_deck_reports_already_loaded_at_once(bool playing)
    {
        if (playing) Playing("A");
        Content(DeckLoadState.Loaded);

        var outcome = Load();
        _snapshot.Deck(1).LastAlreadyOnDeck = new TrackAlreadyOnDeck(1, Path);

        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["deck:1:already loaded"], _replies.Calls);
    }

    [Fact]
    public void A_track_the_deck_is_still_loading_is_waited_for()
    {
        Content(DeckLoadState.Loading);

        var outcome = Load();
        _snapshot.Deck(1).LastAlreadyOnDeck = new TrackAlreadyOnDeck(1, Path);
        Assert.False(outcome.Ready!());

        Content(DeckLoadState.Loaded);
        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["deck:1:already loaded"], _replies.Calls);
    }

    [Fact]
    public void Load_onto_a_playing_deck_is_refused_without_replace_playing()
    {
        Playing("Night Drive");

        _harness.Finish(Load());

        Assert.Empty(_sender.Sent);
        Assert.Equal(["error:deck 2 is playing \"Night Drive\"; pass replace_playing: true to replace it"], _replies.Calls);
    }

    [Fact]
    public void Load_with_replace_playing_sends_the_flag()
    {
        Playing("Night Drive");

        Invoke("load_track", """{"deck":2,"file_path":"/m/a.flac","replace_playing":true}""");

        Assert.Equal(new LoadTrackIntoDeck(1, Path, true, From("load_track", 1)), Assert.Single(_sender.Sent));
    }

    [Fact]
    public void A_load_that_lands_reports_loaded()
    {
        var outcome = Load();
        Accept();
        Content(DeckLoadState.Loaded);

        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["deck:1:loaded"], _replies.Calls);
    }

    [Fact]
    public void A_load_is_not_ready_while_still_loading()
    {
        var outcome = Load();
        Accept();
        Content(DeckLoadState.Loading);

        Assert.False(outcome.Ready!());
        Assert.Equal(TimeSpan.FromSeconds(30), outcome.Timeout);
        _harness.Finish(outcome, ready: false);
        Assert.Equal(["error:the load into deck 2 did not finish within 30 s"], _replies.Calls);
    }

    [Fact]
    public void A_load_the_app_does_not_accept_fails_fast()
    {
        var outcome = Load();

        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["error:Sholto did not accept the load of /m/a.flac"], _replies.Calls);
    }

    [Fact]
    public void A_failed_load_reports_the_path()
    {
        var outcome = Load();
        Accept();
        _snapshot.Deck(1).LastLoadFailure = new TrackLoadFailed(1, Path, "a.flac");

        Assert.True(outcome.Ready!());
        _harness.Finish(outcome);
        Assert.Equal(["error:Sholto could not load /m/a.flac: it is not in the library or could not be decoded"], _replies.Calls);
    }

    [Fact]
    public void Undo_sends_UndoLastLoad()
    {
        var outcome = Invoke("undo_load", "{}");

        Assert.Equal(new UndoLastLoad(From("undo_load")), Assert.Single(_sender.Sent));
        Assert.Null(outcome.Result);
        _harness.Finish(outcome);
        Assert.Equal(["state"], _replies.Calls);
    }

    [Fact]
    public void Rating_sends_SetTrackRating()
    {
        _harness.Finish(Invoke("set_track_rating", """{"file_path":"/m/a.flac","rating":4}"""));

        Assert.Equal(new SetTrackRating(Path, 4, From("set_track_rating")), Assert.Single(_sender.Sent));
        Assert.Equal(Path, Body().GetProperty("file_path").GetString());
        Assert.Equal(4, Body().GetProperty("rating").GetInt32());
    }

    [Fact]
    public void A_rating_of_six_is_refused()
    {
        var refusal = Assert.Throws<ToolArgumentException>(
            () => Invoke("set_track_rating", """{"file_path":"/m/a.flac","rating":6}"""));

        Assert.Equal("rating must be a whole number from 0 to 5", refusal.Message);
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void Add_tag_parses_the_track_id()
    {
        _harness.Finish(Invoke("add_track_tag", $$"""{"track_id":"{{TrackId}}","tag":"peak time"}"""));

        Assert.Equal(new AddTagToTrack(Guid.Parse(TrackId), "peak time", From("add_track_tag")), Assert.Single(_sender.Sent));
        Assert.Equal(TrackId, Body().GetProperty("track_id").GetString());
        Assert.Equal("peak time", Body().GetProperty("tag").GetString());
    }

    [Theory]
    [InlineData("add_track_tag", "seven")]
    [InlineData("remove_track_tag", "seven")]
    [InlineData("add_track_tag", "00000000-0000-0000-0000-000000000000")]
    public void A_track_id_that_is_not_a_guid_is_refused(string tool, string trackId)
    {
        var refusal = Assert.Throws<ToolArgumentException>(
            () => Invoke(tool, $$"""{"track_id":"{{trackId}}","tag":"techno","confirm":true}"""));

        Assert.Equal("track_id must be the track_id from search_library", refusal.Message);
        Assert.Empty(_sender.Sent);
    }

    [Fact]
    public void Remove_tag_without_confirm_sends_nothing()
    {
        _harness.Finish(Invoke("remove_track_tag", $$"""{"track_id":"{{TrackId}}","tag":"techno"}"""));

        Assert.Empty(_sender.Sent);
        Assert.Equal(["error:remove_track_tag deletes the tag from this track; call it again with confirm: true"], _replies.Calls);
    }

    [Fact]
    public void Remove_tag_with_confirm_sends_RemoveTagFromTrack()
    {
        _harness.Finish(Invoke("remove_track_tag", $$"""{"track_id":"{{TrackId}}","tag":"techno","confirm":true}"""));

        Assert.Equal(new RemoveTagFromTrack(Guid.Parse(TrackId), "techno", From("remove_track_tag")), Assert.Single(_sender.Sent));
        Assert.True(Body().GetProperty("removed").GetBoolean());
    }

    [Fact]
    public void The_remove_tool_is_flagged_destructive() =>
        Assert.Equal(["remove_track_tag"], _tools.Where(tool => tool.Descriptor.Destructive).Select(tool => tool.Descriptor.Name));

    [Fact]
    public void Only_the_search_is_flagged_read_only() =>
        Assert.Equal(["search_library"], _tools.Where(tool => tool.Descriptor.ReadOnly).Select(tool => tool.Descriptor.Name));

    [Fact]
    public void Every_tool_has_a_schema_that_parses() =>
        Assert.All(_tools, tool =>
        {
            using var schema = JsonDocument.Parse(tool.Descriptor.InputSchema);
            Assert.Equal("object", schema.RootElement.GetProperty("type").GetString());
            Assert.Matches("^[a-z_]+$", tool.Descriptor.Name);
            Assert.NotEmpty(tool.Descriptor.Description);
        });

    private ToolOutcome Invoke(string name, string arguments) =>
        _tools.Single(tool => tool.Descriptor.Name == name).Invoke(_harness.Args(arguments));

    private ToolOutcome Load() => Invoke("load_track", """{"deck":2,"file_path":"/m/a.flac"}""");

    private Origin From(string tool, int deck = Origin.NoDeck) => new(InterfaceIds.Mcp, tool, "call", deck);

    private JsonElement Body()
    {
        using var body = JsonDocument.Parse(_replies.LastBody!);
        return body.RootElement.Clone();
    }

    private RankedTrack Row(TrackSummary summary) => new(summary, FitLevel.None, null, false);

    private void Script(params RankedTrack[] rows) =>
        _asker.Answers[typeof(RankTracks)] = Task.FromResult(new RankedTracks(rows, -1, null, null, false, []));

    private void Accept() => _snapshot.Deck(1).LastLoadAccepted = new LoadAccepted(1, Path, "A", "X");

    private void Content(DeckLoadState state, string title = "A", string path = Path) => _snapshot.Deck(1).Content =
        new DeckContentChanged(1, new DeckTrack(path, title, "X", TimeSpan.FromMinutes(5)), state, true, null);

    private void Playing(string title)
    {
        Content(DeckLoadState.Loaded, title, "/m/playing.flac");
        _snapshot.Deck(1).Play = new DeckPlayStateChanged(1, PlayPhase.Playing, false);
    }
}
