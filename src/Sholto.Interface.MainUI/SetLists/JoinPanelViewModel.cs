using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Avalonia.Media;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Theming;

namespace Sholto.Interface.MainUI.SetLists;

/// <summary>An open join: both songs on one bar axis, the window from IN to OUT that the DJ drags, its length, and how key and
/// tempo fit. Length and stems are the phrase transition's own, so its editor (<see cref="Edit"/>) changes them here too. A finished edit goes to <c>save</c>; what the DJ made stays on screen until its answer is in
/// (<see cref="Settle"/>). A join nobody planned opens with a suggestion, which is saved only once it is touched.</summary>
public sealed class JoinPanelViewModel(IQueryAsker asker, IAppThread appThread, IThemeContext theme, ILog log, Action<SetJoinDraft> save, Action<JoinPanelViewModel> edit) : INotifyPropertyChanged
{
    private const int OverviewColumns = 4096;       // the most the App gives: about 20 a bar in a long song
    private const int ShortestAxisBars = 48;
    private const int RoomBars = 16;                // beside a freshly placed window
    private const int LeastRoomBars = 8;            // less, and the axis moves to put the window back in the middle
    private const double SmallestShownPercent = 0.05;   // less shows as 0.0

    private readonly IQueryAsker _asker = asker;
    private readonly IAppThread _appThread = appThread;
    private readonly IThemeContext _theme = theme;
    private readonly ILog _log = log;
    private readonly Action<SetJoinDraft> _save = save;
    private readonly Action<JoinPanelViewModel> _edit = edit;
    private readonly TransitionDeckSettings _everyStem = new(Drums: true, Vocals: true, Instrumental: true);

    private SongProfile _from = new(Guid.Empty, SongProfileState.Unknown);
    private SongProfile _to = new(Guid.Empty, SongProfileState.Unknown);
    private SetJoin _join = new(Guid.Empty, Guid.Empty, JoinState.Unplanned);
    private JoinWindowRules _rules = new(new SongProfile(Guid.Empty, SongProfileState.Unknown), new SongProfile(Guid.Empty, SongProfileState.Unknown));
    private Guid _fromWaveOf;
    private Guid _toWaveOf;
    private SongOverview? _fromWave;
    private SongOverview? _toWave;

    private JoinWindow _window;
    private TransitionSettings _settings;
    private int _axisFromBar;
    private int _axisBars;
    private SetJoinDraft? _sent;         // an edit whose answer is not in yet
    private JoinWindow? _beforeDrag;
    private JoinHandle _dragged;

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Everything the drawing shows, new after each change.</summary>
    public JoinPicture Picture => new(IsDrawable(_from) ? _from : null, IsDrawable(_to) ? _to : null, _fromWave, _toWave,
        _window, _axisFromBar, _axisBars);

    /// <summary>Both songs are there and analysed, so there is something to drag.</summary>
    public bool CanEdit => IsDrawable(_from) && IsDrawable(_to) && _join.State is not (JoinState.SongMissing or JoinState.NeedsAnalysis);

    public JoinWindow Window => _window;

    /// <summary>The length and stems the transition starts from when the DJ queues this join.</summary>
    public TransitionSettings Settings => _settings;

    /// <summary>"16", or "Auto 16" with the length Auto gives. Auto is worked out by the App, so it changes once an edit is answered.</summary>
    public string LengthText => (_settings.Length == TransitionLength.Auto ? "Auto " : "") + _window.LengthBars.ToString(CultureInfo.InvariantCulture);
    public bool CanLengthen => CanEdit && _rules.Longer(_settings.Length, _window) is not null;
    public bool CanShorten => CanEdit && _rules.Shorter(_settings.Length) is not null;

    /// <summary>The join moves stems: the pencil is lit.</summary>
    public bool HasStemMoves => _settings.Out != _everyStem || _settings.In != _everyStem;

    /// <summary>The two songs, for the editor's heading.</summary>
    public string SongsText => $"{_from.Title} → {_to.Title}";

    // ---- How the two songs fit -----------------------------------------------------------------

