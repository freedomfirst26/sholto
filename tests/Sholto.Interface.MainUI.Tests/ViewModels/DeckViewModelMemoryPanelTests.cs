using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Loops;
using Sholto.Data.Mixer;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests.ViewModels;

/// <summary>The deck view model feeds its memory panel from the App's events and forwards the waveform's mouse
/// editing as commands for its deck.</summary>
[Collection(DeckViewModelCollection.Name)]
public class DeckViewModelMemoryPanelTests
{
    private readonly DeckViewModelRig rig = new();

    [Fact]
    public void Memory_points_the_grid_and_the_running_loop_reach_the_panel()
    {
        rig.Bus.Publish(new DeckSectionsChanged(0, [], new DeckPhraseGrid(0, 8), 0, 2.0, 60));
        rig.Bus.Publish(new DeckMemoryChanged(0,
        [
            new MemoryPoint(1, 10.0, null, CueColour.Red, null, false),
            new MemoryPoint(2, 20.0, 24.0, CueColour.Orange, null, true),
        ]));
        rig.Bus.Publish(new DeckLoopChanged(0, true, 20.0, 24.0));

        var rows = rig.Deck.MemoryPanel.Rows;
        Assert.Equal([1, 2], rows.Select(r => r.Id));
        Assert.Equal("6.1", rows[0].Position);
        Assert.True(rows[1].IsRunning);
        Assert.Equal(1, rig.Deck.MemoryPanel.CueCount);
        Assert.Equal(1, rig.Deck.MemoryPanel.LoopCount);
    }

    [Fact]
    public void Another_decks_memory_does_not_reach_this_panel()
    {
        rig.Bus.Publish(new DeckMemoryChanged(1, [new MemoryPoint(1, 10.0, null, CueColour.Red, null, false)]));

        Assert.Empty(rig.Deck.MemoryPanel.Rows);
    }

    [Fact]
    public void Toggling_the_panel_notifies_IsMemoryPanelOpen()
    {
        rig.Deck.ToggleMemoryPanel();
        Assert.True(rig.Deck.IsMemoryPanelOpen);
        rig.Deck.CloseMemoryPanel();

        Assert.False(rig.Deck.IsMemoryPanelOpen);
        Assert.Equal(2, rig.Changed.Count(n => n == nameof(DeckViewModel.IsMemoryPanelOpen)));
    }

    [Fact]
    public void Waveform_clicks_and_drags_are_commands_for_this_deck()
    {
        var calls = rig.Record<CallMemoryPoint>();
        var updates = rig.Record<UpdateMemoryPoint>();
        var edges = rig.Record<MoveLoopEdge>();
        var deck = rig.NewDeck(1);
        rig.Bus.Publish(new DeckMemoryChanged(1, [new MemoryPoint(4, 10.0, null, CueColour.Red, "Drop", false)]));

        deck.ClickMemoryPoint(4);
        deck.DragMemoryPoint(4, 11.0, null, snap: true);
        deck.DragLoopEdge(LoopEdge.In, 8.0);

        Assert.Equal((1, 4), (Assert.Single(calls.Received).Deck, calls.Received[0].Id));
        Assert.Equal(new MemoryPoint(4, 11.0, null, CueColour.Red, "Drop", false), Assert.Single(updates.Received).Point);
        Assert.Equal((1, LoopEdge.In, 8.0), (edges.Received[0].Deck, edges.Received[0].Edge, edges.Received[0].Sec));
    }
}
