using System.Globalization;
using Microsoft.Extensions.Options;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
using Sholto.Interface.Mcp.Snapshot;
using Sholto.Interface.Mcp.Tooling;

namespace Sholto.Interface.Mcp.DeckTools;

/// <summary><c>set_tempo</c>: play a deck at a BPM inside its tempo range, wherever the physical fader is. Refused on the deck a
/// transition is bringing in, because the transition keeps that deck at the other one's tempo. The answer checks the BPM the
/// deck ended up at.</summary>
public sealed class SetTempoTool(ICommandSender sender, IAppSnapshot snapshot, IToolReplies replies,
    IOptions<McpOptions> options) : IMcpTool
{
    // Sanity bounds on the input, repeated in the schema; the deck's tempo range is the real limit.
    private const double MinBpm = 20;
    private const double MaxBpm = 300;

    private const string Schema = """
        {
          "type": "object",
          "properties": {
            "deck": { "type": "integer", "minimum": 1, "maximum": 2, "description": "The deck to change: 1 (left) or 2 (right)." },
            "bpm": { "type": "number", "minimum": 20, "maximum": 300, "description": "The tempo wanted, in beats per minute. It must be within the deck's current tempo range." }
          },
          "required": ["deck", "bpm"],
          "additionalProperties": false
        }
        """;

    private readonly ICommandSender _sender = sender;
    private readonly IAppSnapshot _snapshot = snapshot;
    private readonly IToolReplies _replies = replies;
    private readonly McpOptions _options = options.Value;

    public ToolDescriptor Descriptor { get; } = new("set_tempo",
        "Set a deck's tempo in BPM, also after a sync. Refused outside the deck's tempo range and on a deck a transition is bringing in. A deck locked to the other one lets go of the lock; if the other deck follows this one, it changes too.",
        Schema);

    public ToolOutcome Invoke(ToolArguments arguments)
    {
        var deck = arguments.Deck();
        var bpm = arguments.Number("bpm", MinBpm, MaxBpm);

        var state = _snapshot.Deck(deck);
        var tempo = state.Tempo;
        if (tempo.SourceBpm <= 0 || tempo.TempoRange <= 0)
            return new ToolOutcome(_replies.Error($"deck {deck + 1} has no analysed tempo yet"));

        if (IncomingRefusal(deck) is { } refusal) return new ToolOutcome(_replies.Error(refusal));

        var neutral = NeutralBpm(tempo);
        var lowest = neutral * (1 - tempo.TempoRange);
        var highest = neutral * (1 + tempo.TempoRange);
        // The ends of the range are reachable: rounding must not push them out.
        if (bpm < lowest - _options.TempoToleranceBpm || bpm > highest + _options.TempoToleranceBpm)
            return new ToolOutcome(_replies.Error(string.Create(CultureInfo.InvariantCulture,
                $"{bpm:F2} BPM is outside deck {deck + 1}'s tempo range ({lowest:F2} to {highest:F2} BPM)")));

        _sender.Send(new SetTempoBpm(deck, bpm, new Origin(InterfaceIds.Mcp, Descriptor.Name, "call", deck)));
        return new ToolOutcome(() => Math.Abs(state.Tempo.EffectiveBpm - bpm) <= _options.TempoToleranceBpm
            ? _replies.Deck(deck, "tempo set")
            : _replies.Error(string.Create(CultureInfo.InvariantCulture,
                $"deck {deck + 1} stayed at {state.Tempo.EffectiveBpm:F2} BPM")));
    }

    /// <summary>Why a deck a transition is bringing in cannot have its own tempo, or null when it can.</summary>
    private string? IncomingRefusal(int deck)
    {
        var transition = _snapshot.Mix.Transition;
        if (transition.ToDeck != deck) return null;
        return transition.Stage switch
        {
            TransitionStage.Armed or TransitionStage.PreRoll =>
                $"deck {deck + 1} is queued to come in on deck {2 - deck} and will take its tempo: cancel the transition first, or set deck {2 - deck}'s tempo",
            // Past the line it can no longer be cancelled.
            TransitionStage.Running =>
                $"deck {deck + 1} is coming in on deck {2 - deck} and takes its tempo: wait for the transition to finish, or set deck {2 - deck}'s tempo",
            _ => null,
        };
    }

    /// <summary>The deck's BPM with the fader in the middle. Taken from the BPM the app reports now, with the fader's
    /// share of the playback speed divided out: with a half/double override on, the app counts the multiplier in both
    /// the speed and the BPM, so SourceBpm x multiplier is not the BPM the deck shows.</summary>
    private double NeutralBpm(in DeckTempoChanged tempo)
    {
        var multiplier = tempo.BpmMultiplier > 0 ? tempo.BpmMultiplier : 1;
        return tempo.EffectiveBpm > 0 && tempo.PlaybackSpeed > 0
            ? tempo.EffectiveBpm / (tempo.PlaybackSpeed / multiplier)
            : tempo.SourceBpm * multiplier;
    }
}
