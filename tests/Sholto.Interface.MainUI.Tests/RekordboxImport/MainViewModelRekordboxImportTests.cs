using Sholto.Data.RekordboxImport;
using Sholto.Data.Surface;
using Sholto.Interface.MainUI.Tests.ViewModels;

namespace Sholto.Interface.MainUI.Tests.RekordboxImport;

/// <summary>The main window's side of the rekordbox import: the menu pick becomes the command, the modal joins the
/// modals, and a finished import shows a toast.</summary>
[Collection(MainViewModelCollection.Name)]
public class MainViewModelRekordboxImportTests
{
    private readonly MainViewModelRig _rig = new();

    [Fact]
    public void A_picked_file_sends_the_import_from_the_menu()
    {
        var sent = _rig.Record<ImportRekordboxLibrary>();

        _rig.Vm.RequestImportRekordbox("/home/dj/rekordbox.xml");

        var command = Assert.Single(sent.Received);
        Assert.Equal("/home/dj/rekordbox.xml", command.XmlPath);
        Assert.Equal(InterfaceIds.MainUI, command.Origin.InterfaceId);
        Assert.Equal("menu", command.Origin.ControlId);
    }

    [Fact]
    public void The_import_modal_is_one_of_the_modals()
    {
        Assert.Contains(_rig.Vm.RekordboxImport, _rig.Vm.Modals);
    }

    [Fact]
    public void A_started_import_blocks_the_guide()
    {
        _rig.Bus.Publish(new RekordboxImportChanged(RekordboxImportPhase.Reading, 0, 0, null, null));

        Assert.True(_rig.Vm.RekordboxImport.IsOpen);
        Assert.True(_rig.Vm.IsGuideBlocked);
    }

    [Fact]
    public void A_finished_import_shows_a_toast()
    {
        var report = new RekordboxImportReport(1300, 1204, ["/x.mp3"], 0, 0, 0, 0, 0, 0, 0, 30, 8, 0);

        _rig.Bus.Publish(new RekordboxImportChanged(RekordboxImportPhase.Finished, 0, 0, report, null));

        Assert.Equal("rekordbox: 1,204 songs · 38 playlists", _rig.Vm.Toast);
    }
}
