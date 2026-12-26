using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Health;
using Sholto.Data.Library;
using Sholto.Data.Loading;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Recording;
using Sholto.Data.SetLists;
using Sholto.Data.Stems;
using Sholto.Data.Transitions;

namespace Sholto.Interface.Mcp.Snapshot;

/// <summary>The snapshot, kept current from the bus's events. State events replay on subscribe, so it is complete as soon
/// as <see cref="Start"/> returns. An event for a deck or stem that does not exist is ignored.</summary>
public sealed class AppSnapshot(IEventSubscriber subscriber, bool phraseTransitions) : IAppSnapshot, IAppSnapshotFeed,
    IEventHandler<DeckContentChanged>, IEventHandler<DeckFrame>, IEventHandler<DeckPlayStateChanged>,
    IEventHandler<DeckTempoChanged>, IEventHandler<DeckMixChanged>, IEventHandler<DeckChannelChanged>, IEventHandler<DeckKeyLockChanged>, IEventHandler<DeckKeyShiftChanged>,
    IEventHandler<DeckLoopChanged>, IEventHandler<DeckCuePointChanged>, IEventHandler<DeckSectionsChanged>,
    IEventHandler<DeckHotCuesChanged>, IEventHandler<DeckMemoryChanged>, IEventHandler<StemMuteChanged>, IEventHandler<StemLevelChanged>,
    IEventHandler<HeadphoneCueChanged>, IEventHandler<LoadAccepted>, IEventHandler<TrackLoadFailed>,
    IEventHandler<TrackAlreadyOnDeck>,
    IEventHandler<CrossfaderChanged>, IEventHandler<TransitionChanged>,
    IEventHandler<LoadConfirmPending>, IEventHandler<MagnetLinkChanged>, IEventHandler<MixRecordingChanged>,
    IEventHandler<SelectionChanged>, IEventHandler<StartupSettled>,
    IEventHandler<SetPlayChanged>
{
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly DeckSnapshot[] _decks = [new(0), new(1)];
    private readonly List<IDisposable> _subscriptions = [];

    public MixSnapshot Mix { get; } = new() { PhraseTransitionsOn = phraseTransitions };

    public SetPlayChanged SetPlay { get; private set; }

    public DeckSnapshot Deck(int deck) => _decks[deck];

    public void Start()
    {
        _subscriptions.Add(_subscriber.Subscribe<DeckContentChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckFrame>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckPlayStateChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckTempoChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckMixChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckChannelChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckKeyLockChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckKeyShiftChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckLoopChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckCuePointChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckSectionsChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckHotCuesChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<DeckMemoryChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<StemMuteChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<StemLevelChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<HeadphoneCueChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<LoadAccepted>(this));
        _subscriptions.Add(_subscriber.Subscribe<TrackLoadFailed>(this));
        _subscriptions.Add(_subscriber.Subscribe<TrackAlreadyOnDeck>(this));
        _subscriptions.Add(_subscriber.Subscribe<CrossfaderChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<TransitionChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<LoadConfirmPending>(this));
        _subscriptions.Add(_subscriber.Subscribe<MagnetLinkChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<MixRecordingChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<SelectionChanged>(this));
        _subscriptions.Add(_subscriber.Subscribe<StartupSettled>(this));
        _subscriptions.Add(_subscriber.Subscribe<SetPlayChanged>(this));
    }

    public void Dispose()
    {
        foreach (var subscription in _subscriptions) subscription.Dispose();
        _subscriptions.Clear();
    }

    void IEventHandler<DeckContentChanged>.Handle(in DeckContentChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.Content = e;
    }

    void IEventHandler<DeckFrame>.Handle(in DeckFrame e)
    {
        if (Find(e.Deck) is { } deck) deck.Frame = e;
    }

    void IEventHandler<DeckPlayStateChanged>.Handle(in DeckPlayStateChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.Play = e;
    }

    void IEventHandler<DeckTempoChanged>.Handle(in DeckTempoChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.Tempo = e;
    }

    void IEventHandler<DeckMixChanged>.Handle(in DeckMixChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.Volume = e;
    }

    void IEventHandler<DeckChannelChanged>.Handle(in DeckChannelChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.Channel = e;
    }

    void IEventHandler<DeckKeyLockChanged>.Handle(in DeckKeyLockChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.KeyLock = e;
    }

    void IEventHandler<DeckKeyShiftChanged>.Handle(in DeckKeyShiftChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.KeyShift = e;
    }

    void IEventHandler<DeckLoopChanged>.Handle(in DeckLoopChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.Loop = e;
    }

    void IEventHandler<DeckCuePointChanged>.Handle(in DeckCuePointChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.CuePoint = e;
    }

    void IEventHandler<DeckSectionsChanged>.Handle(in DeckSectionsChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.Sections = e;
    }

    void IEventHandler<DeckHotCuesChanged>.Handle(in DeckHotCuesChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.HotCues = e.Cues;
    }

    void IEventHandler<DeckMemoryChanged>.Handle(in DeckMemoryChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.MemoryPoints = e.Points;
    }

    void IEventHandler<StemMuteChanged>.Handle(in StemMuteChanged e)
    {
        if (Find(e.Deck) is { } deck && IsStem(e.Stem)) deck.StemMuted[e.Stem] = e.Muted;
    }

    void IEventHandler<StemLevelChanged>.Handle(in StemLevelChanged e)
    {
        if (Find(e.Deck) is { } deck && IsStem(e.Stem)) deck.StemLevel[e.Stem] = e.Level;
    }

    void IEventHandler<HeadphoneCueChanged>.Handle(in HeadphoneCueChanged e)
    {
        if (Find(e.Deck) is { } deck) deck.HeadphoneCue = e.On;
    }

    void IEventHandler<LoadAccepted>.Handle(in LoadAccepted e)
    {
        if (Find(e.Deck) is { } deck) deck.LastLoadAccepted = e;
    }

    void IEventHandler<TrackLoadFailed>.Handle(in TrackLoadFailed e)
    {
        if (Find(e.Deck) is { } deck) deck.LastLoadFailure = e;
    }

    void IEventHandler<TrackAlreadyOnDeck>.Handle(in TrackAlreadyOnDeck e)
    {
        if (Find(e.Deck) is { } deck) deck.LastAlreadyOnDeck = e;
    }

    void IEventHandler<CrossfaderChanged>.Handle(in CrossfaderChanged e) => Mix.Crossfader = e;


    void IEventHandler<TransitionChanged>.Handle(in TransitionChanged e) => Mix.Transition = e;

    void IEventHandler<LoadConfirmPending>.Handle(in LoadConfirmPending e) => Mix.LoadConfirm = e;

    void IEventHandler<MagnetLinkChanged>.Handle(in MagnetLinkChanged e) => Mix.Magnet = e;

    void IEventHandler<MixRecordingChanged>.Handle(in MixRecordingChanged e) => Mix.Recording = e;

    void IEventHandler<SelectionChanged>.Handle(in SelectionChanged e) => Mix.Selection = e;

    void IEventHandler<StartupSettled>.Handle(in StartupSettled e) => Mix.StartupSettled = true;

    void IEventHandler<SetPlayChanged>.Handle(in SetPlayChanged e) => SetPlay = e;

    private DeckSnapshot? Find(int deck) => deck >= 0 && deck < _decks.Length ? _decks[deck] : null;

    private bool IsStem(int stem) => stem is >= 0 and < StemMuteChanged.StemsPerDeck;
}
