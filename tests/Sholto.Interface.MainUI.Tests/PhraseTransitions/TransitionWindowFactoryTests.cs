using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.PhraseTransitions;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>The window each deck shows: the outgoing deck's on its phrase line, the incoming deck's on the bar that
/// lands there, nothing when no transition is under way.</summary>
public class TransitionWindowFactoryTests
{
    private readonly TransitionWindowFactory _factory = new();
    private readonly DeckBarClock _clock = new(0.5, 2.0);

    private static TransitionChanged Changed(TransitionStage stage, int lengthBars = 0) =>
        new(stage, 0, 1, 16, 32, lengthBars, 6, 0, false, TransitionRefusal.None);

    [Fact]
    public void Outgoing_window_sits_on_FromBar()
    {
        var window = _factory.Create(Changed(TransitionStage.Armed), TransitionShape.Blend, 0, _clock);

        Assert.NotNull(window);
        Assert.Equal(32.5, window.LineSec, 9);
        Assert.Equal(32.5, window.EndSec, 9);
        Assert.True(window.IsOutgoing);
        Assert.Equal(TransitionStage.Armed, window.Stage);
        Assert.Equal(6, window.BarsToGo);
    }

    [Fact]
    public void Incoming_window_sits_on_ToBar()
    {
        var window = _factory.Create(Changed(TransitionStage.PreRoll), TransitionShape.Blend, 1, _clock);

        Assert.NotNull(window);
        Assert.Equal(64.5, window.LineSec, 9);
        Assert.False(window.IsOutgoing);
    }

    [Fact]
    public void Window_ends_LengthBars_after_the_line()
    {
        var window = _factory.Create(Changed(TransitionStage.Running, lengthBars: 8), TransitionShape.Blend, 0, _clock);

        Assert.NotNull(window);
        Assert.Equal(48.5, window.EndSec, 9);
        Assert.Equal(8, window.LengthBars);
        Assert.Equal(0, window.OutgoingDeck);
    }

    [Fact]
    public void The_window_carries_the_shape() =>
        Assert.Equal(TransitionShape.Cut, _factory.Create(Changed(TransitionStage.Armed), TransitionShape.Cut, 1, _clock)!.Shape);

    [Theory]
    [InlineData(TransitionStage.Idle)]
    [InlineData(TransitionStage.Done)]
    [InlineData(TransitionStage.Cancelled)]
    [InlineData(TransitionStage.Refused)]
    public void Idle_gives_no_window(TransitionStage stage) =>
        Assert.Null(_factory.Create(Changed(stage), TransitionShape.Blend, 0, _clock));

    [Fact]
    public void A_deck_outside_the_transition_or_without_a_grid_gives_no_window()
    {
        Assert.Null(_factory.Create(Changed(TransitionStage.Armed), TransitionShape.Blend, 2, _clock));
        Assert.Null(_factory.Create(Changed(TransitionStage.Armed), TransitionShape.Blend, 0, new DeckBarClock(0.5, 0)));
    }
}
