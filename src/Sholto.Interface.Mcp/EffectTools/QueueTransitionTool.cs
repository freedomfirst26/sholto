using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.EffectTools;

/// <summary><c>queue_transition</c>: queue a phrase transition. The Command cancels when it is sent for a deck already
/// queued, so this never sends it then.</summary>
public sealed class QueueTransitionTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies) : IMcpTool
{
    private const string Name = "queue_transition";

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "to_deck": { "type": "integer", "enum": [1, 2], "description": "The paused deck to bring in: 1 or 2." }
          },
          "required": ["to_deck"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;

    public ToolDescriptor Descriptor { get; } = new(Name,
        "Start the paused deck on the playing deck's next phrase line, matched in tempo and bar. Sholto handles the timing and any stems the DJ picked in the transition editor; it never moves the faders, the crossfader, EQ or filter and never stops the old deck. The DJ does the mix, from the IN marker (the phrase line) to the OUT marker length_bars later.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        int deck = arguments.Deck("to_deck");
        if (!_snapshot.Mix.PhraseTransitionsOn)
            return new ToolOutcome(_replies.Error(
                """phrase transitions are off: set "Features": { "PhraseTransitions": true } in ~/.config/sholto/settings.json and restart Sholto"""));

        var transition = _snapshot.Mix.Transition;
        bool queued = transition.Stage is TransitionStage.Armed or TransitionStage.PreRoll;
        if (queued && transition.ToDeck == deck) return new ToolOutcome(_replies.Transition());
        if (queued || transition.Stage == TransitionStage.Running)
            return new ToolOutcome(_replies.Error("a transition is already under way"));

        _sender.Send(new QueueTransition(deck, new Origin(InterfaceIds.Mcp, Name, "call", deck)));
        return new ToolOutcome(Settled);
    }

    private ToolResult Settled()
    {
        var transition = _snapshot.Mix.Transition;
        return transition.Stage == TransitionStage.Refused
            ? _replies.Error($"the app refused the transition: {transition.Why}")
            : _replies.Transition();
    }
}
