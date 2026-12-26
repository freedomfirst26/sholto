using Sholto.App.Decks.Readiness;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Analysis;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.PadEffects;
using Sholto.Data.Stems;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
using Sholto.Data.VocalClash;

namespace Sholto.App.Tests.Decks.Readiness;

/// <summary>What becomes of every deck command in every state a deck can be in. The commands come from the bus's own types, so one
/// that is added without deciding what it does while its deck is not ready fails here.</summary>
public class DeckCommandReadinessTests
{
    private const DeckNotReadyReason Empty = DeckNotReadyReason.Empty;
    private const DeckNotReadyReason Loading = DeckNotReadyReason.Loading;
    private const DeckNotReadyReason Failed = DeckNotReadyReason.LoadFailed;
    private const DeckNotReadyReason NoStems = DeckNotReadyReason.NoStems;

    // What runs in which situation, in the order of DeckSituation: null = it runs, a reason = it is refused, and that is said.
    private static readonly DeckNotReadyReason?[] Always = [null, null, null, null, null, null, null];
    private static readonly DeckNotReadyReason?[] Remembered = [Empty, null, null, null, null, null, Failed];
    private static readonly DeckNotReadyReason?[] OnTheTrack = [Empty, Loading, Loading, Loading, null, null, Failed];
    private static readonly DeckNotReadyReason?[] OnTheStems = [Empty, Loading, Loading, Loading, NoStems, null, Failed];

    private static readonly Dictionary<Type, DeckNotReadyReason?[]> Expected = new()
    {
        [typeof(LoadSelectedIntoDeck)] = Always,
        [typeof(LoadTrackIntoDeck)] = Always,
        [typeof(SetChannelVolume)] = Always,
        [typeof(SetEq)] = Always,
        [typeof(SetTrim)] = Always,
        [typeof(SetFilter)] = Always,
        [typeof(ToggleHeadphoneCue)] = Always,
        [typeof(SetTempo)] = Always,
        [typeof(CycleTempoRange)] = Always,
        [typeof(ToggleKeyLock)] = Always,
        [typeof(ShiftKey)] = Always,
        [typeof(ResetKeyShift)] = Always,
        [typeof(SelectPadPage)] = Always,
        [typeof(HalveBeatJump)] = Always,
        [typeof(DoubleBeatJump)] = Always,
        [typeof(ChangePadEffectLength)] = Always,
        [typeof(HoldEcho)] = Always,
        [typeof(HoldRoll)] = Always,
        [typeof(HoldCrush)] = Always,
        [typeof(HoldTrans)] = Always,
        [typeof(HoldPadEffect)] = Always,
        [typeof(ToggleTuneEditor)] = Always,
        [typeof(CloseTuneEditor)] = Always,

        [typeof(TogglePlay)] = Remembered,
        [typeof(ToggleStem)] = Remembered,
        [typeof(SoloStem)] = Remembered,
        [typeof(SetStemLevel)] = Remembered,

        [typeof(PressCue)] = OnTheTrack,
        [typeof(RestartTrack)] = OnTheTrack,
        [typeof(SeekDeck)] = OnTheTrack,
        [typeof(BeatJump)] = OnTheTrack,
        [typeof(PressHotCue)] = OnTheTrack,
        [typeof(SetHotCueAtPlayhead)] = OnTheTrack,
        [typeof(DeleteHotCue)] = OnTheTrack,
        [typeof(UpdateHotCue)] = OnTheTrack,
        [typeof(SetHotCueMode)] = OnTheTrack,
        [typeof(AddMarker)] = OnTheTrack,
        [typeof(PressCueLoopCall)] = OnTheTrack,
        [typeof(CallMemoryPoint)] = OnTheTrack,
        [typeof(UpdateMemoryPoint)] = OnTheTrack,
        [typeof(DeleteMemoryPoint)] = OnTheTrack,
        [typeof(DeleteCalledMemory)] = OnTheTrack,
        [typeof(SyncDeck)] = OnTheTrack,
        [typeof(SetTempoBpm)] = OnTheTrack,
        [typeof(QueueTransition)] = OnTheTrack,
        [typeof(ChangeBpmMultiplier)] = OnTheTrack,
        [typeof(ResetDeckToAnalysis)] = OnTheTrack,
        [typeof(AdjustBpm)] = OnTheTrack,
        [typeof(NudgeGrid)] = OnTheTrack,
        [typeof(NudgeGridFine)] = OnTheTrack,
        [typeof(ClickGrid)] = OnTheTrack,
        [typeof(EraseVocalRegion)] = OnTheTrack,
        [typeof(RestoreVocalRegions)] = OnTheTrack,
        [typeof(HalveLoop)] = OnTheTrack,
        [typeof(DoubleLoop)] = OnTheTrack,
        [typeof(ToggleLoopAdjust)] = OnTheTrack,
        [typeof(MoveLoopEdge)] = OnTheTrack,

        [typeof(ToggleBeatLoop)] = OnTheStems,
        [typeof(PressLoopIn)] = OnTheStems,
        [typeof(PressLoopOut)] = OnTheStems,
        [typeof(Reloop)] = OnTheStems,
    };

