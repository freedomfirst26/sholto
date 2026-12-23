using Sholto.Data.Library;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.LibraryTools;

/// <summary>Gives a track its star rating.</summary>
public sealed class SetTrackRatingTool(ICommandSender sender, IToolReplies replies) : IMcpTool
{
    private const int MaxStars = 5;

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "file_path": { "type": "string", "description": "The track's file_path, exactly as search_library gave it." },
            "rating": { "type": "integer", "minimum": 0, "maximum": 5, "description": "Stars: 1 to 5, or 0 to clear the rating." }
          },
          "required": ["file_path", "rating"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new("set_track_rating",
        "Give a track a star rating. It is saved in Sholto's library database; the audio file is not changed.", Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var path = arguments.Text("file_path");
        var rating = arguments.Whole("rating", 0, MaxStars);

        _sender.Send(new SetTrackRating(path, rating, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call", Origin.NoDeck)));
        return new ToolOutcome(_replies.Body(writer =>
        {
            writer.WriteString("file_path", path);
            writer.WriteNumber("rating", rating);
            writer.WriteString("note", "saved in Sholto's library database; the audio file is not changed");
        }));
    }
}
