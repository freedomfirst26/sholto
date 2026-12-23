using Sholto.Data.Messaging;
using Sholto.Data.Recording;
using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests.Settings;

/// <summary>The Folders panel's Recording folder card mirrors the App's folder, sends picks and Use default as
/// <see cref="SetMixRecordingFolder"/>, opens the folder in the file manager, and shows a fallback as its problem.</summary>
public class RecordingFolderViewModelTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly F9RecordingCommandHandler<SetMixRecordingFolder> _sets = new();
    private readonly FakeFolderOpener _opener = new();
    private readonly RecordingFolderViewModel _vm;

    public RecordingFolderViewModelTests()
    {
        _bus.Register<SetMixRecordingFolder>(_sets);
        _vm = new RecordingFolderViewModel(_bus, _bus, _opener);
    }

    [Fact]
    public void Shows_the_folder_the_App_publishes_even_when_published_before_it_was_built()
    {
        var bus = new DataBus(new ThrowingFailureSink());
        bus.Publish(new MixRecordingFolderChanged("/home/demo/Music", true));

        var vm = new RecordingFolderViewModel(bus, bus, _opener);

        Assert.Equal("/home/demo/Music", vm.PathText);
        Assert.True(vm.IsDefault);
        Assert.False(vm.CanUseDefault);
        Assert.Equal("The default folder.", vm.Detail);
    }

    [Fact]
    public void A_chosen_folder_can_go_back_to_the_default()
    {
        _bus.Publish(new MixRecordingFolderChanged("/home/demo/Mixes", false));

        Assert.Equal("/home/demo/Mixes", _vm.PathText);
        Assert.True(_vm.CanUseDefault);
        Assert.Equal("Chosen by you.", _vm.Detail);
    }

    [Fact]
    public void A_pick_is_sent_to_the_App_and_not_shown_until_it_answers()
    {
        _bus.Publish(new MixRecordingFolderChanged("/home/demo/Music", true));

        _vm.Pick("/home/demo/Mixes");

        var sent = Assert.Single(_sets.Received);
        Assert.Equal("/home/demo/Mixes", sent.Folder);
        Assert.Equal("/home/demo/Music", _vm.PathText);
    }

    [Fact]
    public void Use_default_sends_no_folder()
    {
        _vm.UseDefault();

        Assert.Null(Assert.Single(_sets.Received).Folder);
    }

    [Fact]
    public void Open_shows_the_folder_in_the_file_manager_and_says_when_it_cannot()
    {
        _bus.Publish(new MixRecordingFolderChanged("/home/demo/Music", true));

        _vm.Open();
        Assert.Equal(["/home/demo/Music"], _opener.Opened);
        Assert.False(_vm.HasProblem);

        _opener.Succeeds = false;
        _vm.Open();
        Assert.True(_vm.HasProblem);
    }

    [Fact]
    public void A_fallback_is_the_cards_problem_until_the_folder_changes()
    {
        _bus.Publish(new MixRecordingFolderChanged("/media/usb/mixes", false));

        _bus.Publish(new MixRecordingFolderUnavailable("/media/usb/mixes", "/home/demo/Music", "Access denied"));
        Assert.True(_vm.HasProblem);
        Assert.Contains("/home/demo/Music", _vm.Problem);

        _bus.Publish(new MixRecordingFolderChanged("/home/demo/Mixes", false));
        Assert.False(_vm.HasProblem);
    }
}
