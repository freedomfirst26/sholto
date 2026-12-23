using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.SetListTools;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.SongTools;

/// <summary><c>analyze_songs</c>: start the background analysis of songs that have none.</summary>
public sealed class AnalyzeSongsTool(ICommandSender sender, IQueryAsker asker, IAppSnapshot snapshot, IToolReplies replies,
    IOptions<McpOptions> options) : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "track_ids": { "type": "array", "minItems": 1, "maxItems": 50, "uniqueItems": true, "items": { "type": "string" }, "description": "The songs to analyse: 1 to 50 track_ids from search_library." }
          },
          "required": ["track_ids"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IQueryAsker _asker = asker;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new("analyze_songs",
        "Start analysing songs in the background (beats and key), so that get_song_details can read them and they can be joined in a "
        + "set list. It returns at once; songs already analysed are skipped. One analysis runs at a time, and it waits while a deck "
        + "is playing.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var ids = arguments.Ids("track_ids", 1, _options.MaxAnalyzeSongs);
        var run = new SongAnalysisStart(ids, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call"), _sender, _asker, _snapshot, _replies,
            _options.SetListWaitSeconds);
        return new ToolOutcome(run.Advance, TimeSpan.FromSeconds(_options.SetListWaitSeconds), run.Finish);
    }
}
