using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.MixerTools;

/// <summary>Sets one EQ band of a deck.</summary>
public sealed class SetEqTool(ICommandSender sender, IToolReplies replies) : IMcpTool
{
    private const string Name = "set_eq";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 (left) or 2 (right)." },
            "band": { "type": "string", "enum": ["low", "mid", "high"], "description": "The EQ band." },
            "value": { "type": "number", "minimum": 0, "maximum": 1, "description": "Knob position: 0 = cut fully, 0.5 = flat, 1 = boost fully." }
          },
          "required": ["deck", "band", "value"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IToolReplies _replies = replies;

    // In the bus's band order: 0 low, 1 mid, 2 high.
    private readonly string[] _bands = ["low", "mid", "high"];

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Set one EQ band of a deck. The state shows what the deck plays with, whoever set it last, you or the DJ. Loading a track sets the EQ back to flat.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var band = Array.IndexOf(_bands, arguments.Choice("band", _bands));
        var value = arguments.Number("value", 0, 1);

        _sender.Send(new SetEq(deck, band, value, new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        return new ToolOutcome(() => _replies.Deck(deck));
    }
}