    public string? KeyText => _to.Key?.ToCamelot();
    public IBrush KeyBrush => _to.Key is { } key ? _theme.Current.CamelotPalette.KeyBrush(key) : Brushes.Transparent;
    public bool KeysMix => _from.Key is { } from && _to.Key is { } to && from.MixesWith(to);
    public bool KeysClash => _from.Key is { } from && _to.Key is { } to && !from.MixesWith(to);

    public string? KeyTip => _from.Key is { } from && _to.Key is { } to
        ? $"{from.ToCamelot()} into {to.ToCamelot()}: the keys {(KeysMix ? "mix" : "clash")}"
        : null;

    public string TempoText => TempoChange is not { } percent ? "" : Math.Abs(percent) < SmallestShownPercent
        ? "0.0%"
        : (percent > 0 ? "+" : "−") + Math.Abs(percent).ToString("F1", CultureInfo.InvariantCulture) + "%";

    public bool IsFaster => TempoChange >= SmallestShownPercent;
    public bool IsSlower => TempoChange <= -SmallestShownPercent;

    /// <summary>What the incoming song is shifted by. The App says it only for a planned join.</summary>
    private double? TempoChange => _join.TempoChangePercent
        ?? (_from.Bpm > 0 && _to.Bpm > 0 ? (_from.Bpm / _to.Bpm - 1) * 100 : null);

    // ---- A song that cannot be drawn shows why -------------------------------------------------

    public bool ShowFromIcon => !IsDrawable(_from);
    public bool ShowToIcon => !IsDrawable(_to);
    public SetJoinIcon FromIcon => IconOf(_from);
    public SetJoinIcon ToIcon => IconOf(_to);

    /// <summary>The join as the App last read it. An edit under way, or still on its way there, keeps the screen.</summary>
    public void Show(SongProfile from, SongProfile to, SetJoin join)
    {
        _from = from;
        _to = to;
        _join = join;
        _rules = new JoinWindowRules(from, to);
        if (_beforeDrag is null && _sent is null) TakeSaved();
        if (IsDrawable(from) && _fromWaveOf != from.TrackId)
        {
            (_fromWaveOf, _fromWave) = (from.TrackId, null);
            _ = ReadWaveAsync(from.TrackId);
        }
        if (IsDrawable(to) && _toWaveOf != to.TrackId)
        {
            (_toWaveOf, _toWave) = (to.TrackId, null);
            if (to.TrackId != _fromWaveOf) _ = ReadWaveAsync(to.TrackId);
            else _toWave = _fromWave;
        }
        Notify("");
    }

    /// <summary>The last edit was answered, saved or not: what the App has is shown again.</summary>
    public void Settle()
    {
        _sent = null;
        if (_beforeDrag is null) TakeSaved();
        Notify("");
    }

    /// <summary>The pencil: open the transition editor on this join.</summary>
    public void Edit()
    {
        if (CanEdit) _edit(this);
    }

    /// <summary>What the editor answered.</summary>
    public void Choose(TransitionSettings settings)
    {
        if (!CanEdit) return;
        SetLength(settings.Length);
        _settings = settings;
        Commit();
    }

    public void Lengthen() => Step(_rules.Longer(_settings.Length, _window));

    public void Shorten() => Step(_rules.Shorter(_settings.Length));

    public void BeginDrag(JoinHandle handle)
    {
        if (!CanEdit) return;
        _window = _rules.Fit(_window);
        _beforeDrag = _window;
        _dragged = handle;
    }

    /// <summary>The dragged edge is at <paramref name="axisBar"/>, in bars from the left of the picture. It moves by whole
    /// bars, the start from phrase line to phrase line unless <paramref name="free"/>, the end from one length to the next, and never out of the picture.</summary>
    public void DragTo(double axisBar, bool free)
    {
        if (_beforeDrag is not { } start) return;
        var bar = _axisFromBar + Math.Clamp(axisBar, 0, _axisBars);
        _window = _dragged == JoinHandle.Start ? _rules.MoveStart(start, bar, free) : _rules.MoveEnd(start, bar);
        Notify("");
    }

