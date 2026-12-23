using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Renames or recolours a memory cue or a saved loop; its place and its star stay.</summary>
public sealed class EditMemoryCueTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "edit_memory_cue";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 or 2." },
            "id": { "type": "integer", "description": "The id of a memory cue or a saved loop on this deck, from get_state's memory_cues or saved_loops." },
            "name": { "type": "string", "maxLength": 64, "description": "The new name, at most 64 characters. Empty clears the name; left out, it stays." },
            "colour": {
              "type": "string",
              "enum": ["pink", "red", "orange", "yellow", "green", "aqua", "blue", "purple"],
              "description": "The new colour. Left out, it stays."
            }
          },
          "required": ["deck", "id"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Rename or recolour a memory cue or a saved loop. Give a name, a colour or both; what is left out stays.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var id = arguments.MemoryPointId();
        var edit = new CueEdit(arguments);

        var state = _snapshot.Deck(deck);
        if (!state.IsLoaded || state.MemoryPointWith(id) is not { } point) return new ToolOutcome(_replies.Error(state.NoMemoryPointWith(id)));

        var edited = point with { Name = edit.NameAfter(point.Name), Colour = edit.ColourAfter(point.Colour) };
        _sender.Send(new UpdateMemoryPoint(deck, edited, new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        return new ToolOutcome(() => _replies.Deck(deck, $"{point.KindName()} {id} changed"));
    }
}
