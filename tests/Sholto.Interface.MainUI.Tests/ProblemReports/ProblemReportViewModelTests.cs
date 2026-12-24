using Sholto.Data.Health;
using Sholto.Data.ProblemReports;
using Sholto.Data.Surface;
using Sholto.Interface.MainUI.Tests.ViewModels;
using Sholto.Interface.MainUI.ViewModels.ProblemReports;

namespace Sholto.Interface.MainUI.Tests.ProblemReports;

/// <summary>The problem report modal: it explains, saves, then shows the folder; and it offers itself once after a crash,
/// never over a playing deck.</summary>
[Collection(MainViewModelCollection.Name)]
public class ProblemReportViewModelTests
{
    private const string Zip = "/home/dj/Downloads/sholto-problem-report-2026-12-24-101500.zip";

    private readonly MainViewModelRig _rig = new();

    private ProblemReportViewModel Vm => _rig.Vm.ProblemReport;

    private void Publish(ProblemReportPhase phase, string? path = null, string? error = null) =>
        _rig.Bus.Publish(new ProblemReportChanged(phase, path, error));

    [Fact]
    public void Opening_it_explains_first_and_saves_only_when_asked()
    {
        var sent = _rig.Record<SaveProblemReport>();

        Vm.Open();

        Assert.True(Vm.IsOpen);
        Assert.True(Vm.IsExplaining);
        Assert.Equal("Save report", Vm.Buttons.Primary);
        Assert.Empty(sent.Received);

        Vm.Confirm();

        Assert.Equal(InterfaceIds.MainUI, Assert.Single(sent.Received).Origin.InterfaceId);
    }

    [Fact]
    public void While_it_saves_it_cannot_be_asked_again()
    {
        var sent = _rig.Record<SaveProblemReport>();
        Publish(ProblemReportPhase.Saving);

        Vm.Confirm();

        Assert.False(Vm.CanConfirm);
        Assert.Empty(sent.Received);
    }

    [Fact]
    public void Once_saved_it_shows_the_path_and_opens_the_folder()
    {
        Vm.Open();
        Publish(ProblemReportPhase.Saved, Zip);

        Assert.True(Vm.IsSaved);
        Assert.False(Vm.IsExplaining);
        Assert.Equal(Zip, Vm.FilePath);
        Assert.Equal("Open folder", Vm.Buttons.Primary);

        Vm.Confirm();

        Assert.Equal(["/home/dj/Downloads"], _rig.FolderOpener.Opened);
    }

    [Fact]
    public void A_failure_says_why_and_can_be_tried_again()
    {
        Publish(ProblemReportPhase.Failed, error: "disk full");

        Assert.Contains("disk full", Vm.ErrorText);
        Assert.True(Vm.CanConfirm);
        Assert.Equal("Save report", Vm.Buttons.Primary);
    }

    [Fact]
    public void Opened_again_it_starts_over()
    {
        Publish(ProblemReportPhase.Saved, Zip);

        Vm.Open();

        Assert.True(Vm.IsExplaining);
        Assert.Equal("", Vm.FilePath);
    }

    [Fact]
    public void After_a_crash_it_is_offered_once_when_the_start_has_settled()
    {
        _rig.Bus.Publish(new LastRunCrashed());
        Assert.Null(_rig.Vm.Toast);

        _rig.Bus.Publish(new StartupSettled());

        Assert.Equal("Sholto closed by itself last time", _rig.Vm.Toast);
        Assert.False(Vm.IsOpen);

        _rig.Vm.ClickToast();
        Assert.True(Vm.IsOpen);

        _rig.Bus.Publish(new StartupSettled());
        Assert.Null(_rig.Vm.Toast);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void It_is_not_offered_while_a_deck_plays(int deck)
    {
        _rig.Bus.Publish(new LastRunCrashed());
        _rig.SetLoaded(deck, true);
        _rig.SetPlaying(deck, true);

        _rig.Bus.Publish(new StartupSettled());

        Assert.Null(_rig.Vm.Toast);
    }

    [Fact]
    public void Without_a_crash_nothing_is_offered()
    {
        _rig.Bus.Publish(new StartupSettled());

        Assert.Null(_rig.Vm.Toast);
    }

    [Fact]
    public void It_is_one_of_the_modals() => Assert.Contains(Vm, _rig.Vm.Modals);
}
