using Sholto.Data.Cues;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Taps the transport CUE button: down, then up.</summary>
public sealed class CueTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "cue";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 or 2." }
          },
          "required": ["deck"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Tap the deck's CUE button. Playing: stop and return to the cue point. Paused away from the cue point: " +
        "set the cue point here. Paused on the cue point: nothing changes.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        if (!_snapshot.Deck(deck).IsLoaded) return new ToolOutcome(_replies.Error($"deck {deck + 1} has no track loaded"));

        var origin = new Origin(InterfaceIds.Mcp, Name, "call", deck);
        _sender.Send(new PressCue(deck, true, origin));
        _sender.Send(new PressCue(deck, false, origin));
        return new ToolOutcome(() => _replies.Deck(deck));
    }
}
