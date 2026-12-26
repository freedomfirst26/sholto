using Sholto.Data.Analysis;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Loops;
using Sholto.Data.Mixer;
using Sholto.Data.PadEffects;
using Sholto.Data.Stems;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
using Sholto.Data.VocalClash;

namespace Sholto.App.Decks.Readiness;

/// <summary>The one table that says what every deck command does while its deck is not ready. A new deck command does not register
/// until it is in here (see <see cref="ReadinessGatedCommandRegistry"/>).</summary>
public sealed class DeckCommandPolicies
{
    private readonly Dictionary<Type, DeckCommandPolicy> _policies = new()
    {
        // The deck's own controls, and what puts a track on it.
        [typeof(LoadSelectedIntoDeck)] = DeckCommandPolicy.Always,
        [typeof(LoadTrackIntoDeck)] = DeckCommandPolicy.Always,
        [typeof(SetChannelVolume)] = DeckCommandPolicy.Always,
        [typeof(SetEq)] = DeckCommandPolicy.Always,
        [typeof(SetTrim)] = DeckCommandPolicy.Always,
        [typeof(SetFilter)] = DeckCommandPolicy.Always,
        [typeof(ToggleHeadphoneCue)] = DeckCommandPolicy.Always,
        [typeof(SetTempo)] = DeckCommandPolicy.Always,
        [typeof(CycleTempoRange)] = DeckCommandPolicy.Always,
        [typeof(ToggleKeyLock)] = DeckCommandPolicy.Always,
        [typeof(ShiftKey)] = DeckCommandPolicy.Always,
        [typeof(ResetKeyShift)] = DeckCommandPolicy.Always,
        [typeof(SelectPadPage)] = DeckCommandPolicy.Always,
        [typeof(HalveBeatJump)] = DeckCommandPolicy.Always,
        [typeof(DoubleBeatJump)] = DeckCommandPolicy.Always,
        [typeof(ChangePadEffectLength)] = DeckCommandPolicy.Always,
        [typeof(HoldEcho)] = DeckCommandPolicy.Always,
        [typeof(HoldRoll)] = DeckCommandPolicy.Always,
        [typeof(HoldCrush)] = DeckCommandPolicy.Always,
        [typeof(HoldTrans)] = DeckCommandPolicy.Always,
        [typeof(HoldPadEffect)] = DeckCommandPolicy.Always,
        [typeof(ToggleTuneEditor)] = DeckCommandPolicy.Always,
        [typeof(CloseTuneEditor)] = DeckCommandPolicy.Always,

        // Settings for the track.
        [typeof(TogglePlay)] = DeckCommandPolicy.Remember,
        [typeof(ToggleStem)] = DeckCommandPolicy.Remember,
        [typeof(SoloStem)] = DeckCommandPolicy.Remember,
        [typeof(SetStemLevel)] = DeckCommandPolicy.Remember,

        // The platter.
        [typeof(TouchPlatter)] = DeckCommandPolicy.WhileHeard,
        [typeof(TurnPlatter)] = DeckCommandPolicy.WhileHeard,

        // Positions in the track.
        [typeof(PressCue)] = DeckCommandPolicy.NeedsTrack,
        [typeof(RestartTrack)] = DeckCommandPolicy.NeedsTrack,
        [typeof(SeekDeck)] = DeckCommandPolicy.NeedsTrack,
        [typeof(BeatJump)] = DeckCommandPolicy.NeedsTrack,
        [typeof(PressHotCue)] = DeckCommandPolicy.NeedsTrack,
        [typeof(SetHotCueAtPlayhead)] = DeckCommandPolicy.NeedsTrack,
        [typeof(DeleteHotCue)] = DeckCommandPolicy.NeedsTrack,
        [typeof(UpdateHotCue)] = DeckCommandPolicy.NeedsTrack,
        [typeof(SetHotCueMode)] = DeckCommandPolicy.NeedsTrack,
        [typeof(AddMarker)] = DeckCommandPolicy.NeedsTrack,
        [typeof(PressCueLoopCall)] = DeckCommandPolicy.NeedsTrack,
        [typeof(CallMemoryPoint)] = DeckCommandPolicy.NeedsTrack,
        [typeof(UpdateMemoryPoint)] = DeckCommandPolicy.NeedsTrack,
        [typeof(DeleteMemoryPoint)] = DeckCommandPolicy.NeedsTrack,
        [typeof(DeleteCalledMemory)] = DeckCommandPolicy.NeedsTrack,

        // The track's tempo, grid and vocal bars.
        [typeof(SyncDeck)] = DeckCommandPolicy.NeedsTrack,
        [typeof(SetTempoBpm)] = DeckCommandPolicy.NeedsTrack,
        [typeof(QueueTransition)] = DeckCommandPolicy.NeedsTrack,
        [typeof(ChangeBpmMultiplier)] = DeckCommandPolicy.NeedsTrack,
        [typeof(ResetDeckToAnalysis)] = DeckCommandPolicy.NeedsTrack,
        [typeof(AdjustBpm)] = DeckCommandPolicy.NeedsTrack,
        [typeof(NudgeGrid)] = DeckCommandPolicy.NeedsTrack,
        [typeof(NudgeGridFine)] = DeckCommandPolicy.NeedsTrack,
        [typeof(ClickGrid)] = DeckCommandPolicy.NeedsTrack,
        [typeof(EraseVocalRegion)] = DeckCommandPolicy.NeedsTrack,
        [typeof(RestoreVocalRegions)] = DeckCommandPolicy.NeedsTrack,

        // Loops. The ones that change a running loop need no more than the track: without stems there is none running.
        [typeof(ToggleBeatLoop)] = DeckCommandPolicy.NeedsStems,
        [typeof(PressLoopIn)] = DeckCommandPolicy.NeedsStems,
        [typeof(PressLoopOut)] = DeckCommandPolicy.NeedsStems,
        [typeof(Reloop)] = DeckCommandPolicy.NeedsStems,
        [typeof(HalveLoop)] = DeckCommandPolicy.NeedsTrack,
        [typeof(DoubleLoop)] = DeckCommandPolicy.NeedsTrack,
        [typeof(ToggleLoopAdjust)] = DeckCommandPolicy.NeedsTrack,
        [typeof(MoveLoopEdge)] = DeckCommandPolicy.NeedsTrack,
    };

    /// <summary>The policy of a deck command. Throws for one that has none: whoever adds a deck command decides it here.</summary>
    public DeckCommandPolicy Of(Type command) => _policies.TryGetValue(command, out var policy)
        ? policy
        : throw new InvalidOperationException(
            $"{command.Name} acts on a deck but has no {nameof(DeckCommandPolicy)}: say in {nameof(DeckCommandPolicies)} what it does while the deck is not ready.");
}
