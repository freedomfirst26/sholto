using Sholto.App.Audio.BatchAnalysis;
using Sholto.App.Browsing;
using Sholto.App.Library;
using Sholto.App.SetLists;
using Sholto.App.Tests.Library;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Analysis;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;
using Sholto.Data.Tracklist;
using Xunit;

namespace Sholto.App.Tests.SetLists;

/// <summary>Analysing chosen songs: ids become files, progress comes back as <see cref="SongAnalysisProgressChanged"/>, and it
/// shares one runner with the Track List analysis without either touching the other's run.</summary>
public class SongAnalysisTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);
    private readonly Origin _from = new("test", "songs", "analyze");
    private readonly LibrarySessionRig _rig = new();
    private readonly List<SongAnalysisProgressChanged> _songEvents = [];
    private readonly List<TrackListAnalysisProgressChanged> _listEvents = [];
    private readonly TaskCompletionSource<SongAnalysisProgressChanged> _songsFinished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<TrackListAnalysisProgressChanged> _listFinished = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TrackList _list;

    public SongAnalysisTests()
    {
        _rig.Scan();
        _list = new TrackList(_rig.Library, new ImmediateAppThread(), _rig.Bus, _rig.Logs.Create("TrackList"));
        _rig.Bus.Subscribe(new ActionEventHandler<SongAnalysisProgressChanged>(e =>
        {
            _songEvents.Add(e);
            if (!e.Running) _songsFinished.TrySetResult(e);
        }));
        _rig.Bus.Subscribe(new ActionEventHandler<TrackListAnalysisProgressChanged>(e =>
        {
            _listEvents.Add(e);
            if (!e.Running) _listFinished.TrySetResult(e);
        }));
    }

    private (SongAnalysis Songs, TrackListAnalysisHandler List) Build(IBatchAnalyzer? analyzer)
    {
        var runner = new LibraryAnalysisRunner(new FakeBatchAnalyzerFactory(analyzer), _rig.LibraryCatalog, _rig.Library,
            new ImmediateAppThread(), _rig.Logs.Create("LibraryAnalysis"));
        return (new SongAnalysis(runner, _rig.LibraryCatalog, _rig.Bus, _rig.Logs.Create("SongAnalysis")),
            new TrackListAnalysisHandler(_list, runner, _rig.Bus, _rig.Logs.Create("TrackListAnalysis")));
    }

    private Guid Id(Track track) => _rig.Library.TrackIdFor(track.FilePath);

    private int LinesOf(string tag) => _rig.Logs.Lines.Count(line => line.Tag == tag);

    [Fact]
    public void Three_songs_with_one_already_done_end_as_three_of_three()
    {
        var analyzer = new ScriptedBatchAnalyzer(new Dictionary<string, BatchTrackState>
        {
            [LibrarySessionRig.Alpha.FilePath] = BatchTrackState.Skipped,
        });

        Build(analyzer).Songs.Handle(new AnalyzeSongs(
            [Id(LibrarySessionRig.Charlie), Id(LibrarySessionRig.Alpha), Id(LibrarySessionRig.Bravo)], _from));

        Assert.Equal([LibrarySessionRig.Charlie.FilePath, LibrarySessionRig.Alpha.FilePath, LibrarySessionRig.Bravo.FilePath], analyzer.Paths);
        Assert.Equal(new SongAnalysisProgressChanged(0, 0, 3, true), _songEvents[0]);
        Assert.Equal(new SongAnalysisProgressChanged(3, 0, 3, false), _songEvents[^1]);
        Assert.Empty(_listEvents);
    }

    [Fact]
    public void Unknown_and_repeated_ids_are_left_out()
    {
        var analyzer = new ScriptedBatchAnalyzer(new Dictionary<string, BatchTrackState>());
        var bravo = Id(LibrarySessionRig.Bravo);

        Build(analyzer).Songs.Handle(new AnalyzeSongs([Guid.NewGuid(), bravo, Guid.Empty, bravo], _from));

        Assert.Equal([LibrarySessionRig.Bravo.FilePath], analyzer.Paths);
        Assert.Equal(new SongAnalysisProgressChanged(1, 0, 1, false), _songEvents[^1]);
    }

    [Fact]
    public void With_only_unknown_ids_or_no_database_one_empty_finished_event_is_sent()
    {
        Build(new ScriptedBatchAnalyzer(new Dictionary<string, BatchTrackState>())).Songs.Handle(new AnalyzeSongs([Guid.NewGuid()], _from));
        Build(analyzer: null).Songs.Handle(new AnalyzeSongs([Id(LibrarySessionRig.Alpha)], _from));

        Assert.Equal([new(0, 0, 0, false), new(0, 0, 0, false)], _songEvents);
    }

    [Fact]
    public async Task A_second_song_run_is_refused_with_the_current_progress()
    {
        var analyzer = new GatedBatchAnalyzer();
        var (songs, _) = Build(analyzer);
        songs.Handle(new AnalyzeSongs([Id(LibrarySessionRig.Alpha), Id(LibrarySessionRig.Bravo)], _from));

        songs.Handle(new AnalyzeSongs([Id(LibrarySessionRig.Charlie)], _from));

        Assert.Equal([new(0, 0, 2, true), new(0, 0, 2, true)], _songEvents);
        Assert.Equal(1, LinesOf("SongAnalysis"));
        analyzer.Release();
        Assert.Equal(new SongAnalysisProgressChanged(2, 0, 2, false), await _songsFinished.Task.WaitAsync(Wait));
        Assert.Equal(1, analyzer.Runs);
    }

    [Fact]
    public async Task A_track_list_run_blocks_a_song_run_and_a_song_cancel_does_not_stop_it()
    {
        var analyzer = new GatedBatchAnalyzer();
        var (songs, list) = Build(analyzer);
        _list.Handle(new LoadSongsToTrackList([LibrarySessionRig.Alpha.FilePath, LibrarySessionRig.Bravo.FilePath], _from));
        list.Handle(new AnalyzeTrackList(_from));

        songs.Handle(new AnalyzeSongs([Id(LibrarySessionRig.Charlie)], _from));
        songs.Handle(new CancelSongAnalysis(_from));
        analyzer.Release();

        Assert.Equal(new TrackListAnalysisProgressChanged(2, 2, 0, false), await _listFinished.Task.WaitAsync(Wait));
        Assert.Equal([new(0, 0, 0, false)], _songEvents);
        Assert.Equal(1, LinesOf("SongAnalysis"));
        Assert.Equal(1, analyzer.Runs);
    }

    [Fact]
    public async Task A_song_run_blocks_a_track_list_run_and_neither_its_cancel_nor_an_emptied_list_stops_it()
    {
        var analyzer = new GatedBatchAnalyzer();
        var (songs, list) = Build(analyzer);
        _list.Handle(new LoadSongToTrackList(LibrarySessionRig.Charlie.FilePath, _from));
        songs.Handle(new AnalyzeSongs([Id(LibrarySessionRig.Alpha), Id(LibrarySessionRig.Bravo)], _from));

        list.Handle(new AnalyzeTrackList(_from));
        list.Handle(new CancelTrackListAnalysis(_from));
        _list.Handle(new ClearTrackList(_from));
        analyzer.Release();

        Assert.Equal(new SongAnalysisProgressChanged(2, 0, 2, false), await _songsFinished.Task.WaitAsync(Wait));
        Assert.Equal([new(0, 0, 0, false)], _listEvents);
        Assert.Equal(1, LinesOf("TrackListAnalysis"));
    }

    [Fact]
    public async Task Cancel_stops_its_own_run()
    {
        var analyzer = new GatedBatchAnalyzer();
        var (songs, _) = Build(analyzer);
        songs.Handle(new AnalyzeSongs([Id(LibrarySessionRig.Alpha), Id(LibrarySessionRig.Bravo)], _from));

        songs.Handle(new CancelSongAnalysis(_from));
        analyzer.Release();

        Assert.Equal(new SongAnalysisProgressChanged(1, 0, 2, false), await _songsFinished.Task.WaitAsync(Wait));
    }
}
