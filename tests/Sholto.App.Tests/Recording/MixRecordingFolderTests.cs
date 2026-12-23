using Sholto.App.Lifecycle;
using Sholto.App.Recording;
using Sholto.App.Tests.Lifecycle.Folders;
using Sholto.Data.Messaging;
using Sholto.Data.Recording;

namespace Sholto.App.Tests.Recording;

/// <summary>The recording folder setting: published at start, restored from the saved setting, a choice is applied,
/// published and saved (a full path, or empty for the default), and a choice made before the restore wins.</summary>
public class MixRecordingFolderTests
{

    private readonly CapturingPublisher _publisher = new();
    private readonly QueuedAppThread _thread = new();

    private MixRecordingFolder Folder(ISettingPreference preference) =>
        new(new PersistedChoice(preference, _thread, new RecordingLogFactory().Create("MixRecordingFolder")), new FakeMixRecordingPaths(), _publisher, _thread, new RecordingLogFactory());

    private static SetMixRecordingFolder Choose(string? folder) => new(folder, new Origin("test", "settings", "pick"));

    [Fact]
    public async Task With_nothing_saved_it_publishes_the_default()
    {
        var folder = Folder(new FakeSettingPreference());

        folder.Start();
        await Task.Delay(20);
        _thread.Drain();

        Assert.Equal([new MixRecordingFolderChanged("/default", true)], _publisher.Of<MixRecordingFolderChanged>());
        Assert.True(folder.IsDefault);
        Assert.Equal("/default", folder.Current);
    }

    [Fact]
    public async Task A_saved_folder_is_restored_and_published()
    {
        var folder = Folder(new FakeSettingPreference("/home/demo/Mixes"));

        folder.Start();
        await WaitFor(() => _publisher.Of<MixRecordingFolderChanged>().Count == 2);

        Assert.Equal(new MixRecordingFolderChanged("/home/demo/Mixes", false), _publisher.Of<MixRecordingFolderChanged>()[^1]);
        Assert.Equal("/home/demo/Mixes", folder.Current);
        Assert.False(folder.IsDefault);
    }

    [Fact]
    public async Task A_choice_round_trips_through_the_setting_into_the_next_launch()
    {
        var setting = new FakeSettingPreference();
        var first = Folder(setting);

        first.Handle(Choose("/home/demo/Mixes"));
        await WaitFor(() => setting.Value is not null);

        Assert.Equal("/home/demo/Mixes", setting.Value);
        Assert.Equal(new MixRecordingFolderChanged("/home/demo/Mixes", false), _publisher.Events[^1]);

        var next = Folder(setting);
        next.Start();
        await WaitFor(() => next.Current == "/home/demo/Mixes");
        Assert.False(next.IsDefault);
    }

    [Fact]
    public async Task Going_back_to_the_default_saves_empty()
    {
        var setting = new FakeSettingPreference("/home/demo/Mixes");
        var folder = Folder(setting);

        folder.Handle(Choose(null));
        await WaitFor(() => setting.Value == "");

        Assert.True(folder.IsDefault);
        Assert.Equal(new MixRecordingFolderChanged("/default", true), _publisher.Events[^1]);
    }

    [Fact]
    public async Task A_choice_made_before_the_restore_wins()
    {
        var folder = Folder(new FakeSettingPreference("/home/demo/Old"));

        folder.Start();
        folder.Handle(Choose("/home/demo/New"));
        await Task.Delay(50);
        _thread.Drain();

        Assert.Equal("/home/demo/New", folder.Current);
    }

    [Fact]
    public void A_relative_folder_is_made_absolute()
    {
        var folder = Folder(new FakeSettingPreference());

        folder.Handle(Choose("mixes"));

        Assert.True(Path.IsPathFullyQualified(folder.Current));
        Assert.EndsWith("mixes", folder.Current);
    }

    private async Task WaitFor(Func<bool> condition)
    {
        for (int i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(5);
            _thread.Drain();
        }
        Assert.True(condition());
    }
}
