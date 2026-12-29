using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.MixerTools;

/// <summary>Sets a deck's filter.</summary>
public sealed class SetFilterTool(ICommandSender sender, IToolReplies replies) : IMcpTool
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
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Set a deck's filter. The state shows what the deck plays with, whoever set it last, you or the DJ. Loading a track switches the filter off.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var position = arguments.Number("position", 0, 1);

        _sender.Send(new SetFilter(deck, position, new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        return new ToolOutcome(() => _replies.Deck(deck));
    }
}
