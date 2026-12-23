using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.CueTools;

/// <summary>Stops the running loop; the track plays on from where it is.</summary>
public sealed class ExitLoopTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "exit_loop";

    /// <summary>The length the 4 BEAT button sends. With a loop running it exits it, whatever the loop's length.</summary>
    private const int FourBeatButtonBars = 4;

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
        "Stop the deck's loop; the track carries on from where it is. With no loop running, nothing changes.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        // The Command is a toggle: sent with no loop running, it would start one.
        if (!_snapshot.Deck(deck).Loop.Active) return new ToolOutcome(_replies.Deck(deck, "no loop running"));

        _sender.Send(new ToggleBeatLoop(deck, FourBeatButtonBars, new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        return new ToolOutcome(() => _snapshot.Deck(deck).Loop.Active
            ? _replies.Error("the loop is still running")
            : _replies.Deck(deck, "loop off"));
    }
}
