using System.ComponentModel;
using Sholto.Data.Messaging;
using Sholto.Data.Recording;
using Sholto.Data.Surface;
using Sholto.Interface.MainUI.Shell;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The Folders panel's Recording folder card: where mix recordings are saved, a Change… that picks another
/// folder, an Open folder that shows it in the file manager, and Use default. The folder is the App's; this only
/// mirrors it.</summary>
/// <remarks>Follows <see cref="MixRecordingFolderChanged"/> (a state event, so the current folder arrives on subscribe)
/// and <see cref="MixRecordingFolderUnavailable"/> (shown as the card's problem until the folder changes). A pick or
/// Use default is only sent; the App's answer is what the card then shows.</remarks>
public sealed class RecordingFolderViewModel : IEventHandler<MixRecordingFolderChanged>,
    IEventHandler<MixRecordingFolderUnavailable>, INotifyPropertyChanged
{
    private const string ControlId = "settings.recording-folder";
    private const string DefaultDetail = "The default folder.";
    private const string ChosenDetail = "Chosen by you.";

    private readonly ICommandSender _sender;
    private readonly IFolderOpener _folders;
    private string _path = "";
    private bool _isDefault = true;
    private string? _problem;

    public RecordingFolderViewModel(IEventSubscriber subscriber, ICommandSender sender, IFolderOpener folders)
    {
        _sender = sender;
        _folders = folders;
        subscriber.Subscribe<MixRecordingFolderChanged>(this);
        subscriber.Subscribe<MixRecordingFolderUnavailable>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string PathText => _path;

    public bool IsDefault => _isDefault;

    public string Detail => _isDefault ? DefaultDetail : ChosenDetail;

    public bool CanUseDefault => !_isDefault;

    public string? Problem => _problem;

    public bool HasProblem => !string.IsNullOrEmpty(_problem);

    public void Pick(string path) =>
        _sender.Send(new SetMixRecordingFolder(path, new Origin(InterfaceIds.MainUI, ControlId, "pick")));

    public void UseDefault() =>
        _sender.Send(new SetMixRecordingFolder(null, new Origin(InterfaceIds.MainUI, ControlId, "use-default")));

    public void Open()
    {
        if (_path.Length == 0) return;
        SetProblem(_folders.Open(_path) ? null : "Couldn't open this folder in the file manager.");
    }

    void IEventHandler<MixRecordingFolderChanged>.Handle(in MixRecordingFolderChanged e)
    {
        _path = e.Folder;
        _isDefault = e.IsDefault;
        Notify(nameof(PathText));
        Notify(nameof(IsDefault));
        Notify(nameof(Detail));
        Notify(nameof(CanUseDefault));
        SetProblem(null);
    }

    void IEventHandler<MixRecordingFolderUnavailable>.Handle(in MixRecordingFolderUnavailable e) =>
        SetProblem($"The last recording couldn't be saved here ({e.Reason}), so it went to {e.FallbackFolder}.");

    private void SetProblem(string? problem)
    {
        if (_problem == problem) return;
        _problem = problem;
        Notify(nameof(Problem));
        Notify(nameof(HasProblem));
    }

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
