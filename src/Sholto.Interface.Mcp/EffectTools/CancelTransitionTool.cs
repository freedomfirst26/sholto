using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.EffectTools;

/// <summary><c>cancel_transition</c>: drop a queued phrase transition, by sending the queue Command again for the queued
/// deck. With nothing queued it sends nothing, because that would queue one.</summary>
public sealed class CancelTransitionTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "cancel_transition";

    private const string Schema = """
        { "type": "object", "properties": {}, "required": [], "additionalProperties": false }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Cancel the queued transition before its IN marker: the queued deck goes back to its cue and nothing else changes. Does nothing when none is queued or it is already running.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var transition = _snapshot.Mix.Transition;
        if (transition.Stage is not (TransitionStage.Armed or TransitionStage.PreRoll))
            return new ToolOutcome(_replies.Transition());

        int deck = transition.ToDeck;
        _sender.Send(new QueueTransition(deck, new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        return new ToolOutcome(() => _replies.Transition());
    }
}
