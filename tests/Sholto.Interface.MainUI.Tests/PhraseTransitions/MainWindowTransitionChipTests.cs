using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.PhraseTransitions;

/// <summary>The countdown chip in the real main window: in the sync strip, bound to the main view model's chip.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class MainWindowTransitionChipTests
{
    [Fact]
    public async Task Chip_sits_in_the_sync_strip()
    {
        var rig = await TrackListDragRig.CreateAsync();
        var window = rig.Window;
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            var strip = window.FindControl<Border>("SyncStrip")!;
            var chip = window.FindControl<TransitionChip>("TransitionChip")!;

            Assert.Contains(chip, strip.GetLogicalDescendants());
            Assert.Same(rig.Vm.TransitionChip, chip.DataContext);

            // Queued with only the outgoing deck playing: the phase meter is hidden, the chip still shows.
            rig.Library.Bus.Publish(new TransitionChanged(
                TransitionStage.Armed, 0, 1, 16, 32, 0, 6, 0, true, TransitionRefusal.None));
            Dispatcher.UIThread.RunJobs();

            Assert.True(chip.FindControl<Border>("Chip")!.IsEffectivelyVisible);
        }
        finally { window.Close(); }
    }
}
