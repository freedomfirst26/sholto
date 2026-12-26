using Avalonia.Controls;
using Avalonia.Threading;
using Sholto.Data.Loading;

namespace Sholto.Interface.MainUI.Tests.Views;

/// <summary>The replace-a-playing-deck warning in the real main window: across the deck it is about, and only there.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class LoadWarningXamlTests
{
    [Fact]
    public async Task The_warning_covers_the_deck_that_would_be_replaced_and_moves_with_it()
    {
        var rig = await TrackListDragRig.CreateAsync();
        var window = rig.Window;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            var deck1 = window.FindControl<Border>("LoadWarningDeck1")!;
            var deck2 = window.FindControl<Border>("LoadWarningDeck2")!;
            Assert.False(deck1.IsEffectivelyVisible);
            Assert.False(deck2.IsEffectivelyVisible);

            Pending(rig, true, 1);
            Assert.False(deck1.IsEffectivelyVisible);
            Assert.True(deck2.IsEffectivelyVisible);
            Assert.True(deck2.Bounds.Width > 0.9 * window.Bounds.Width);
            Assert.False(deck2.IsHitTestVisible);

            // A load on the other deck takes the one warning over.
            Pending(rig, true, 0);
            Assert.True(deck1.IsEffectivelyVisible);
            Assert.False(deck2.IsEffectivelyVisible);

            Pending(rig, false, 0);
            Assert.False(deck1.IsEffectivelyVisible);
        }
        finally { window.Close(); }
    }

    private static void Pending(TrackListDragRig rig, bool pending, int deck)
    {
        rig.Library.Bus.Publish(new LoadConfirmPending(pending, deck, "In", "Out", 90));
        Dispatcher.UIThread.RunJobs();
    }
}
