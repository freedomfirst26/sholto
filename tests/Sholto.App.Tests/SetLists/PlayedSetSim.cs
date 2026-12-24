using Microsoft.Extensions.Options;
using Sholto.App.Library;
using Sholto.App.SetLists;
using Sholto.App.Tests.Transitions;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.SetLists;

/// <summary>A set played for real on the two simulated decks of <see cref="TransitionSim"/>: the app's own set player, phrase
/// transition and tempo settle. Loading a song lands it at once, on its own beat grid.</summary>
internal sealed class PlayedSetSim : ICommandHandler<LoadTrackIntoDeck>
{
    private const int LongestSongBars = 200;

    private readonly SetListDetail _set;
    private readonly RecordingHandler<SetPlayChanged> _events = new();
    private readonly SetPlayer _player;

    public PlayedSetSim(SetListDetail set)
    {
        _set = set;
        var bus = new DataBus(new ThrowingFailureSink());
        bus.Subscribe(_events);
        var options = Options.Create(new SetListOptions());
        _player = new SetPlayer(Decks.Decks, Decks.PlannedJoins, this, new SettableSetListReader { Detail = set }, new TempoSettle(Decks.Decks, options),
            Decks.Clock, bus, new RecordingLogFactory().Create("SetPlayer"));
        _player.Start();
        Decks.Bus.Subscribe<TransitionChanged>(_player);
    }

    public TransitionSim Decks { get; } = new(trackBars: LongestSongBars);

    /// <summary>Every <see cref="SetPlayChanged"/> so far.</summary>
    public IReadOnlyList<SetPlayChanged> Events => _events.Received;

    public SetPlayChanged Last => _events.Received[^1];

    public void Start() => _player.Handle(new StartSetList(_set.Id, Guid.Empty, new Origin(InterfaceIds.Bench, "test", "set")));

    /// <summary>LOAD NEXT.</summary>
    public void LoadNext() => _player.Handle(new LoadNextSetSong(new Origin(InterfaceIds.Bench, "test", "set")));

    /// <summary>One video frame, the player right after the transition as in the app.</summary>
    public void Frame(double ms)
    {
        Decks.Step(ms);
        _player.OnFrame(Decks.Clock.Now);
    }

    void ICommandHandler<LoadTrackIntoDeck>.Handle(in LoadTrackIntoDeck command)
    {
        var path = command.FilePath;
        var song = _set.Songs.First(place => place.Song.FilePath == path).Song;
        var deck = Decks.Decks.DeckFor(command.Deck);
        var track = new Track(path, song.Title, song.Artist, TimeSpan.FromSeconds(song.DurationSec));
        deck.BeginLoad(track);
        deck.LoadTrack(track, path, []);
        Decks.SetGrid(command.Deck, song.Bpm, song.FirstDownbeatSec);
        (command.Deck == 0 ? Decks.PortsA : Decks.PortsB).ScriptedPlayhead.PositionFrames = 0;
        deck.SyncPlayPosition();
    }
}
