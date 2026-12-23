using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>The transition chip between the decks: the countdown to the phrase line, the last bar's beat cells, the
/// running mix, or why a transition was refused. Fed by <see cref="TransitionChanged"/> (a state event, so the
/// last one replays on subscribe); every property is re-notified on each change, which the conductor publishes only
/// when the stage, the count or the blink changes. Counting down to a playing set's join it also shows blend or cut.</summary>
public sealed class TransitionChipViewModel : IEventHandler<TransitionChanged>, INotifyPropertyChanged
{
    private const int CellsPerBar = 4;

    private readonly string[] _names =
    [
        nameof(IsVisible), nameof(Glyph), nameof(BarsToGo), nameof(BeatsToGo), nameof(FlashOn), nameof(IsDimmed), nameof(ToolTip),
        nameof(Digit), nameof(IsClock), nameof(IsBeatCells), nameof(IsMix), nameof(IsRefused), nameof(BeatCells),
        nameof(IsBlend), nameof(IsCut),
    ];

    private readonly SetPlayViewModel? _setPlay;
    private TransitionChanged _state = new(TransitionStage.Idle, -1, -1, 0, 0, 0, 0, 0, false, TransitionRefusal.None);
    private bool[] _cells = new bool[CellsPerBar];

    public TransitionChipViewModel(IEventSubscriber subscriber, SetPlayViewModel? setPlay = null)
    {
        _setPlay = setPlay;
        if (setPlay is not null) setPlay.JoinAheadChanged += NotifyStyle;
        subscriber.Subscribe<TransitionChanged>(this);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public TransitionChipGlyph Glyph => _state.Stage switch
    {
        TransitionStage.Armed or TransitionStage.PreRoll when _state.BarsToGo <= 1 => TransitionChipGlyph.BeatCells,
        TransitionStage.Armed or TransitionStage.PreRoll => TransitionChipGlyph.Clock,
        TransitionStage.Running => TransitionChipGlyph.Mix,
        TransitionStage.Refused => TransitionChipGlyph.Refused,
        _ => TransitionChipGlyph.None,
    };

    public bool IsVisible => Glyph != TransitionChipGlyph.None;
    public int BarsToGo => _state.BarsToGo;
    public int BeatsToGo => _state.BeatsToGo;
    public bool FlashOn => _state.FlashOn;
    public bool IsDimmed => !_state.FlashOn && Glyph is TransitionChipGlyph.Clock or TransitionChipGlyph.BeatCells;
    public bool IsClock => Glyph == TransitionChipGlyph.Clock;
    public bool IsBeatCells => Glyph == TransitionChipGlyph.BeatCells;
    public bool IsMix => Glyph == TransitionChipGlyph.Mix;
    public bool IsRefused => Glyph == TransitionChipGlyph.Refused;
    public IReadOnlyList<bool> BeatCells => _cells;

    /// <summary>The set's join coming up is a blend; false for a transition queued by hand.</summary>
    public bool IsBlend => IsCountdown && _setPlay?.NextStyle == JoinStyle.Blend;

    public bool IsCut => IsCountdown && _setPlay?.NextStyle == JoinStyle.Cut;

    private bool IsCountdown => Glyph is TransitionChipGlyph.Clock or TransitionChipGlyph.BeatCells;

    public string Digit => Glyph is TransitionChipGlyph.Clock or TransitionChipGlyph.BeatCells
        ? _state.BarsToGo.ToString(CultureInfo.InvariantCulture)
        : string.Empty;

    public string ToolTip => Glyph switch
    {
        TransitionChipGlyph.Clock => "Deck " + Deck(_state.ToDeck) + " comes in on deck " + Deck(_state.FromDeck)
            + "'s next phrase in " + Count(_state.BarsToGo, "bar") + ". Press again to cancel.",
        TransitionChipGlyph.BeatCells => "Deck " + Deck(_state.ToDeck) + " comes in on the line in "
            + Count(_state.BeatsToGo, "beat") + ".",
        TransitionChipGlyph.Mix => "Mixing deck " + Deck(_state.ToDeck) + " in.",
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
        foreach (var name in _names) PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    private void NotifyStyle()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsBlend)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsCut)));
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
