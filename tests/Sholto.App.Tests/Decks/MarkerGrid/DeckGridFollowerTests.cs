using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Decks;
using Sholto.App.Decks.MarkerGrid;
using Sholto.App.Library;
using Sholto.App.Browsing;
using Sholto.App.Library.Markers;
using Sholto.App.Tests.Library.Rekordbox;
using Sholto.App.Tests.Loading;
using Sholto.Data.Timing;

namespace Sholto.App.Tests.Decks.MarkerGrid;

/// <summary>The grid follower over two real deck sessions whose grids the test adjusts: one remap of the track's saved
/// positions, then the memory points, hot cues and cue point re-read, in that order; nothing for an uncatalogued track,
/// before the database is up, or when the grid was only loaded.</summary>
public class DeckGridFollowerTests
{
    private static readonly Track Alpha = new("/music/a.mp3", "Alpha", "Zed", TimeSpan.FromMinutes(3));
    private static readonly Track Stray = new("/elsewhere/z.mp3", "Stray", "Nobody", TimeSpan.FromMinutes(3));
    private static readonly Beatgrid At120 = new(0, 0.5, 4, 180);
    private static readonly Beatgrid At120Nudged = new(0.010, 0.5, 4, 180);

    private readonly List<string> _log = [];
    private readonly F9SpyBeatgrid _grid1 = new();
    private readonly F9SpyBeatgrid _grid2 = new();
    private readonly IDeckSession _deck1;
    private readonly IDeckSession _deck2;
    private readonly LibrarySession _library;
    private readonly RecordingLogFactory _logs;
    private readonly LoggingMarkerGridStore _store;
    private readonly DeckGridFollower _follower;

    public DeckGridFollowerTests()
    {
        _store = new LoggingMarkerGridStore(_log);
        _deck1 = new DeckSessionRig(new F9BeatgridPorts(new ScriptedPorts(new TestDeckFactory().Create()), _grid1)).Session;
        _deck2 = new DeckSessionRig(new F9BeatgridPorts(new ScriptedPorts(new TestDeckFactory().Create()), _grid2)).Session;
        var library = new LibrarySessionRig(_deck1, _deck2, Alpha);
        library.Scan();
        _library = library.Library;
        _logs = library.Logs;
        _follower = new DeckGridFollower(
            library.Decks, _library, new MarkerGridMapping(), new DeckTrackDataReload(
                new ReloadLogMemory(_log), new ReloadLogHotCues(_log), new ReloadLogCuePoint(_log), new ImmediateAppThread()),
            new MarkerWriteQueue(), _logs.Create("MarkerGrid"));
    }

    private static void Load(IDeckSession deck, Track track)
    {
        deck.BeginLoad(track);
        deck.LoadTrack(track, track.FilePath, [], bpmMultiplier: 1.0);
    }

    [Fact]
    public void FollowerRemapsThenReloadsAll()
    {
        _follower.Attach(_store);
        Load(_deck2, Alpha);

        _grid2.RaiseGridAdjusted(At120, At120Nudged);

        Assert.Equal(
            [$"remap {_library.TrackIdFor(Alpha.FilePath)}", "memory 1", "hot cues 1", "cue point 1"], _log);
        Assert.Equal(16.010, _store.LastMap!(16.0), 9);   // the remap moves positions with the grid
        Assert.Equal(18.010, _store.LastMapEnd!(16.0, 18.0), 9);
    }

    [Fact]
    public void FollowerIgnoresUncataloguedTrack()
    {
        _follower.Attach(_store);
        Load(_deck1, Stray);

        _grid1.RaiseGridAdjusted(At120, At120Nudged);

        Assert.Empty(_log);
    }

    [Fact]
    public void FollowerDoesNothingBeforeTheDatabase()
    {
        Load(_deck1, Alpha);

        _grid1.RaiseGridAdjusted(At120, At120Nudged);

        Assert.Empty(_log);
    }

    [Fact]
    public void LoadingATrackMovesNothing()
    {
        _follower.Attach(_store);

        Load(_deck1, Alpha);

        Assert.Empty(_log);   // no GridAdjusted on load (A2): the grid arriving never moves saved positions
    }

    [Fact]
    public void AFailedRemapIsLoggedAndTheNextAdjustmentStillRuns()
    {
        _follower.Attach(_store);
        Load(_deck1, Alpha);
        _store.FailNext = true;

        _grid1.RaiseGridAdjusted(At120, At120Nudged);
        _grid1.RaiseGridAdjusted(At120Nudged, At120);

        var id = _library.TrackIdFor(Alpha.FilePath);
        Assert.Equal([$"remap {id}", "memory 0", "hot cues 0", "cue point 0"], _log);
        Assert.Contains(_logs.Lines, l => l.Message.Contains("failed"));
    }

    /// <summary>Logs each remap and keeps the last map; can fail once.</summary>
    private sealed class LoggingMarkerGridStore(List<string> log) : IMarkerGridStore
    {
        private readonly List<string> _log = log;

        public Func<double, double>? LastMap { get; private set; }
        public Func<double, double, double>? LastMapEnd { get; private set; }
        public bool FailNext { get; set; }

        public Task RemapAsync(Guid trackId, Func<double, double> map, Func<double, double, double> mapEnd)
        {
            if (FailNext)
            {
                FailNext = false;
                return Task.FromException(new IOException("disk gone"));
            }
            _log.Add($"remap {trackId}");
            LastMap = map;
            LastMapEnd = mapEnd;
            return Task.CompletedTask;
        }
    }
}
