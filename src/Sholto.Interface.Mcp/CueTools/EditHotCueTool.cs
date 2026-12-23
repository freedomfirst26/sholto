using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Renames or recolours a saved hot cue; its place and mode stay.</summary>
public sealed class EditHotCueTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "edit_hot_cue";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 or 2." },
            "pad": { "type": "integer", "minimum": 1, "maximum": 8, "description": "The hot cue pad, 1 to 8. It must hold a cue." },
            "name": { "type": "string", "maxLength": 64, "description": "The new name, at most 64 characters. Empty clears the name; left out, it stays." },
            "colour": {
              "type": "string",
              "enum": ["pink", "red", "orange", "yellow", "green", "aqua", "blue", "purple"],
              "description": "The new colour. Left out, it stays."
            }
          },
          "required": ["deck", "pad"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Rename or recolour the hot cue saved on a pad. Give a name, a colour or both; what is left out stays.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var pad = arguments.Pad();
        var edit = new CueEdit(arguments);

        if (!_snapshot.Deck(deck).IsLoaded) return new ToolOutcome(_replies.Error($"deck {deck + 1} has no track loaded"));
        if (_snapshot.Deck(deck).HotCueOn(pad) is not { } cue) return new ToolOutcome(_replies.Error($"pad {pad + 1} has no cue"));

        _sender.Send(new UpdateHotCue(deck, pad, edit.ColourAfter(cue.Colour), edit.NameAfter(cue.Name),
            new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        return new ToolOutcome(() => _replies.Deck(deck, $"hot cue {pad + 1} changed"));
    }
}
