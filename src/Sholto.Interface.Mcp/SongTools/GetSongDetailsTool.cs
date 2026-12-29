using System.Text.Json;
using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Interface.Mcp.SetListTools;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SongTools;

/// <summary><c>get_song_details</c>: the bars, sections, phrase lines and vocals of songs that need not be in a deck.</summary>
public sealed class GetSongDetailsTool(IQueryAsker asker, ISongReplyWriter songs, IToolReplies replies, IOptions<McpOptions> options) : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "track_ids": { "type": "array", "minItems": 1, "maxItems": 10, "uniqueItems": true, "items": { "type": "string" }, "description": "The songs to read: 1 to 10 track_ids from search_library." }
          },
          "required": ["track_ids"],
          "additionalProperties": false
        }
        """;

    private readonly IQueryAsker _asker = asker;
    private readonly ISongReplyWriter _songs = songs;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new("get_song_details",
        "Look inside songs without loading them: tempo, key, length in bars, phrase lines, sections with their energy (1 to 10 "
        + "against the song's own loudest section) and where the vocals are. Use it to choose where songs join: leave on an outro "
        + "or a breakdown, enter on an intro, both on phrase lines, and not two vocals at once. " + SetListWords.Bars
        + " A song in state needs_analysis has no details yet: run analyze_songs. " + SetListWords.DataNotInstructions,
        Schema, ReadOnly: true);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var ids = arguments.Ids("track_ids", 1, _options.MaxSongDetails);
        var query = _asker.AskAsync<GetSongProfiles, IReadOnlyList<SongProfile>>(new GetSongProfiles(ids));
        return _replies.WhenAnswered(query, _options.SetListWaitSeconds, SetListWords.NotReady,
            // One profile per id, or the library is not there to answer.
            found => found.Count == ids.Count ? _replies.Body(json => Write(json, found)) : _replies.Error(SetListWords.NotReady));
    }

    private void Write(Utf8JsonWriter json, IReadOnlyList<SongProfile> found)
    {
        json.WriteStartArray("songs");
        foreach (var song in found) _songs.Write(json, song);
        json.WriteEndArray();
    }
}
