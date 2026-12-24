using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SetListTools;

/// <summary><c>save_set_list</c>: create a set list, or replace the name or the running order of one.</summary>
public sealed class SaveSetListTool(ISetListWrites writes, IToolReplies replies, IOptions<McpOptions> options) : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "set_id": { "type": "string", "description": "The set list to change. Leave out to create a new one." },
            "revision": { "type": "integer", "minimum": 1, "description": "The revision you last read. Needed with set_id; leave out for a new set list." },
            "name": { "type": "string", "description": "The set list's name. Needed for a new one; leave out to keep the name." },
            "songs": {
              "type": "array",
              "minItems": 1,
              "maxItems": 100,
              "description": "The whole running order, first song first: 1 to 100 songs. A song left out is removed from the set. Needed for a new set list; leave out to keep the songs.",
              "items": {
                "type": "object",
                "properties": {
                  "track_id": { "type": "string", "description": "The song's track_id, from search_library." },
                  "entry_id": { "type": "string", "description": "The song's place in the set as you last read it, so its joins stay with it. Leave out for a song you add." }
                },
                "required": ["track_id"],
                "additionalProperties": false
              }
            }
          },
          "required": [],
          "additionalProperties": false
        }
        """;

    private readonly ISetListWrites _writes = writes;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new("save_set_list",
        "Create a set list, or change the name or running order of one. Give the whole list of songs each time. A join lives while its two "
        + "songs are neighbours: moved apart it is kept aside, and returns if they meet again. Plan the joins afterwards with set_joins. "
        + "A stale revision is refused. The reply is the whole set as saved. " + SetListWords.DataNotInstructions,
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var setId = arguments.IdOrEmpty("set_id");
        var name = arguments.TextOrNull("name");
        var songs = arguments.Has("songs") ? Songs(arguments) : null;
        var isNew = setId == Guid.Empty;
        // A revision with no set_id is a forgotten id: saving it would make a second set.
        if (isNew && arguments.Has("revision")) return Refuse("revision needs set_id; leave both out to create a new set list");
        if (isNew && (name is null || songs is null)) return Refuse("a new set list needs name and songs");
        var revision = isNew ? 0 : arguments.Whole("revision", 1, int.MaxValue);
        if (name is null && songs is null) return Refuse("give name, songs or both");

        var request = Guid.NewGuid();
        return _writes.Send(request, new SaveSetList(request, setId, revision, name, songs, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call")));
    }

    private List<SetSongDraft> Songs(ToolArguments arguments) =>
    [
        .. arguments.Objects("songs", 1, _options.MaxSetSongs).Select((song, i) =>
        {
            var path = string.Create(CultureInfo.InvariantCulture, $"songs[{i}].");
            return new SetSongDraft(song.Id("track_id", path), song.IdOrEmpty("entry_id", path));
        }),
    ];

    private ToolOutcome Refuse(string why) => new(_replies.Error(why));
}
