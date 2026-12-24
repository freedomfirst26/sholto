using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Sholto.App.Analysis.Analyzers.Segments;

namespace Sholto.Host.Tests.SetLists;

/// <summary>The DJ asks Claude for a set; Claude builds it over the real socket, bus, app and database file.</summary>
public sealed class SetListConversationTests(ITestOutputHelper output)
{
    private readonly ITestOutputHelper _output = output;

    private readonly FixtureSong _pressureSystems = new(1, "Pressure Systems", 124.0, "8A", Analysed: true, Vocals: true,
        (SectionKind.Intro, 32), (SectionKind.Drop, 48), (SectionKind.Breakdown, 16), (SectionKind.Build, 8), (SectionKind.Drop, 48),
        (SectionKind.Outro, 32));

    private readonly FixtureSong _lowTide = new(2, "Low Tide", 124.5, "8A", Analysed: true, Vocals: false,
        (SectionKind.Intro, 32), (SectionKind.Section, 16), (SectionKind.Drop, 32), (SectionKind.Breakdown, 24), (SectionKind.Build, 8),
        (SectionKind.Drop, 48), (SectionKind.Outro, 32));

    private readonly FixtureSong _glassHarbour = new(3, "Glass Harbour", 125.0, "9A", Analysed: true, Vocals: false,
        (SectionKind.Intro, 16), (SectionKind.Drop, 48), (SectionKind.Breakdown, 32), (SectionKind.Build, 8), (SectionKind.Drop, 48),
        (SectionKind.Outro, 32));

    private readonly FixtureSong _afterimage = new(4, "Afterimage", 126.0, "8B", Analysed: false, Vocals: false,
        (SectionKind.Intro, 32), (SectionKind.Drop, 64), (SectionKind.Outro, 32));

