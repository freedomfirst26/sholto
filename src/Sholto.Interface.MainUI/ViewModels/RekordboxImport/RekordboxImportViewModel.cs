using System.ComponentModel;
using System.Globalization;
using Avalonia.Input;
using Sholto.Data.Messaging;
using Sholto.Data.RekordboxImport;
using Sholto.Interface.MainUI.Controls.Modal;

namespace Sholto.Interface.MainUI.ViewModels.RekordboxImport;

/// <summary>The "Import from rekordbox" modal. It follows <see cref="RekordboxImportChanged"/>: it opens when a run
/// starts, shows a line and a bar while the import works, then the summary chips and the songs it could not find, or
/// the error when it fails. Closing it does not stop the import; it stays closed for the rest of that run.</summary>
public sealed class RekordboxImportViewModel : IEventHandler<RekordboxImportChanged>, INotifyPropertyChanged, IModalContent
{
    private RekordboxImportChanged? _last;
    private IReadOnlyList<RekordboxImportStat> _stats = [];
    private bool _isOpen;

    public RekordboxImportViewModel(IEventSubscriber subscriber) => subscriber.Subscribe<RekordboxImportChanged>(this);

    public event PropertyChangedEventHandler? PropertyChanged;

    public event Action<string>? Finished;

    private RekordboxImportPhase Phase => _last?.Phase ?? RekordboxImportPhase.Idle;

    private RekordboxImportReport? Report => Phase == RekordboxImportPhase.Finished ? _last?.Report : null;

    void IEventHandler<RekordboxImportChanged>.Handle(in RekordboxImportChanged e)
    {
        var previous = _last;
        if (previous == e) return;
        _last = e;

        if (e.Phase != RekordboxImportPhase.Idle && StartsRun(previous)) IsOpen = true;
        _stats = Report is { } report ? StatsOf(report) : [];
        NotifyContent();
        if (e.Phase == RekordboxImportPhase.Finished && e.Report is { } done) Finished?.Invoke(ToastOf(done));
    }

    /// <summary>A new run begins after nothing, Idle or an ending; a phase within a run (or Writing progress) does not
    /// reopen a modal the DJ closed.</summary>
    private bool StartsRun(RekordboxImportChanged? previous) =>
        previous?.Phase is null or RekordboxImportPhase.Idle or RekordboxImportPhase.Finished or RekordboxImportPhase.Failed;

    private IReadOnlyList<RekordboxImportStat> StatsOf(RekordboxImportReport r) =>
    [
        new("RekordboxFoundGlyph", "Songs found", r.SongsMatched),
        new("RekordboxNotFoundGlyph", "Songs not found", r.NotFound.Length),
        new("RekordboxHotCueGlyph", "Hot cues", r.HotCuesAdded),
        new("MemoryPinIcon", "Memory cues", r.MemoryCuesAdded),
        new("MemoryLoopIcon", "Saved loops", r.SavedLoopsAdded),
        new("RekordboxGridGlyph", "Beatgrids", r.GridsImported),
        new("RekordboxPlaylistGlyph", "Playlists", r.CratesCreated + r.CratesUpdated),
        new("RatingStarGlyph", "Ratings", r.RatingsSet),
    ];

    private string ToastOf(RekordboxImportReport r)
    {
        var playlists = r.CratesCreated + r.CratesUpdated;
        return $"rekordbox: {Count(r.SongsMatched, "song")} · {Count(playlists, "playlist")}";
    }

    private string Count(int n, string noun) =>
        $"{n.ToString("N0", CultureInfo.InvariantCulture)} {(n == 1 ? noun : noun + "s")}";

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

    public void Close() => IsOpen = false;

    public bool IsWorking => Phase is RekordboxImportPhase.Reading or RekordboxImportPhase.Matching or RekordboxImportPhase.Writing;

    public string StatusLine => Phase switch
    {
        RekordboxImportPhase.Reading => "Reading your collection…",
        RekordboxImportPhase.Matching => "Finding your songs…",
        RekordboxImportPhase.Writing => string.Create(CultureInfo.InvariantCulture,
            $"Saving cues and grids · {_last?.Done ?? 0:N0} of {_last?.Total ?? 0:N0}"),
        _ => "",
    };

    public bool IsIndeterminate => Phase is RekordboxImportPhase.Reading or RekordboxImportPhase.Matching;

    public double ProgressValue => Phase == RekordboxImportPhase.Writing ? _last?.Done ?? 0 : 0;

    public double ProgressMaximum => Phase == RekordboxImportPhase.Writing ? Math.Max(1, _last?.Total ?? 0) : 1;

    public bool IsFinished => Report is not null;

    public IReadOnlyList<RekordboxImportStat> Stats => _stats;

    public bool HasNotFound => NotFound.Count > 0;

    public IReadOnlyList<string> NotFound => Report?.NotFound ?? [];

    public string NotFoundText => string.Join('\n', NotFound);

    public bool IsFailed => Phase == RekordboxImportPhase.Failed;

    public string ErrorText => IsFailed ? _last?.Error ?? "" : "";

    public string Eyebrow => "REKORDBOX";

    public ModalTone Tone => IsFailed ? ModalTone.Attention : ModalTone.Accent;

    public string Title => "Import from rekordbox";

    public string? Subtitle => null;

    public string KeyHint => "";

    public ModalWidth Width => ModalWidth.Regular;

    public ModalButtons Buttons { get; } = new("Close", null, null);

    /// <summary>Closing only hides the modal; the import carries on and its toast says when it is done.</summary>
    public ModalScrimClick ScrimClick => ModalScrimClick.Dismisses;

    public bool CapturesText => false;

    public bool CanGoBack => false;

    public bool CanConfirm => false;

    public void Dismiss() => Close();

    public void Back() { }

    public void Confirm() { }

    /// <summary>The modal has no keys of its own; Esc is the router's.</summary>
    public bool HandleKey(Key key, KeyModifiers modifiers) => false;

    private void NotifyContent()
    {
        Notify(nameof(IsWorking));
        Notify(nameof(StatusLine));
        Notify(nameof(IsIndeterminate));
        Notify(nameof(ProgressValue));
        Notify(nameof(ProgressMaximum));
        Notify(nameof(IsFinished));
        Notify(nameof(Stats));
        Notify(nameof(HasNotFound));
        Notify(nameof(NotFound));
        Notify(nameof(NotFoundText));
        Notify(nameof(IsFailed));
        Notify(nameof(ErrorText));
        Notify(nameof(Tone));
    }

    private void Notify(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
