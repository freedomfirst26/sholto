using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.Tests.ViewModels;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>The deck view model projects the phrase transition: its window on the waveform and minimap, and the
/// ride-along of the paused incoming deck while queued.</summary>
[Collection(DeckViewModelCollection.Name)]
public class DeckViewModelTransitionTests
{
    private readonly DeckViewModelRig rig = new();

    // Deck 0 plays out (0.5 s + 2 s bars); deck 1 comes in (0.25 s + 1.875 s bars), 3 minutes long.
    private const double OutFirst = 0.5, OutBar = 2.0, InFirst = 0.25, InBar = 1.875;

    private static TransitionChanged Armed(int barsToGo = 4) =>
        new(TransitionStage.Armed, 0, 1, 16, 32, 0, barsToGo, 0, false, TransitionRefusal.None);

    private void Grids()
    {
        rig.Bus.Publish(new DeckSectionsChanged(0, [], new DeckPhraseGrid(0, 8), OutFirst, OutBar, 90));
        rig.Bus.Publish(new DeckSectionsChanged(1, [], new DeckPhraseGrid(0, 8), InFirst, InBar, 96));
    }

    private void Frame(int deck, double seconds, double duration) =>
        rig.Bus.Publish(new DeckFrame(deck, seconds / duration, seconds, 1.0, false, false, -1));

    [Fact]
    public void Deck_view_model_follows_transition_changed()
    {
        Grids();
        var outgoing = rig.Deck;
        var incoming = rig.NewDeck(1);
        Assert.Null(outgoing.TransitionWindow);
        Assert.Null(outgoing.TransitionLineSec);

        rig.Bus.Publish(Armed());

        Assert.Equal(OutFirst + 16 * OutBar, outgoing.TransitionLineSec!.Value, 9);
        Assert.Equal(outgoing.TransitionLineSec, outgoing.TransitionEndSec);
        Assert.True(outgoing.TransitionWindow!.IsOutgoing);
        Assert.Equal(InFirst + 32 * InBar, incoming.TransitionLineSec!.Value, 9);
        Assert.False(incoming.TransitionWindow!.IsOutgoing);
        Assert.Contains(nameof(DeckViewModel.TransitionWindow), rig.Changed);
        Assert.Contains(nameof(DeckViewModel.TransitionLineSec), rig.Changed);

        rig.Bus.Publish(new TransitionChanged(TransitionStage.Cancelled, 0, 1, 16, 32, 0, 0, 0, false, TransitionRefusal.None));

        Assert.Null(outgoing.TransitionWindow);
        Assert.Null(outgoing.TransitionEndSec);
        Assert.Null(incoming.TransitionWindow);
    }

    [Fact]
    public void Incoming_deck_rides_along_while_armed()
    {
        var incoming = rig.NewDeck(1);
        var duration = rig.SomeTrack.Duration.TotalSeconds;
        rig.Bus.Publish(rig.Content(1, DeckLoadState.Loaded, true, rig.AnalysisWithBasic(), rig.SomeTrack));
        Grids();
        Frame(1, 5.0, duration);
        Assert.Equal(5.0 / duration, incoming.PlayPosition, 9);

        rig.Bus.Publish(Armed());
        Frame(0, OutFirst + 12.5 * OutBar, 200);
        double first = incoming.PlayPosition;
        Assert.Equal((InFirst + 28.5 * InBar) / duration, first, 9);

        Frame(0, OutFirst + 13.0 * OutBar, 200);
        Assert.Equal((InFirst + 29.0 * InBar) / duration, incoming.PlayPosition, 9);
        Assert.True(incoming.PlayPosition > first);
        Assert.Equal(5.0, incoming.PlaybackSeconds);

        // Pre-roll: the deck itself moves now, so the picture goes back to its real playhead.
        rig.Bus.Publish(new TransitionChanged(TransitionStage.PreRoll, 0, 1, 16, 32, 0, 2, 0, false, TransitionRefusal.None));
        Assert.Equal(5.0 / duration, incoming.PlayPosition, 9);
    }

    [Fact]
    public void The_outgoing_deck_does_not_ride_along()
    {
        var duration = rig.SomeTrack.Duration.TotalSeconds;
        rig.Bus.Publish(rig.Content(0, DeckLoadState.Loaded, true, rig.AnalysisWithBasic(), rig.SomeTrack));
        Grids();
        Frame(0, 20.0, duration);
        rig.Bus.Publish(Armed());

        Frame(1, 40.0, duration);

        Assert.Equal(20.0 / duration, rig.Deck.PlayPosition, 9);
    }
}
