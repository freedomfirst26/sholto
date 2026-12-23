using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.MixerTools;

/// <summary>Moves the crossfader.</summary>
public sealed class SetCrossfaderTool(ICommandSender sender, IToolReplies replies) : IMcpTool
{
    private const string Name = "set_crossfader";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "position": { "type": "number", "minimum": 0, "maximum": 1, "description": "0 = only deck 1 is heard, 0.5 = both, 1 = only deck 2 is heard." }
          },
          "required": ["position"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Move the crossfader between deck 1 and deck 2. Takes effect at once; it does not fade over time.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var position = arguments.Number("position", 0, 1);

        _sender.Send(new SetCrossfader(position, new Origin(InterfaceIds.Mcp, Name, "call")));
        return new ToolOutcome(() => _replies.Mixer());
    }
}
