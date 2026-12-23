using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.MixerTools;

/// <summary>Moves a deck's channel fader.</summary>
public sealed class SetVolumeTool(ICommandSender sender, IToolReplies replies) : IMcpTool
{
    private const string Name = "set_volume";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck: 1 (left) or 2 (right)." },
            "value": { "type": "number", "minimum": 0, "maximum": 1, "description": "Fader position: 0 = silent, 1 = full." }
          },
          "required": ["deck", "value"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Set a deck's channel volume fader.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var value = arguments.Number("value", 0, 1);

        _sender.Send(new SetChannelVolume(deck, value, new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        return new ToolOutcome(() => _replies.Deck(deck));
    }
}
