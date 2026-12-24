using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using Sholto.Data.Messaging;
using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>The transition chip between the decks: the countdown to the IN marker, then to the OUT marker, the last
/// bar's beat cells, or why a transition was refused. While it can still be changed the chip also shows a pencil that opens
/// the editor. Fed by <see cref="TransitionChanged"/> (a state event, so the
/// last one replays on subscribe); every property is re-notified on each change, which the conductor publishes only
/// when the stage, the count or the blink changes.</summary>
public sealed class TransitionChipViewModel : IEventHandler<TransitionChanged>, IEventHandler<TransitionSettingsChanged>,
    INotifyPropertyChanged
{
    private const int CellsPerBar = 4;

    private readonly string[] _names =
    [
        nameof(IsVisible), nameof(Glyph), nameof(BarsToGo), nameof(BeatsToGo), nameof(FlashOn), nameof(IsDimmed), nameof(ToolTip),
        nameof(Digit), nameof(IsClock), nameof(IsBeatCells), nameof(IsMix), nameof(IsRefused), nameof(BeatCells),
        nameof(CanEdit), nameof(Marker),
    ];

    private TransitionChanged _state = new(TransitionStage.Idle, -1, -1, 0, 0, 0, 0, 0, false, TransitionRefusal.None);
    private bool _editable;
    private bool[] _cells = new bool[CellsPerBar];

    public TransitionChipViewModel(IEventSubscriber subscriber)
    {
        subscriber.Subscribe<TransitionSettingsChanged>(this);
        subscriber.Subscribe<TransitionChanged>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>The pencil was pressed: open the editor.</summary>
    public event Action? EditRequested;

    public TransitionChipGlyph Glyph => _state.Stage switch
    {
        TransitionStage.Armed or TransitionStage.PreRoll when _state.BarsToGo <= 1 => TransitionChipGlyph.BeatCells,
        TransitionStage.Running when _state.BarsToGo == 1 => TransitionChipGlyph.BeatCells,
        TransitionStage.Armed or TransitionStage.PreRoll => TransitionChipGlyph.Clock,
        TransitionStage.Running => TransitionChipGlyph.Mix,
        TransitionStage.Refused => TransitionChipGlyph.Refused,
        _ => TransitionChipGlyph.None,
    };

    public bool IsVisible => Glyph != TransitionChipGlyph.None;
    public int BarsToGo => _state.BarsToGo;
    public int BeatsToGo => _state.BeatsToGo;
    public bool FlashOn => _state.FlashOn;
    public bool IsDimmed => IsQueued && !_state.FlashOn;
    public bool IsClock => Glyph == TransitionChipGlyph.Clock;
    public bool IsBeatCells => Glyph == TransitionChipGlyph.BeatCells;
    public bool IsMix => Glyph == TransitionChipGlyph.Mix;
    public bool IsRefused => Glyph == TransitionChipGlyph.Refused;
    public IReadOnlyList<bool> BeatCells => _cells;

    /// <summary>The pencil shows: queued, and the App still takes changes.</summary>
    public bool CanEdit => _editable && IsQueued;

    /// <summary>What the count goes to: IN, where the incoming deck starts, then OUT, by when the mix should be done.</summary>
    public string Marker => _state.Stage switch
    {
        TransitionStage.Armed or TransitionStage.PreRoll => "IN",
        TransitionStage.Running => "OUT",
        _ => string.Empty,
    };

    private bool IsQueued => _state.Stage is TransitionStage.Armed or TransitionStage.PreRoll;

    /// <summary>The pencil.</summary>
    public void Edit()
    {
        if (CanEdit) EditRequested?.Invoke();
    }

    public string Digit => Marker.Length > 0
        ? _state.BarsToGo.ToString(CultureInfo.InvariantCulture)
        : string.Empty;

    public string ToolTip => Glyph switch
    {
        TransitionChipGlyph.Clock => "Deck " + Deck(_state.ToDeck) + " starts on deck " + Deck(_state.FromDeck)
            + "'s next phrase in " + Count(_state.BarsToGo, "bar") + ". You then have " + Count(_state.LengthBars, "bar")
            + " to mix it in. Press again to cancel.",
        TransitionChipGlyph.BeatCells when IsQueued => "Deck " + Deck(_state.ToDeck) + " starts on the IN marker in "
            + Count(_state.BeatsToGo, "beat") + ".",
        TransitionChipGlyph.BeatCells => "Be done with deck " + Deck(_state.FromDeck) + " by the OUT marker, in "
            + Count(_state.BeatsToGo, "beat") + ".",
        TransitionChipGlyph.Mix => "Mix deck " + Deck(_state.ToDeck) + " in: " + Count(_state.BarsToGo, "bar")
            + " to the OUT marker. The faders and EQ are yours.",
        TransitionChipGlyph.Refused => Refusal(_state.Why),
        _ => string.Empty,
    };

    void IEventHandler<TransitionChanged>.Handle(in TransitionChanged e)
    {
        if (e == _state) return;
        _state = e;
        _cells = new bool[CellsPerBar];
        if (Glyph == TransitionChipGlyph.BeatCells)
            for (var i = 0; i < CellsPerBar && i < e.BeatsToGo; i++) _cells[i] = true;
        NotifyAll();
    }

    void IEventHandler<TransitionSettingsChanged>.Handle(in TransitionSettingsChanged e)
    {
        _editable = e.Editable;
        NotifyAll();
    }

    private void NotifyAll()
    {
        foreach (var name in _names) PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private string Refusal(TransitionRefusal why) => why switch
    {
        TransitionRefusal.NotLoaded => "Can't queue: both decks need a track loaded.",
        TransitionRefusal.NoAnalysis => "Can't queue: a deck has no beat grid yet. Wait for its analysis to finish.",
        TransitionRefusal.OtherNotPlaying => "Can't queue: the other deck has to be playing, because its phrases set the line.",
        TransitionRefusal.AlreadyPlaying => "Can't queue: this deck is already playing.",
        TransitionRefusal.NoPhrases => "Can't queue: the playing deck has no phrase line left before its end.",
        TransitionRefusal.TempoOutOfReach => "Can't queue: the two tempos are too far apart to match.",
        _ => "Can't queue a transition now.",
    };

    private string Deck(int index) => (index + 1).ToString(CultureInfo.InvariantCulture);

    private string Count(int n, string unit) =>
        n.ToString(CultureInfo.InvariantCulture) + " " + unit + (n == 1 ? string.Empty : "s");
}
