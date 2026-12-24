using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.PhraseTransitions;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>The ride-along: while queued, the paused incoming deck shows the bar that will be under its playhead.</summary>
public class RideAlongProjectorTests
{
    private readonly RideAlongProjector _projector = new();
    private readonly DeckBarClock _outgoing = new(0.5, 2.0);
    private readonly DeckBarClock _incoming = new(0.25, 1.875);

    private static TransitionChanged Changed(TransitionStage stage) =>
        new(stage, 0, 1, 16, 32, 0, 4, 0, false, TransitionRefusal.None);

    [Fact]
    public void Projects_the_incoming_bar()
    {
        double outgoingSec = _outgoing.Seconds(12.5);

        var sec = _projector.Project(Changed(TransitionStage.Armed), 1, outgoingSec, _incoming, _outgoing);

        Assert.NotNull(sec);
        Assert.Equal(_incoming.Seconds(28.5), sec.Value, 9);
    }

    [Theory]
    [InlineData(TransitionStage.Idle)]
    [InlineData(TransitionStage.PreRoll)]
    [InlineData(TransitionStage.Running)]
    [InlineData(TransitionStage.Done)]
    [InlineData(TransitionStage.Cancelled)]
    [InlineData(TransitionStage.Refused)]
    public void No_projection_unless_armed(TransitionStage stage) =>
        Assert.Null(_projector.Project(Changed(stage), 1, 20, _incoming, _outgoing));

    [Fact]
    public void No_projection_for_the_outgoing_deck_or_without_grids()
    {
        Assert.Null(_projector.Project(Changed(TransitionStage.Armed), 0, 20, _outgoing, _incoming));
        Assert.Null(_projector.Project(Changed(TransitionStage.Armed), 1, 20, new DeckBarClock(0, 0), _outgoing));
        Assert.Null(_projector.Project(Changed(TransitionStage.Armed), 1, 20, _incoming, new DeckBarClock(0, 0)));
    }

    /// <summary>A set list's planned join can be a hundred bars away: until it is near the deck shows its own playhead.</summary>
    [Fact]
    public void No_projection_while_a_planned_join_is_still_far()
    {
        Assert.Null(_projector.Project(Changed(TransitionStage.Armed) with { BarsToGo = 34 }, 1, 20, _incoming, _outgoing));
        Assert.NotNull(_projector.Project(Changed(TransitionStage.Armed) with { BarsToGo = 33 }, 1, 20, _incoming, _outgoing));
    }
}