    /// <summary>The handle was let go: only now is the join saved.</summary>
    public void CompleteDrag()
    {
        if (_beforeDrag is not { } before) return;
        _beforeDrag = null;
        if (_window.LengthBars != before.LengthBars) _settings = _settings with { Length = (TransitionLength)_window.LengthBars };
        Commit();
    }

    public void CancelDrag()
    {
        if (_beforeDrag is not { } before) return;
        _beforeDrag = null;
        _window = before;
        if (_sent is null) TakeSaved();
        Notify("");
    }

    /// <summary>A theme switch recolours the key chip.</summary>
    public void RefreshThemeBindings() => Notify(nameof(KeyBrush));

    private void Step(TransitionLength? next)
    {
        if (!CanEdit || next is not { } length) return;
        SetLength(length);
        Commit();
    }

    /// <summary>Auto keeps the bars on screen until the App has worked out the new ones.</summary>
    private void SetLength(TransitionLength length)
    {
        _settings = _settings with { Length = length };
        if (length != TransitionLength.Auto) _window = _window with { LengthBars = (int)length };
    }

    /// <summary>Sends the join as it is on screen, unless the App has it already. A join that was never planned, or needs a
    /// check, is sent even unchanged: touching it is what confirms it.</summary>
    private void Commit()
    {
        _window = _rules.Fit(_window);
        if (_settings.Length != TransitionLength.Auto) _settings = _settings with { Length = (TransitionLength)_window.LengthBars };
        Frame();
        Notify("");
        var draft = new SetJoinDraft(_join.FromEntryId, Clear: false, _window.FromBar, _window.ToBar, _settings, _join.Note);
        var isSaved = _join.State is not (JoinState.Unplanned or JoinState.NeedsCheck) && _window == SavedWindow && _settings == _join.Settings;
        if (_sent is null ? isSaved : _sent == draft) return;
        _sent = draft;
        _save(draft);
    }

    private JoinWindow SavedWindow => new(_join.FromBar, _join.ToBar, _join.LengthBars);

    private void TakeSaved()
    {
        _window = _join.LengthBars > 0 ? SavedWindow : _rules.Suggest();
        _settings = _join.LengthBars > 0 ? _join.Settings
            : new TransitionSettings((TransitionLength)_window.LengthBars, TransitionStemMove.Switch, _everyStem, _everyStem);
        Frame();
    }

    /// <summary>Puts the window in the middle of the picture, unless it still has room on both sides: a small move must not
    /// slide the songs away under the DJ's hand.</summary>
    private void Frame()
    {
        var bars = Math.Max(ShortestAxisBars, _window.LengthBars + 2 * RoomBars);
        var left = _window.FromBar - _axisFromBar;
        if (bars == _axisBars && left >= LeastRoomBars && bars - left - _window.LengthBars >= LeastRoomBars) return;
        _axisBars = bars;
        _axisFromBar = _window.FromBar - (bars - _window.LengthBars) / 2;
    }

    private async Task ReadWaveAsync(Guid trackId)
    {
        try
        {
            var wave = await _asker.Ask<GetSongOverview, Task<SongOverview?>>(new GetSongOverview(trackId, OverviewColumns)).ConfigureAwait(false);
            _appThread.Post(() => ShowWave(trackId, wave));
        }
        catch (Exception ex)
        {
            _log.Error($"the waveform of song {trackId} could not be read: {ex.Message}");
        }
    }

    private void ShowWave(Guid trackId, SongOverview? wave)
    {
        if (_fromWaveOf == trackId) _fromWave = wave;
        if (_toWaveOf == trackId) _toWave = wave;
        Notify(nameof(Picture));
    }

    private bool IsDrawable(SongProfile song) =>
        song is { State: SongProfileState.Ready, TotalBars: > 0, BarPeriodSec: > 0, DurationSec: > 0 };

    private SetJoinIcon IconOf(SongProfile song) =>
        song.State is SongProfileState.FileMissing or SongProfileState.Unknown ? SetJoinIcon.Missing : SetJoinIcon.Analyse;

    /// <summary>An empty name means every property.</summary>
    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
