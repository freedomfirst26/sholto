using Sholto.Data.Library;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.LibraryTools;

/// <summary>Adds a tag to a track.</summary>
public sealed class AddTrackTagTool(ICommandSender sender, IToolReplies replies) : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "track_id": { "type": "string", "description": "The track's track_id, exactly as search_library gave it." },
            "tag": { "type": "string", "description": "The tag to add, without a leading #." }
          },
          "required": ["track_id", "tag"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new("add_track_tag",
        "Add a tag to a track. It is saved in Sholto's library database; the audio file is not changed.", Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var trackId = arguments.TrackId();
        var tag = arguments.Text("tag");

        _sender.Send(new AddTagToTrack(trackId, tag, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call", Origin.NoDeck)));
        return new ToolOutcome(_replies.Body(writer =>
        {
            writer.WriteString("track_id", trackId);
            writer.WriteString("tag", tag);
            writer.WriteString("note", "saved in Sholto's library database");
        }));
    }
}
