using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Sholto.Data.Surface;

namespace Sholto.Interface.Mcp.Tests.EndToEnd;

/// <summary>Requests over the socket, through the whole adapter, to a real bus and back.</summary>
public sealed class AdapterEndToEndTests : IDisposable
{
    private readonly PumpedAdapter _app = new();

    public void Dispose() => _app.Dispose();

    [Fact]
    public async Task The_list_names_exactly_the_31_tools_of_the_app()
    {
        var tools = await ListAsync();

        Assert.Equal(
            [
                "add_track_tag", "cancel_transition", "cue", "delete_hot_cue", "delete_memory_cue", "edit_hot_cue", "edit_memory_cue",
                "exit_loop", "get_state", "jump_to_hot_cue", "jump_to_memory_cue",
                "load_track", "pause", "play", "queue_transition", "remove_track_tag", "search_library", "seek",
                "set_crossfader", "set_eq", "set_filter", "set_hot_cue", "set_loop", "set_memory_cue", "set_saved_loop",
                "set_stem", "set_tempo", "set_track_rating",
                "set_volume", "sync", "undo_load",
            ],
            Names(tools, _ => true));
    }

    [Fact]
    public async Task Only_the_three_delete_tools_are_destructive()
    {
        var tools = await ListAsync();

        Assert.Equal(["delete_hot_cue", "delete_memory_cue", "remove_track_tag"], Names(tools, tool => tool.GetProperty("destructive").GetBoolean()));
        Assert.Equal(["get_state", "search_library"], Names(tools, tool => tool.GetProperty("readOnly").GetBoolean()));
    }

    [Fact]
    public async Task Play_over_the_socket_drives_the_bus_and_reports_the_new_state()
    {
        var reply = await AskAsync("""{"v":1,"op":"call","name":"play","arguments":{"deck":2}}""");

        Assert.True(reply.GetProperty("ok").GetBoolean());
        AssertPlaying(reply, 2);
        var sent = Assert.Single(_app.Play.Received);
        Assert.Equal(1, sent.Deck);
        Assert.Equal(InterfaceIds.Mcp, sent.Origin.InterfaceId);
    }

    [Fact]
    public async Task A_bad_argument_over_the_socket_is_an_error_result_and_nothing_is_sent()
    {
        var reply = await AskAsync("""{"v":1,"op":"call","name":"play","arguments":{"deck":3}}""");

        Assert.Equal("deck must be 1 or 2", Error(reply));
        Assert.Empty(_app.Play.Received);
    }

    [Fact]
    public async Task Get_state_over_the_socket_has_both_decks()
    {
        var reply = await AskAsync("""{"v":1,"op":"call","name":"get_state"}""");

        Assert.False(reply.GetProperty("isError").GetBoolean());
        var decks = reply.GetProperty("result").GetProperty("decks").EnumerateArray().ToArray();
        Assert.Equal([1, 2], decks.Select(deck => deck.GetProperty("deck").GetInt32()));
        Assert.Equal([false, true], decks.Select(deck => deck.GetProperty("loaded").GetBoolean()));
        Assert.Equal("Track 2", decks[1].GetProperty("track").GetProperty("title").GetString());
    }

    [Fact]
    public async Task A_load_with_no_handler_fails_fast()
    {
        var watch = Stopwatch.StartNew();

        var reply = await AskAsync("""{"v":1,"op":"call","name":"load_track","arguments":{"deck":1,"file_path":"/m/a.flac"}}""");

        Assert.InRange(watch.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(2));
        Assert.StartsWith("Sholto did not accept the load", Error(reply));
    }

    [Fact]
    public async Task A_screenshot_with_no_window_fails_fast_and_says_why()
    {
        using var app = new PumpedAdapter(setLists: false, app: null, screenshots: true);

        var reply = await AskAsync("""{"v":1,"op":"call","name":"screenshot"}""", app);

        Assert.Equal("Sholto has no window to take a picture of", Error(reply));
    }

    [Fact]
    public async Task Two_calls_at_once_both_complete()
    {
        _app.LoadDeck1();
        _app.Play.StartTogether = 2; // the first call can only finish once the second has arrived

        var replies = await Task.WhenAll(
            AskAsync("""{"v":1,"op":"call","name":"play","arguments":{"deck":1}}"""),
            AskAsync("""{"v":1,"op":"call","name":"play","arguments":{"deck":2}}"""));

        AssertPlaying(replies[0], 1);
        AssertPlaying(replies[1], 2);
        Assert.Equal(2, _app.Play.Received.Count);
    }

    private void AssertPlaying(JsonElement reply, int deck)
    {
        Assert.False(reply.GetProperty("isError").GetBoolean());
        var result = reply.GetProperty("result");
        Assert.Equal("playing", result.GetProperty("note").GetString());
        Assert.Equal(deck, result.GetProperty("deck").GetProperty("deck").GetInt32());
        Assert.True(result.GetProperty("deck").GetProperty("playing").GetBoolean());
    }

    private string? Error(JsonElement reply)
    {
        Assert.True(reply.GetProperty("ok").GetBoolean());
        Assert.True(reply.GetProperty("isError").GetBoolean());
        return reply.GetProperty("result").GetProperty("error").GetString();
    }

    private IEnumerable<string?> Names(JsonElement[] tools, Func<JsonElement, bool> where) =>
        tools.Where(where).Select(tool => tool.GetProperty("name").GetString()).Order(StringComparer.Ordinal);

    private async Task<JsonElement[]> ListAsync() =>
        [.. (await AskAsync("""{"v":1,"op":"list"}""")).GetProperty("tools").EnumerateArray()];

    /// <summary>One connection: writes the line, reads the one line that comes back.</summary>
    private async Task<JsonElement> AskAsync(string line, PumpedAdapter? app = null)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromSeconds(20));
        using var client = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        await client.ConnectAsync(new UnixDomainSocketEndPoint((app ?? _app).SocketPath), limit.Token);
        await using var stream = new NetworkStream(client);
        await stream.WriteAsync(Encoding.UTF8.GetBytes(line + "\n"), limit.Token);
        using var reader = new StreamReader(stream);
        return JsonElement.Parse(await reader.ReadLineAsync(limit.Token) ?? "");
    }
}
