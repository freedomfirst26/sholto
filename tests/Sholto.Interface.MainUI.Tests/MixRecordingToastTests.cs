using Sholto.Data.Recording;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.Tests.ViewModels;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>The end of a recording attempt shows exactly one toast: the saved file's full path (so the DJ knows where
/// it went), why it stopped early (and what was saved), or why it never started. A toast naming a saved file opens its
/// folder when clicked.</summary>
[Collection(MainViewModelCollection.Name)]
public class MixRecordingToastTests
{
    private const string Folder = "/home/demo/Music";
    private const string FilePath = "/home/demo/Music/2026-11-12 21-04-33.wav";

    private readonly MainViewModelRig rig = new();

    [Fact]
    public void Stopped_Normal_ShowsMixSavedWithTheFullPath()
    {
        rig.Bus.Publish(new MixRecordingChanged(false, TimeSpan.FromSeconds(30), FilePath));
        rig.Bus.Publish(new MixRecordingStopped(FilePath, null));

        Assert.Equal($"Mix saved: {FilePath}", rig.Vm.Toast);
        Assert.Equal("Click to open the folder", rig.Vm.ToastAction);
        Assert.True(rig.Vm.HasToastAction);
        Assert.Single(rig.Changed, nameof(MainViewModel.Toast));
    }

    [Fact]
    public void Stopped_WithReason_ShowsOnlyFailureToast()
    {
        rig.Bus.Publish(new MixRecordingChanged(false, TimeSpan.FromSeconds(30), FilePath));
        rig.Bus.Publish(new MixRecordingStopped(FilePath, "disk full"));

        Assert.Equal($"Recording stopped: disk full (saved {FilePath})", rig.Vm.Toast);
        Assert.True(rig.Vm.HasToastAction);
        Assert.Single(rig.Changed, nameof(MainViewModel.Toast));
    }

    [Fact]
    public void Stopped_NeverStarted_ShowsCouldntStart()
    {
        rig.Bus.Publish(new MixRecordingStopped(null, "the folder is read-only"));

        Assert.Equal("Couldn't start recording: the folder is read-only", rig.Vm.Toast);
        Assert.False(rig.Vm.HasToastAction);
        Assert.Single(rig.Changed, nameof(MainViewModel.Toast));
    }

    [Fact]
    public void Clicking_the_saved_toast_opens_the_recordings_folder_and_hides_the_toast()
    {
        rig.Bus.Publish(new MixRecordingStopped(FilePath, null));

        rig.Vm.ClickToast();

        Assert.Equal([Folder], rig.FolderOpener.Opened);
        Assert.False(rig.Vm.HasToast);
    }

    [Fact]
    public void A_folder_that_will_not_open_says_so()
    {
        rig.FolderOpener.Succeeds = false;
        rig.Bus.Publish(new MixRecordingStopped(FilePath, null));

        rig.Vm.ClickToast();

        Assert.Equal($"Couldn't open {Folder}", rig.Vm.Toast);
        Assert.False(rig.Vm.HasToastAction);
    }

    [Fact]
    public void Falling_back_to_the_default_folder_names_both_folders_and_opens_the_default()
    {
        rig.Bus.Publish(new MixRecordingFolderUnavailable("/media/usb/mixes", Folder, "Access denied"));

        Assert.Equal($"Can't save to /media/usb/mixes (Access denied). Recording to {Folder} instead.", rig.Vm.Toast);
        rig.Vm.ClickToast();
        Assert.Equal([Folder], rig.FolderOpener.Opened);
    }

    [Fact]
    public void Clicking_a_plain_toast_opens_nothing()
    {
        rig.Bus.Publish(new MixRecordingStopped(null, "the folder is read-only"));

        rig.Vm.ClickToast();

        Assert.Empty(rig.FolderOpener.Opened);
    }
}