    [Fact]
    public async Task Claude_builds_a_set_plans_its_joins_reorders_it_and_finds_it_after_a_restart()
    {
        using var library = new SetListLibraryFixture([_pressureSystems, _lowTide, _glassHarbour, _afterimage], fixedSections: true);
        await library.SeedAsync();
        var claude = await library.StartAsync();

        // 1. Find the opener.
        var found = await claude.CallAsync("search_library", new() { ["query"] = "pressure systems", ["limit"] = 3 });
        var opener = Assert.Single(found.GetProperty("tracks").EnumerateArray());
        Assert.Equal("Pressure Systems", Text(opener, "title"));
        Assert.Equal(124, Number(opener, "bpm"));
        Assert.Equal("8A", Text(opener, "key"));
        Assert.Equal(Id(_pressureSystems), Text(opener, "track_id"));

        // 2. What goes after it, though it is in no deck.
        var after = await claude.CallAsync("search_library", new() { ["query"] = "", ["after_track_id"] = Id(_pressureSystems), ["limit"] = 5 });
        Assert.Equal(Id(_pressureSystems), Text(after, "after_track_id"));
        Assert.Equal(124, Number(after, "reference_bpm"));
        Assert.Equal("8A", Text(after, "reference_key"));
        Assert.Equal(["Low Tide", "Glass Harbour", "Afterimage"], after.GetProperty("tracks").EnumerateArray().Select(row => Text(row, "title")));

        // 3. Look inside the songs.
        var details = await claude.CallAsync("get_song_details",
            new() { ["track_ids"] = new JsonArray(Id(_pressureSystems), Id(_lowTide), Id(_glassHarbour), Id(_afterimage)) });
        var songs = details.GetProperty("songs").EnumerateArray().ToArray();
        Assert.Equal(4, songs.Length);
        AssertDetails(songs[0], _pressureSystems);
        AssertDetails(songs[1], _lowTide);
        AssertDetails(songs[2], _glassHarbour);
        AssertJson($$"""{"track_id":"{{Id(_afterimage)}}","state":"needs_analysis"}""", songs[3]);
        Assert.Equal("intro", Text(songs[0].GetProperty("sections")[0], "kind"));
        Assert.Equal(4, Number(songs[0].GetProperty("sections")[0], "energy"));
        AssertJson("""{"kind":"outro","start_bar":152,"bars":32,"energy":4}""", songs[0].GetProperty("sections")[5]);
        AssertJson("[]", songs[0].GetProperty("vocals"));
        Assert.Equal(JsonValueKind.Null, songs[1].GetProperty("vocals").ValueKind);
        Assert.Equal("not known until the song has been on a deck with stems", Text(songs[1], "vocals_note"));

        // 4. Afterimage has no analysis: start it, carry on without it.
        var started = await claude.CallAsync("analyze_songs", new() { ["track_ids"] = new JsonArray(Id(_afterimage)) });
        AssertJson("""{"started":1,"note":"ask get_song_details until state is ready"}""", started);
        Assert.Equal("analyzing", await StateOfAsync(claude, _afterimage));

        // 5. Create the set.
        var set = await claude.CallAsync("save_set_list", new()
        {
            ["name"] = "Harbour Friday",
            ["songs"] = new JsonArray(Song(_pressureSystems), Song(_lowTide), Song(_glassHarbour)),
        });
        var setId = Text(set, "set_id");
        Assert.True(Guid.TryParse(setId, out var parsed) && parsed != Guid.Empty);
        Assert.Equal("Harbour Friday", Text(set, "name"));
        AssertSet(set, revision: 1, ready: 0, separated: 0, "Pressure Systems", "Low Tide", "Glass Harbour");
        Assert.Equal("unplanned", Text(JoinOf(set, 0), "state"));
        Assert.Equal("unplanned", Text(JoinOf(set, 1), "state"));
        Assert.Equal(JsonValueKind.Null, JoinOf(set, 2).ValueKind);
        string? e1 = EntryOf(set, 0), e2 = EntryOf(set, 1), e3 = EntryOf(set, 2);
        Assert.Equal(3, new[] { e1, e2, e3 }.Distinct().Count());

        // 6. Plan both joins.
        set = await claude.CallAsync("set_joins", new()
        {
            ["set_id"] = setId,
            ["revision"] = 1,
            ["joins"] = new JsonArray(Join(e1, 152, 16, "16", "ride", "outro over the second half of the intro"), Join(e2, 160, 0, "16", "ride")),
        });
        Assert.Equal(setId, Text(set, "set_id"));
        AssertSet(set, revision: 2, ready: 2, separated: 0, "Pressure Systems", "Low Tide", "Glass Harbour");
        AssertJoin(JoinOf(set, 0), 152, 16, 16, "ride", -0.4, "outro over the second half of the intro");
        AssertJoin(JoinOf(set, 1), 160, 0, 16, "ride", -0.4, "");
        Assert.Equal(925.1, Number(set, "played_seconds"));

        // 7. "Swap the last two": the joins no longer fit and go to sleep.
        set = await claude.CallAsync("save_set_list", new()
        {
            ["set_id"] = setId,
            ["revision"] = 2,
            ["songs"] = new JsonArray(Song(_pressureSystems, e1), Song(_glassHarbour, e3), Song(_lowTide, e2)),
        });
        AssertSet(set, revision: 3, ready: 0, separated: 2, "Pressure Systems", "Glass Harbour", "Low Tide");
        Assert.Equal([e1, e3, e2], new[] { EntryOf(set, 0), EntryOf(set, 1), EntryOf(set, 2) });

        // 8. A late write with the old revision is refused, nothing changes.
        Assert.Equal("the set list changed since revision 2; read it again with get_set_list (now revision 3)",
            await claude.RefusalAsync("set_joins", new() { ["set_id"] = setId, ["revision"] = 2, ["joins"] = new JsonArray(Join(e1, 152, 0, "8", "switch")) }));
        AssertSame(set, await ReadAsync(claude, setId));

        // 9. Right revision ("make the join out of the opener short, and leave its vocals in"), and read back.
        set = await claude.CallAsync("set_joins", new()
        {
            ["set_id"] = setId,
            ["revision"] = 3,
            ["joins"] = new JsonArray(Join(e1, 152, 0, "8", "switch"), Join(e3, 152, 16, "16", "ride")),
        });
        AssertSet(set, revision: 4, ready: 2, separated: 2, "Pressure Systems", "Glass Harbour", "Low Tide");
        AssertJoin(JoinOf(set, 0), 152, 0, 8, "switch", -0.8, "");
        AssertJoin(JoinOf(set, 1), 152, 16, 16, "ride", 0.4, "");
        AssertSame(set, await ReadAsync(claude, setId));

        // 10. Bad bars are refused whole.
        Assert.Equal("join 1: Pressure Systems has 184 bars; leaving at 180 over 16 bars runs past its end",
            await claude.RefusalAsync("set_joins", new() { ["set_id"] = setId, ["revision"] = 4, ["joins"] = new JsonArray(Join(e1, 180, 0, "16", "ride")) }));
        AssertSame(set, await ReadAsync(claude, setId));

        // The analysis started in step 4 lands, and get_song_details says so.
        library.LetAnalysisFinish();
        await WaitUntilReadyAsync(claude, _afterimage);
        Assert.Empty(library.Failures);

        // 11. After a restart it is the same set.
        library.Stop();
        claude = await library.StartAsync();
        AssertSame(set, await ReadAsync(claude, setId));
        var listed = Assert.Single((await claude.CallAsync("list_set_lists")).GetProperty("set_lists").EnumerateArray());
        Assert.Equal(setId, Text(listed, "set_id"));
        Assert.Equal("ready", await StateOfAsync(claude, _afterimage));
        Assert.Empty(library.Failures);
    }