    // The platter sends a stream of messages: refused without a word.
    private static readonly HashSet<Type> Platter = [typeof(TouchPlatter), typeof(TurnPlatter)];
    private static readonly HashSet<DeckSituation> PlatterWorks =
        [DeckSituation.LoadingOverPlaying, DeckSituation.LoadedNoStems, DeckSituation.LoadedWithStems];

    private static readonly Type[] AllCommands =
        [.. typeof(ICommand).Assembly.GetTypes().Where(t => t.IsValueType && typeof(ICommand).IsAssignableFrom(t))];

    private static readonly Type[] DeckCommands = [.. AllCommands.Where(typeof(IDeckCommand).IsAssignableFrom)];

    public static TheoryData<string, DeckSituation> EveryCommandInEverySituation()
    {
        var cases = new TheoryData<string, DeckSituation>();
        foreach (var command in DeckCommands)
            foreach (var situation in Enum.GetValues<DeckSituation>())
                cases.Add(command.FullName!, situation);
        return cases;
    }

    [Theory]
    [MemberData(nameof(EveryCommandInEverySituation))]
    public void A_command_runs_or_is_refused_by_its_policy(string commandName, DeckSituation situation)
    {
        var command = typeof(ICommand).Assembly.GetType(commandName)!;
        var rig = new ReadinessRig(situation);

        bool ran = rig.Reaches(command);

        if (Platter.Contains(command))
        {
            Assert.Equal(PlatterWorks.Contains(situation), ran);
            Assert.Empty(rig.Refusals);
            return;
        }
        Assert.True(Expected.TryGetValue(command, out var row), $"{command.Name} is a new deck command: say here, and in DeckCommandPolicies, what it does while the deck is not ready.");
        if (row[(int)situation] is { } reason)
        {
            Assert.False(ran);
            Assert.Equal([new DeckNotReady(0, reason)], rig.Refusals);
        }
        else
        {
            Assert.True(ran);
            Assert.Empty(rig.Refusals);
        }
    }

    [Theory]
    [MemberData(nameof(EveryCommandInEverySituation))]
    public void A_release_always_runs(string commandName, DeckSituation situation)
    {
        var command = typeof(ICommand).Assembly.GetType(commandName)!;
        if (!typeof(IHoldCommand).IsAssignableFrom(command)) return;
        var rig = new ReadinessRig(situation);

        Assert.True(rig.Reaches(command, release: true));
        Assert.Empty(rig.Refusals);
    }

    [Fact]
    public void Every_command_with_a_deck_is_a_deck_command()
    {
        var unmarked = AllCommands
            .Where(t => !typeof(IDeckCommand).IsAssignableFrom(t))
            .Where(t => t.GetProperties().Any(p => p.PropertyType == typeof(int) && p.Name.EndsWith("Deck", StringComparison.Ordinal)))
            .Select(t => t.Name);

        Assert.Empty(unmarked);
    }

    [Fact]
    public void Every_command_held_down_is_marked_as_one()
    {
        var unmarked = DeckCommands
            .Where(t => !typeof(IHoldCommand).IsAssignableFrom(t))
            .Where(t => t.GetProperty("Pressed") is not null || t.GetProperty("Touching") is not null)
            .Select(t => t.Name);

        Assert.Empty(unmarked);
    }

    [Fact]
    public void A_deck_command_without_a_policy_cannot_be_registered()
    {
        var rig = new ReadinessRig(DeckSituation.Empty);

        var error = Assert.Throws<InvalidOperationException>(() => rig.Registry.Register(new CountingCommandHandler<UndecidedCommand>()));

        Assert.Contains(nameof(UndecidedCommand), error.Message);
    }
}
