using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Deletes a saved hot cue, once the caller confirms.</summary>
public sealed class DeleteHotCueTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "delete_hot_cue";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 or 2." },
            "pad": { "type": "integer", "minimum": 1, "maximum": 8, "description": "The hot cue pad, 1 to 8. It must hold a cue." },
            "confirm": { "type": "boolean", "description": "Must be true: the saved cue cannot be brought back." }
          },
          "required": ["deck", "pad", "confirm"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Delete the hot cue saved on a pad. This removes it from the library for good, so it needs confirm: true.",
        Schema, Destructive: true);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var pad = arguments.Pad();
        if (!arguments.Flag("confirm"))
            return new ToolOutcome(_replies.Error("delete_hot_cue removes the saved cue from the library; call it again with confirm: true"));
        if (_snapshot.Deck(deck).HotCueOn(pad) is null)
            return new ToolOutcome(_replies.Error($"pad {pad + 1} has no cue"));

        _sender.Send(new DeleteHotCue(deck, pad, new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        return new ToolOutcome(() => _replies.Deck(deck, $"hot cue {pad + 1} deleted"));
    }
}