    [Fact]
    public async Task With_set_lists_on_the_list_names_exactly_the_40_tools()
    {
        using var library = new SetListLibraryFixture([_pressureSystems], fixedSections: true);
        await library.SeedAsync();

        var tools = await (await library.StartAsync()).ListToolsAsync();

        Assert.Equal(
            [
                "add_track_tag", "analyze_songs", "cancel_transition", "cue", "delete_hot_cue", "delete_memory_cue", "delete_set_list",
                "edit_hot_cue", "edit_memory_cue", "exit_loop",
                "get_set_list", "get_song_details", "get_state", "jump_to_hot_cue", "jump_to_memory_cue", "list_set_lists", "load_track", "pause", "play",
                "queue_transition", "remove_track_tag", "save_set_list", "search_library", "seek", "set_crossfader",
                "set_eq", "set_filter", "set_hot_cue", "set_joins", "set_loop", "set_memory_cue", "set_saved_loop", "set_stem", "set_tempo", "set_track_rating",
                "set_volume", "start_set_list", "stop_set_list", "sync", "undo_load",
            ],
            Names(tools, _ => true));
        Assert.Equal(["delete_hot_cue", "delete_memory_cue", "delete_set_list", "remove_track_tag"], Names(tools, tool => tool.GetProperty("destructive").GetBoolean()));
        Assert.Equal(["get_set_list", "get_song_details", "get_state", "list_set_lists", "search_library"],
            Names(tools, tool => tool.GetProperty("readOnly").GetBoolean()));
    }

    [Trait("Category", "Timing")]
    [Fact]
    public async Task A_set_of_a_hundred_analysed_songs_reads_quickly()
    {
        const int Count = 100;
        var songs = Enumerable.Range(1, Count).Select(n => _pressureSystems with { Number = n, Title = $"Song {n:D3}", Bpm = 120 + n * 0.05 }).ToArray();
        using var library = new SetListLibraryFixture(songs, fixedSections: false);
        await library.SeedAsync();
        var claude = await library.StartAsync();
        var set = await claude.CallAsync("save_set_list",
            new() { ["name"] = "Long night", ["songs"] = new JsonArray([.. songs.Select(song => Song(song))]) });
        var setId = Text(set, "set_id");
        var joins = Enumerable.Range(0, Count - 1).Select(i => Join(EntryOf(set, i), 152, 0, "16", "ride"));
        await claude.CallAsync("set_joins", new() { ["set_id"] = setId, ["revision"] = 1, ["joins"] = new JsonArray([.. joins]) });

        // A new app on the same file: nothing about the songs is remembered.
        library.Stop();
        claude = await library.StartAsync();
        var watch = Stopwatch.StartNew();
        var cold = await ReadAsync(claude, setId);
        var coldTime = watch.Elapsed;
        watch.Restart();
        var warm = await ReadAsync(claude, setId);
        var warmTime = watch.Elapsed;

        _output.WriteLine($"get_set_list, {Count} analysed songs: cold {coldTime.TotalMilliseconds:F0} ms, warm {warmTime.TotalMilliseconds:F0} ms");
        Assert.Equal(Count - 1, Number(cold, "joins_ready"));
        AssertSame(cold, warm);
        Assert.InRange(coldTime, TimeSpan.Zero, TimeSpan.FromSeconds(5));
        Assert.InRange(warmTime, TimeSpan.Zero, TimeSpan.FromSeconds(0.5));
    }

