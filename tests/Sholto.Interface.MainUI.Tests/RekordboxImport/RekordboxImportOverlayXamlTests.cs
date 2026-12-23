using Avalonia.Controls;
using Path = Avalonia.Controls.Shapes.Path;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Sholto.Data.Messaging;
using Sholto.Data.RekordboxImport;
using Sholto.Interface.MainUI.Tests.Tutorial;
using Sholto.Interface.MainUI.ViewModels.RekordboxImport;
using Sholto.Interface.MainUI.Views;

namespace Sholto.Interface.MainUI.Tests.RekordboxImport;

/// <summary>The import modal's body as XAML: every summary chip finds its icon, and a failure shows its text.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class RekordboxImportOverlayXamlTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly RekordboxImportViewModel _vm;
    private readonly TourTestWindow _window;

    public RekordboxImportOverlayXamlTests()
    {
        AvaloniaTestApp.EnsureStarted();
        _vm = new RekordboxImportViewModel(_bus);
        _window = new TourTestWindow(600, 520, new RekordboxImportOverlay { DataContext = _vm });
    }

    [Fact]
    public void Every_finished_chip_has_its_icon()
    {
        _bus.Publish(new RekordboxImportChanged(RekordboxImportPhase.Finished, 0, 0,
            new RekordboxImportReport(1206, 1204, ["/music/Made Up/Song A.mp3", "/music/Made Up/Song B.flac"],
                3100, 420, 57, 900, 1100, 12, 640, 30, 8, 2000), null));
        _window.Settle();

        var chips = _window.Window.GetVisualDescendants().OfType<Border>().Where(b => b.Classes.Contains("chip")).ToList();
        Assert.Equal(8, chips.Count);
        Assert.All(chips, chip => Assert.NotNull(chip.GetVisualDescendants().OfType<Path>().Single().Data));
        _window.Close();
    }

    [Fact]
    public void A_failure_shows_its_text()
    {
        _bus.Publish(new RekordboxImportChanged(RekordboxImportPhase.Failed, 0, 0, null, "That file is not a rekordbox collection."));
        _window.Settle();

        Assert.Contains(_window.Window.GetLogicalDescendants().OfType<TextBlock>(),
            t => t.Text == "That file is not a rekordbox collection." && t.IsEffectivelyVisible);
        _window.Close();
    }
}
