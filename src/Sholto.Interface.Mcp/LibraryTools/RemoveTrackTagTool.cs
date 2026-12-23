using Sholto.Data.Library;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.LibraryTools;

/// <summary>Removes a tag from a track, once confirmed.</summary>
public sealed class RemoveTrackTagTool(ICommandSender sender, IToolReplies replies) : IMcpTool
{
    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "track_id": { "type": "string", "description": "The track's track_id, exactly as search_library gave it." },
            "tag": { "type": "string", "description": "The tag to remove, as search_library shows it." },
            "confirm": { "type": "boolean", "description": "Must be true: the tag is deleted from this track." }
          },
          "required": ["track_id", "tag", "confirm"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new("remove_track_tag",
        "Remove a tag from a track in Sholto's library database; the audio file is not changed. Needs confirm: true.",
        Schema, Destructive: true);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var trackId = arguments.TrackId();
        var tag = arguments.Text("tag");
        if (!arguments.Flag("confirm"))
            return new ToolOutcome(_replies.Error(
                "remove_track_tag deletes the tag from this track; call it again with confirm: true"));

        _sender.Send(new RemoveTagFromTrack(trackId, tag, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call", Origin.NoDeck)));
        return new ToolOutcome(_replies.Body(writer =>
        {
            writer.WriteString("track_id", trackId);
            writer.WriteString("tag", tag);
            writer.WriteBoolean("removed", true);
            writer.WriteString("note", "saved in Sholto's library database");
        }));
    }
}