    private void AssertDetails(JsonElement reply, FixtureSong song)
    {
        Assert.Equal(Id(song), Text(reply, "track_id"));
        Assert.Equal("ready", Text(reply, "state"));
        Assert.Equal(song.Title, Text(reply, "title"));
        Assert.Equal(song.Bpm, Number(reply, "bpm"));
        Assert.Equal(song.Camelot, Text(reply, "key"));
        Assert.Equal(song.Bars, Number(reply, "bars"));
        AssertJson("""{"first_bar":0,"every_bars":8}""", reply.GetProperty("phrase_lines"));
        Assert.Equal(
            song.Sections().Select(section => (section.Kind.ToString().ToLowerInvariant(), (double)section.StartBar, (double)section.Bars)),
            reply.GetProperty("sections").EnumerateArray().Select(section => (Text(section, "kind")!, Number(section, "start_bar"), Number(section, "bars"))));
    }

    private void AssertSet(JsonElement set, int revision, int ready, int separated, params string[] titles)
    {
        Assert.Equal(revision, Number(set, "revision"));
        Assert.Equal(titles, set.GetProperty("songs").EnumerateArray().Select(song => Text(song, "title")));
        Assert.Equal(ready, Number(set, "joins_ready"));
        Assert.Equal(2, Number(set, "joins_total"));
        Assert.Equal(separated, Number(set, "separated_joins"));
    }

    private void AssertJoin(JsonElement join, int leave, int enter, int length, string stemMove, double tempoChange, string note)
    {
        Assert.Equal("ready", Text(join, "state"));
        Assert.Equal(leave, Number(join, "leave_bar"));
        Assert.Equal(enter, Number(join, "enter_bar"));
        Assert.Equal(length, Number(join, "length_bars"));
        Assert.Equal(length.ToString(System.Globalization.CultureInfo.InvariantCulture), Text(join, "length"));
        Assert.Equal(stemMove, Text(join, "stem_move"));
        AssertJson(stemMove == "ride" ? """["vocals"]""" : "[]", join.GetProperty("out_stems"));
        Assert.Equal(tempoChange, Number(join, "tempo_change_percent"));
        Assert.Equal(JsonValueKind.Null, join.GetProperty("vocals_overlap").ValueKind);
        Assert.True(join.GetProperty("leave_on_phrase_line").GetBoolean());
        Assert.True(join.GetProperty("enter_on_phrase_line").GetBoolean());
        Assert.Equal(note, Text(join, "note"));
    }

    private void AssertJson(string expected, JsonElement actual) =>
        Assert.True(JsonElement.DeepEquals(JsonElement.Parse(expected), actual), $"expected {expected}, got {actual.GetRawText()}");

    private void AssertSame(JsonElement expected, JsonElement actual) => Assert.Equal(expected.GetRawText(), actual.GetRawText());

    private Task<JsonElement> ReadAsync(SocketConversation claude, string? setId) => claude.CallAsync("get_set_list", new() { ["set_id"] = setId });

    private async Task<string?> StateOfAsync(SocketConversation claude, FixtureSong song)
    {
        var details = await claude.CallAsync("get_song_details", new() { ["track_ids"] = new JsonArray(Id(song)) });
        return Text(details.GetProperty("songs")[0], "state");
    }

    private async Task WaitUntilReadyAsync(SocketConversation claude, FixtureSong song)
    {
        var watch = Stopwatch.StartNew();
        string? state;
        while ((state = await StateOfAsync(claude, song)) != "ready")
        {
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20), $"{song.Title} is still {state}");
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }
    }

    private JsonObject Song(FixtureSong song, string? entryId = null)
    {
        var place = new JsonObject { ["track_id"] = Id(song) };
        if (entryId is not null) place["entry_id"] = entryId;
        return place;
    }

    private JsonObject Join(string? from, int leave, int enter, string length, string stemMove, string? note = null)
    {
        var join = new JsonObject
        {
            ["from_entry_id"] = from, ["leave_bar"] = leave, ["enter_bar"] = enter, ["length"] = length, ["stem_move"] = stemMove,
        };
        if (stemMove == "ride") join["out_stems"] = new JsonArray("vocals");
        if (note is not null) join["note"] = note;
        return join;
    }

    private string Id(FixtureSong song) => song.TrackId.ToString();

    private JsonElement JoinOf(JsonElement set, int index) => set.GetProperty("songs")[index].GetProperty("join_to_next");

    private string? EntryOf(JsonElement set, int index) => Text(set.GetProperty("songs")[index], "entry_id");

    private string? Text(JsonElement json, string name) => json.GetProperty(name).GetString();

    private double Number(JsonElement json, string name) => json.GetProperty(name).GetDouble();

    private IEnumerable<string?> Names(JsonElement[] tools, Func<JsonElement, bool> where) =>
        tools.Where(where).Select(tool => Text(tool, "name")).Order(StringComparer.Ordinal);
}
