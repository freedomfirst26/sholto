using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Deletes a memory cue or a saved loop, once the caller confirms.</summary>
public sealed class DeleteMemoryCueTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "delete_memory_cue";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 or 2." },
            "id": { "type": "integer", "description": "The id of a memory cue or a saved loop on this deck, from get_state's memory_cues or saved_loops." },
            "confirm": { "type": "boolean", "description": "Must be true: the saved cue cannot be brought back." }
          },
          "required": ["deck", "id", "confirm"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Delete a memory cue or a saved loop. This removes it from the library for good, so it needs confirm: true.",
        Schema, Destructive: true);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var id = arguments.MemoryPointId();
        if (!arguments.Flag("confirm"))
            return new ToolOutcome(_replies.Error("delete_memory_cue removes the saved cue from the library; call it again with confirm: true"));
        var state = _snapshot.Deck(deck);
        if (!state.IsLoaded || state.MemoryPointWith(id) is not { } point) return new ToolOutcome(_replies.Error(state.NoMemoryPointWith(id)));

        _sender.Send(new DeleteMemoryPoint(deck, id, new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        return new ToolOutcome(() => _replies.Deck(deck, $"{point.KindName()} {id} deleted"));
    }
}
