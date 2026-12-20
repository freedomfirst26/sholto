using Sholto.App.Audio.Recording;
using Sholto.App.Lifecycle;
using Sholto.Data;

namespace Sholto.App.Recording;

/// <summary>See <see cref="IMixRecordingFolder"/>. One setting, <see cref="Settings.SettingsKeys.MixRecordingFolder"/>,
/// holding the chosen folder's full path; empty or absent means the default. <see cref="SetMixRecordingFolder"/> arrives
/// on the app thread: it is applied, published as <see cref="MixRecordingFolderChanged"/> and saved. The saved choice
/// is read off the app thread and applied on it, unless the DJ chose a folder while the database was still opening:
/// that choice wins. Saves run one after another, so the last choice is the one kept.</summary>
public sealed class MixRecordingFolder(ISettingPreference preference, IMixRecordingPaths paths, IEventPublisher publisher,
    IAppThread appThread, ILogFactory logs) : IMixRecordingFolder, ICommandHandler<SetMixRecordingFolder>
{
    private const string NoChoice = "";

    private readonly ISettingPreference _preference = preference;
    private readonly IEventPublisher _publisher = publisher;
    private readonly IAppThread _appThread = appThread;
    private readonly ILog _log = logs.Create("MixRecordingFolder");
    private readonly string _default = paths.DefaultFolder;
    private readonly object _saveGate = new();
    private string? _chosen;
    private bool _chosenThisRun;
    private Task _lastSave = Task.CompletedTask;

    public string Current => _chosen ?? _default;

    public string Default => _default;

    public bool IsDefault => _chosen is null;

    public void Start()
    {
        _appThread.Post(Publish);
        _ = Task.Run(RestoreAsync);
    }

    public void Handle(in SetMixRecordingFolder command)
    {
        _chosenThisRun = true;
        _chosen = Normalise(command.Folder);
        _log.Info(_chosen is null ? "recording folder: default" : "recording folder chosen");
        Publish();
        Save(_chosen ?? NoChoice);
    }

    private async Task RestoreAsync()
    {
        try
        {
            var saved = Normalise(await _preference.GetAsync());
            if (saved is null) return;
            _appThread.Post(() =>
            {
                // A folder chosen while the database was opening wins over the saved one.
                if (_chosenThisRun) return;
                _chosen = saved;
                Publish();
            });
        }
        catch (Exception ex) { _log.Error($"restore failed: {ex.Message}"); }
    }

    private void Save(string value)
    {
        lock (_saveGate) _lastSave = SaveAfterAsync(_lastSave, value);
    }

    private async Task SaveAfterAsync(Task previous, string value)
    {
        await previous;
        try { await _preference.SetAsync(value); }
        catch (Exception ex) { _log.Error($"persist failed: {ex.Message}"); }
    }

    private void Publish() => _publisher.Publish(new MixRecordingFolderChanged(Current, IsDefault));

    private string? Normalise(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder)) return null;
        try { return Path.GetFullPath(folder.Trim()); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            _log.Warn($"ignored an unusable recording folder: {ex.Message}");
            return null;
        }
    }
}
