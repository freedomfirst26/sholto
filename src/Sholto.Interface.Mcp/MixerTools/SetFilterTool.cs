using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.MixerTools;

/// <summary>Turns a deck's filter knob. The app publishes no filter state, so the snapshot keeps the value sent.</summary>
public sealed class SetFilterTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "set_filter";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 (left) or 2 (right)." },
            "position": { "type": "number", "minimum": 0, "maximum": 1, "description": "Knob position: 0.5 = filter off, towards 0 = low-pass (dull), towards 1 = high-pass (thin)." }
          },
          "required": ["deck", "position"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Set a deck's filter knob. Sholto does not report the filter back: the state shows the last value sent here.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var position = arguments.Number("position", 0, 1);

        _sender.Send(new SetFilter(deck, position, new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        _snapshot.Deck(deck).FilterSent = position;
        return new ToolOutcome(_replies.Deck(deck, "filter sent; Sholto does not report the filter back"));
    }
}
