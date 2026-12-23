using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.Replies;

/// <summary>Replies rendered from the snapshot as one line of JSON. <see cref="Error"/> and <see cref="Body"/> read no
/// snapshot.</summary>
public sealed class ToolReplies(IAppSnapshot snapshot) : IToolReplies
{
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly DeckReplyWriter _deck = new();
    private readonly MixReplyWriter _mix = new();

    // Relaxed: the reply is never put in a web page, and titles stay readable.
    private readonly JsonWriterOptions _json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public ToolResult State() => Body(json =>
    {
        var mix = _snapshot.Mix;
        json.WriteBoolean("ready", mix.StartupSettled);
        json.WriteStartArray("decks");
        _deck.Write(json, _snapshot.Deck(0));
        _deck.Write(json, _snapshot.Deck(1));
        json.WriteEndArray();
        _mix.WriteMixer(json, mix);
        _mix.WriteBeatFx(json, mix);
        _mix.WriteTransition(json, mix);
        _mix.WriteLoadConfirm(json, mix);
        _mix.WriteLibrary(json, mix);
        json.WriteBoolean("recording", mix.Recording.On);
    });

    public ToolResult Deck(int deck) => Body(json => WriteDeckAndMixer(json, deck));

    public ToolResult Deck(int deck, string note) => Body(json =>
    {
        json.WriteString("note", note);
        WriteDeckAndMixer(json, deck);
    });

    public ToolResult Mixer() => Body(json => _mix.WriteMixer(json, _snapshot.Mix));

    public ToolResult Effects() => Body(json => _mix.WriteBeatFx(json, _snapshot.Mix));

    public ToolResult Transition() => Body(json => _mix.WriteTransition(json, _snapshot.Mix));

    public ToolResult Error(string message) => new(true, Render(json => json.WriteString("error", message)));

    public ToolResult Body(Action<Utf8JsonWriter> write) => new(false, Render(write));

    private void WriteDeckAndMixer(Utf8JsonWriter json, int deck)
    {
        json.WritePropertyName("deck");
        _deck.Write(json, _snapshot.Deck(deck));
        _mix.WriteMixer(json, _snapshot.Mix);
    }

    private string Render(Action<Utf8JsonWriter> write)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using (var json = new Utf8JsonWriter(buffer, _json))
        {
            json.WriteStartObject();
            write(json);
            json.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.WrittenSpan);
    }
}
