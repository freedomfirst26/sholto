using System.ComponentModel;
using Avalonia.Input;
using Sholto.Data.Health;
using Sholto.Data.Messaging;
using Sholto.Data.ProblemReports;
using Sholto.Data.Surface;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.Shell;

namespace Sholto.Interface.MainUI.ViewModels.ProblemReports;

/// <summary>The "Save a problem report" modal (Settings ▸ Save a problem report…): what the zip holds, then where it is
/// and where to send it. It also offers itself, once, in a toast on the start after a crash, unless a deck is
/// playing.</summary>
public sealed class ProblemReportViewModel : IEventHandler<ProblemReportChanged>, IEventHandler<LastRunCrashed>,
    IEventHandler<StartupSettled>, INotifyPropertyChanged, IModalContent
{
    private const string ControlId = "problem-report";
    private const string SaveText = "Save report";
    private const string SavingText = "Saving…";
    private const string OpenFolderText = "Open folder";

    private readonly ICommandSender _sender;
    private readonly IToastViewModel _toast;
    private readonly IFolderOpener _folders;
    private readonly DeckViewModel _deck1;
    private readonly DeckViewModel _deck2;
    private ProblemReportPhase? _phase;
    private string? _filePath;
    private string? _error;
    private bool _isOpen;
    private bool _lastRunCrashed;

    public ProblemReportViewModel(ICommandSender sender, IEventSubscriber subscriber, IToastViewModel toast, IFolderOpener folders,
        DeckViewModel deck1, DeckViewModel deck2)
    {
        _sender = sender;
        _toast = toast;
        _folders = folders;
        _deck1 = deck1;
        _deck2 = deck2;
        subscriber.Subscribe<ProblemReportChanged>(this);
        // Before StartupSettled: both may be replayed here, and the offer waits for the second.
        subscriber.Subscribe<LastRunCrashed>(this);
        subscriber.Subscribe<StartupSettled>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Where problems are reported. Shown and opened as it is; nothing is added to it.</summary>
    public string IssuesUrl => "https://github.com/freedomfirst26/sholto/issues";

    void IEventHandler<LastRunCrashed>.Handle(in LastRunCrashed e) => _lastRunCrashed = true;

    /// <summary>The questions at start are over: the offer cannot cover one of them.</summary>
    void IEventHandler<StartupSettled>.Handle(in StartupSettled e)
    {
        if (!_lastRunCrashed) return;
        _lastRunCrashed = false;
        if (_deck1.IsPlaying || _deck2.IsPlaying) return;
        _toast.Show("Sholto closed by itself last time", "Click to save a problem report", Open);
    }

    void IEventHandler<ProblemReportChanged>.Handle(in ProblemReportChanged e)
    {
        _phase = e.Phase;
        _filePath = e.FilePath;
        _error = e.Error;
        NotifyContent();
    }

    /// <summary>Opens at the beginning: a report saved earlier is not this one. One still being saved is.</summary>
    public void Open()
    {
        if (!IsSaving)
        {
            _phase = null;
            _filePath = null;
            _error = null;
            NotifyContent();
        }
        IsOpen = true;
    }

    public bool IsOpen
    {
        get => _isOpen;
        private set
        {
            if (_isOpen == value) return;
            _isOpen = value;
            Notify(nameof(IsOpen));
        }
    }

    public bool IsSaving => _phase == ProblemReportPhase.Saving;

    public bool IsSaved => _phase == ProblemReportPhase.Saved;

    public bool IsFailed => _phase == ProblemReportPhase.Failed;

    /// <summary>What the report holds: shown until it is saved.</summary>
    public bool IsExplaining => !IsSaved;

    public string FilePath => _filePath ?? "";

    public string ErrorText => IsFailed ? $"The report could not be saved: {_error}" : "";

    public string Eyebrow => "HELP";

    public ModalTone Tone => IsFailed ? ModalTone.Attention : ModalTone.Accent;

    public string Title => IsSaved ? "Problem report saved" : "Save a problem report";

    public string? Subtitle => null;

    public string KeyHint => "";

    public ModalWidth Width => ModalWidth.Regular;

    public ModalButtons Buttons => new("Close", null, IsSaved ? OpenFolderText : IsSaving ? SavingText : SaveText);

    public ModalScrimClick ScrimClick => ModalScrimClick.Dismisses;

    public bool CapturesText => false;

    public bool CanGoBack => false;

    public bool CanConfirm => !IsSaving;

    public void Dismiss() => IsOpen = false;

    public void Back() { }

    /// <summary>Saves the report; once it is saved, shows the zip's folder.</summary>
    public void Confirm()
    {
        if (IsSaving) return;
        if (IsSaved) OpenFolder();
        else _sender.Send(new SaveProblemReport(new Origin(InterfaceIds.MainUI, ControlId, "click")));
    }

    /// <summary>The modal has no keys of its own; Esc and Enter are the router's.</summary>
    public bool HandleKey(Key key, KeyModifiers modifiers) => false;

    private void OpenFolder()
    {
        if (Path.GetDirectoryName(_filePath) is not { Length: > 0 } folder) return;
        if (!_folders.Open(folder)) _toast.Show($"Couldn't open {folder}");
    }

    private void NotifyContent()
    {
        Notify(nameof(IsSaving));
        Notify(nameof(IsSaved));
        Notify(nameof(IsFailed));
        Notify(nameof(IsExplaining));
        Notify(nameof(FilePath));
        Notify(nameof(ErrorText));
        Notify(nameof(Title));
        Notify(nameof(Tone));
        Notify(nameof(Buttons));
        Notify(nameof(CanConfirm));
    }

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
