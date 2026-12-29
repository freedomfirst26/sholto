using Sholto.App.Library;
using Sholto.App.SetLists;
using Sholto.App.Tests.Transitions;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;
using Sholto.App.Transitions;

namespace Sholto.App.Tests.SetLists;

/// <summary>A set player over the two simulated decks of <see cref="TransitionSim"/>, with the conductor's word given by the test, a
/// loader that lands a song at once (unless told not to) and a set the test writes. Songs are named by a letter. Both decks
/// start out stopped, holding songs of the DJ's own.</summary>
internal sealed class SetPlaySim : ICommandHandler<LoadTrackIntoDeck>
{
    private const int SampleRate = 48000;

    private readonly Guid _setId = Guid.NewGuid();
    private readonly RecordingHandler<SetPlayChanged> _events = new();
    private readonly Origin _origin = new(InterfaceIds.Bench, "test", "set");
    private int _revision = 1;

    public SetPlaySim()
    {
        var bus = new DataBus(new ThrowingFailureSink());
        bus.Subscribe(_events);
        Player = new SetPlayer(Decks.Decks, Decks.PlannedJoins, this, Reader, Settle, Decks.Clock, bus,
            new RecordingLogFactory().Create("SetPlayer"));
        Player.Start();
    }

    public TransitionSim Decks { get; } = new();

    public RecordingTempoSettle Settle { get; } = new();

    public SettableSetListReader Reader { get; } = new();

    public SetPlayer Player { get; }

    /// <summary>Every load the player asked for.</summary>
    public List<LoadTrackIntoDeck> Loads { get; } = [];

    /// <summary>Loads stay "loading" until <see cref="Land"/>.</summary>
    public bool HoldLoads { get; set; }

    /// <summary>What a queue of <paramref name="deck"/> would find now.</summary>
    public PlannedJoin? OfferedInto(int deck) => Decks.PlannedJoins.Into(deck);

    public IReadOnlyList<SetPlayChanged> Events => _events.Received;

    public SetPlayChanged Last => _events.Received[^1];

    /// <summary>One place in the set: the song named by <paramref name="letter"/>, with a planned join unless told otherwise.</summary>
    public SetSong Song(string letter, int fromBar = 40, JoinState state = JoinState.Ready, SongProfileState profile = SongProfileState.Ready)
    {
        var entry = Guid.NewGuid();
        return new SetSong(entry, new SongProfile(Guid.NewGuid(), profile) { FilePath = PathOf(letter), Title = letter },
            new SetJoin(entry, Guid.Empty, state) { FromBar = fromBar, ToBar = 8, LengthBars = 16, Settings = Settings });
    }

    /// <summary>What every planned join here asks for: 16 bars, the outgoing vocals leave.</summary>
    public TransitionSettings Settings { get; } = new(TransitionLength.Sixteen, TransitionStemMove.Switch,
        Out: new TransitionDeckSettings(Drums: true, Vocals: false, Instrumental: true), In: new TransitionDeckSettings(true, true, true));

    public string PathOf(string letter) => $"/music/{letter}.mp3";

    /// <summary>Save these songs as the set; the last has no join.</summary>
    public void Save(params SetSong[] songs)
    {
        var linked = songs.Select((s, i) => i == songs.Length - 1
            ? s with { ToNext = null }
            : s with { ToNext = s.ToNext! with { ToEntryId = songs[i + 1].EntryId } }).ToArray();
        Reader.Detail = new SetListDetail(_setId, "Test", _revision++, default, linked, 0, 0);
    }

    /// <summary>Save again and tell the player.</summary>
    public void Edit(params SetSong[] songs)
    {
        Save(songs);
        Player.Handle(new SetListsChanged(_setId, _revision, Deleted: false));
    }

    public void Delete() => Player.Handle(new SetListsChanged(_setId, _revision, Deleted: true));

    public void Press(Guid from = default) => Player.Handle(new StartSetList(_setId, from, _origin));

    /// <summary>LOAD NEXT.</summary>
    public void LoadNext() => Player.Handle(new LoadNextSetSong(_origin));

    /// <summary>The conductor says where the transition into <paramref name="toDeck"/> stands; the DJ queued it.</summary>
    public void Transition(TransitionStage stage, int toDeck = 1, int barsToGo = 0) =>
        Player.Handle(new TransitionChanged(stage, 1 - toDeck, toDeck, 40, 8, 16, barsToGo, 0, false, TransitionRefusal.None));

    public void Stop() => Player.Handle(new StopSetList(_origin));

    public void Play(int deck) => (deck == 0 ? Decks.PortsA : Decks.PortsB).Spy.Play();

    public void Pause(int deck) => (deck == 0 ? Decks.PortsA : Decks.PortsB).Spy.Pause();

    /// <summary>Put a deck's playhead on a bar.</summary>
    public void Seek(int deck, double bar) =>
        (deck == 0 ? Decks.PortsA : Decks.PortsB).ScriptedPlayhead.PositionFrames = (long)Math.Round(Decks.Bars.Seconds(deck, bar) * SampleRate);

    /// <summary>The DJ loads the song named by <paramref name="letter"/> by hand.</summary>
    public void LoadByHand(int deck, string letter)
    {
        BeginLoad(deck, PathOf(letter));
        Land(deck);
    }

    public void Frame(double ms = 16)
    {
        Decks.Step(ms);
        Player.OnFrame(Decks.Clock.Now);
    }

    public void Run(double seconds)
    {
        for (int i = 0; i < (int)Math.Round(seconds * 100); i++) Frame(10);
    }

    /// <summary>The audio of the song a deck is loading arrives.</summary>
    public void Land(int deck)
    {
        var session = Decks.Decks.DeckFor(deck);
        session.LoadTrack(session.LoadedTrack!, session.LoadedTrack!.FilePath, []);
        Decks.SetGrid(deck, 124, TransitionSim.FirstDownbeatSec);
        Seek(deck, 0);
    }

    public void Fail(int deck)
    {
        var session = Decks.Decks.DeckFor(deck);
        var path = session.LoadedTrack!.FilePath;   // read first: a failed load gives the deck back to the track before it
        session.LoadFailed();
        Player.Handle(new TrackLoadFailed(deck, path, "x"));
    }

    void ICommandHandler<LoadTrackIntoDeck>.Handle(in LoadTrackIntoDeck command)
    {
        Loads.Add(command);
        // As the app's loader: a deck that holds the track is left alone unless the command says to load it afresh.
        if (!command.Reload && Decks.Decks.DeckFor(command.Deck) is { LoadState: DeckLoadState.Loading or DeckLoadState.Loaded } deck
            && deck.LoadedTrack?.FilePath == command.FilePath) return;
        BeginLoad(command.Deck, command.FilePath);
        if (!HoldLoads) Land(command.Deck);
    }

    private void BeginLoad(int deck, string path)
    {
        Pause(deck);
        Decks.Decks.DeckFor(deck).BeginLoad(new Track(path, path, "", TimeSpan.FromMinutes(3)));
    }
}
