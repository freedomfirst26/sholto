using Sholto.App.Audio.Recording;
using Sholto.App.Lifecycle;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Recording;
using Sholto.Data.Timing;

namespace Sholto.App.Recording;

/// <summary>See <see cref="IMixRecordingFolder"/>. One setting, <see cref="Settings.SettingsKeys.MixRecordingFolder"/>,
/// holding the chosen folder's full path; empty or absent means the default. <see cref="SetMixRecordingFolder"/> arrives
/// on the app thread: it is applied, published as <see cref="MixRecordingFolderChanged"/> and saved. The saved choice
/// is read off the app thread and applied on it, unless the DJ chose a folder while the database was still opening:
/// that choice wins. Saves run one after another, so the last choice is the one kept.</summary>
public sealed class MixRecordingFolder(IPersistedChoice saved, IMixRecordingPaths paths, IEventPublisher publisher,
    IAppThread appThread, ILogFactory logs) : IMixRecordingFolder, ICommandHandler<SetMixRecordingFolder>
{
    private const string NoChoice = "";

    private readonly IPersistedChoice _saved = saved;
    private readonly IEventPublisher _publisher = publisher;
    private readonly IAppThread _appThread = appThread;
    private readonly ILog _log = logs.Create("MixRecordingFolder");
    private readonly string _default = paths.DefaultFolder;
    private string? _chosen;

    public string Current => _chosen ?? _default;

    public string Default => _default;

    public bool IsDefault => _chosen is null;

    public void Start()
    {
        _appThread.Post(Publish);
        _saved.Restore(Apply);
    }

    public void Handle(in SetMixRecordingFolder command)
    {
        _chosen = Normalise(command.Folder);
        _log.Info(_chosen is null ? "recording folder: default" : "recording folder chosen");
        Publish();
        _saved.Save(_chosen ?? NoChoice);
    }

    private void Apply(string? saved)
    {
        if (Normalise(saved) is not { } folder) return;
        _chosen = folder;
        Publish();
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
