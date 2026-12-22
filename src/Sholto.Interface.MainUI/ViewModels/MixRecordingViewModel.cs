using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data.Messaging;
using Sholto.Data.Recording;
using Sholto.Data.Surface;
using Sholto.Interface.MainUI.Shell;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The record button: a click sends <see cref="ToggleMixRecording"/>; whether it is recording and for how
/// long come only from the App's <see cref="MixRecordingChanged"/>, replayed on subscribe. The end of each recording
/// attempt (<see cref="MixRecordingStopped"/>) and a fallback to the default folder
/// (<see cref="MixRecordingFolderUnavailable"/>) are told in one toast each; a toast naming a saved file opens its
/// folder when clicked.</summary>
public sealed class MixRecordingViewModel : IEventHandler<MixRecordingChanged>,
    IEventHandler<MixRecordingStopped>, IEventHandler<MixRecordingFolderUnavailable>, INotifyPropertyChanged
{
    private const string ControlId = "record-mix";
    private const string Gesture = "click";
    private const string ElapsedFormat = @"h\:mm\:ss";
    private const string OpenFolderText = "Click to open the folder";

    private readonly ICommandSender _sender;
    private readonly IToastViewModel _toast;
    private readonly IFolderOpener _folders;
    private bool _isRecording;
    private TimeSpan _elapsed;

    public MixRecordingViewModel(ICommandSender sender, IEventSubscriber subscriber, IToastViewModel toast, IFolderOpener folders)
    {
        _sender = sender;
        _toast = toast;
        _folders = folders;
        subscriber.Subscribe<MixRecordingChanged>(this);
        subscriber.Subscribe<MixRecordingStopped>(this);
        subscriber.Subscribe<MixRecordingFolderUnavailable>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public bool IsRecording => _isRecording;

    public string ElapsedText => _elapsed.ToString(ElapsedFormat);

    public void Toggle() => _sender.Send(new ToggleMixRecording(new Origin(InterfaceIds.MainUI, ControlId, Gesture)));

    void IEventHandler<MixRecordingChanged>.Handle(in MixRecordingChanged e)
    {
        _isRecording = e.On;
        _elapsed = e.Elapsed;
        Notify(nameof(IsRecording));
        Notify(nameof(ElapsedText));
    }

    /// <summary>A recording attempt ended: one toast names the saved file (its full path, so the DJ knows where it
    /// went), the failure, or both.</summary>
    void IEventHandler<MixRecordingStopped>.Handle(in MixRecordingStopped e)
    {
        if (e.FilePath is not { } path)
        {
            _toast.Show($"Couldn't start recording: {e.Reason}");
            return;
        }
        var text = e.Reason is null ? $"Mix saved: {path}" : $"Recording stopped: {e.Reason} (saved {path})";
        ShowWithFolder(text, Path.GetDirectoryName(path));
    }

    /// <summary>The chosen folder could not be written: the recording went to the default folder instead.</summary>
    void IEventHandler<MixRecordingFolderUnavailable>.Handle(in MixRecordingFolderUnavailable e) =>
        ShowWithFolder($"Can't save to {e.Folder} ({e.Reason}). Recording to {e.FallbackFolder} instead.", e.FallbackFolder);

    private void ShowWithFolder(string text, string? folder)
    {
        if (string.IsNullOrEmpty(folder))
        {
            _toast.Show(text);
            return;
        }
        _toast.Show(text, OpenFolderText, () => OpenFolder(folder));
    }

    private void OpenFolder(string folder)
    {
        if (!_folders.Open(folder)) _toast.Show($"Couldn't open {folder}");
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
