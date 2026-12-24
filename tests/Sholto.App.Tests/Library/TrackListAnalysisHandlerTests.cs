using Sholto.App.Audio.BatchAnalysis;
using Sholto.App.Library;
using Sholto.App.Browsing;
using Sholto.Data.Analysis;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Data.Tracklist;
using Xunit;

namespace Sholto.App.Tests.Library;

/// <summary>Track List ▸ Analyse: the songs in the Track List the catalog knows go to the batch analyser, its
/// progress comes back as <see cref="TrackListAnalysisProgressChanged"/> and onto the rows, one run at a time, and
/// a cancel (or an emptied list) starts no further songs.</summary>
public class TrackListAnalysisHandlerTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);
    private static readonly string A = LibrarySessionRig.Alpha.FilePath;
    private static readonly string B = LibrarySessionRig.Bravo.FilePath;
    private static readonly string C = LibrarySessionRig.Charlie.FilePath;
    private const string Missing = "/music/not-in-catalog.mp3";
    private readonly Origin _from = new(InterfaceIds.MainUI, "track-list", "analyse");
    private readonly RecordingProgressEvents _events = new();
    private readonly LibrarySessionRig _rig = new();
    private TrackList _list = null!;

    private async Task ReadyAsync(params string[] listPaths)
    {
        await _rig.Library.ScanAsync("/music", _rig.Stack());
        _list = new TrackList(_rig.Library, new ImmediateAppThread(), _rig.Bus, new RecordingLogFactory().Create("TrackList"));
        foreach (var path in listPaths) _list.Handle(new LoadSongToTrackList(path, _from));
    }

    private TrackListAnalysisHandler Handler(IBatchAnalyzer? analyzer) => Handler(new FakeBatchAnalyzerFactory(analyzer));

    private TrackListAnalysisHandler Handler(FakeBatchAnalyzerFactory factory) =>
        new(_list, new LibraryAnalysisRunner(factory, _rig.LibraryCatalog, _rig.Library, new ImmediateAppThread(),
            new RecordingLogFactory().Create("LibraryAnalysis")), _events, new RecordingLogFactory().Create("TrackListAnalysis"));

    [Fact]
    public async Task Only_track_list_songs_the_catalog_knows_go_to_the_analyser_in_list_order()
    {
        await ReadyAsync(C, Missing, A);
        var analyzer = new ScriptedBatchAnalyzer(new Dictionary<string, BatchTrackState>());

        Handler(analyzer).Handle(new AnalyzeTrackList(_from));

        Assert.Equal([C, A], analyzer.Paths);
    }

    [Fact]
    public async Task An_empty_track_list_sends_one_empty_finished_event_and_does_not_call_the_analyser()
    {
        await ReadyAsync();
        var factory = new FakeBatchAnalyzerFactory(new ScriptedBatchAnalyzer(new Dictionary<string, BatchTrackState>()));

        Handler(factory).Handle(new AnalyzeTrackList(_from));

        Assert.Equal([new TrackListAnalysisProgressChanged(0, 0, 0, false)], _events.Events);
        Assert.Equal(0, factory.Created);
    }

    [Fact]
    public async Task Skipped_and_finished_count_as_done_failed_as_failed_and_the_last_event_is_not_running()
    {
        await ReadyAsync(A, B, C);
        var analyzer = new ScriptedBatchAnalyzer(new Dictionary<string, BatchTrackState>
        {
            [A] = BatchTrackState.Skipped,
            [B] = BatchTrackState.Failed,
        });

        Handler(analyzer).Handle(new AnalyzeTrackList(_from));
        var last = await _events.Finished.Task.WaitAsync(Wait);

        Assert.Equal(new TrackListAnalysisProgressChanged(2, 3, 1, false), last);
        Assert.Equal(new TrackListAnalysisProgressChanged(0, 3, 0, true), _events.Events[0]);
        Assert.Equal(5, _events.Events.Count);
    }

    [Fact]
    public async Task A_finished_song_gets_its_bpm_and_key_on_its_row_and_no_spinner()
    {
        await ReadyAsync(A);

        Handler(new ScriptedBatchAnalyzer(new Dictionary<string, BatchTrackState>())).Handle(new AnalyzeTrackList(_from));
        await _events.Finished.Task.WaitAsync(Wait);

        var row = _rig.Row(LibrarySessionRig.Alpha);
        Assert.Equal(128, row.Bpm);
        Assert.NotNull(row.MusicalKey);
        Assert.False(row.IsAnalyzing);
    }

    [Fact]
    public async Task A_song_shows_the_spinner_while_it_is_being_analysed()
    {
        await ReadyAsync(A);
        var analyzer = new GatedBatchAnalyzer();

        Handler(analyzer).Handle(new AnalyzeTrackList(_from));
        await analyzer.FirstStarted.Task.WaitAsync(Wait);

        Assert.True(_rig.Row(LibrarySessionRig.Alpha).IsAnalyzing);
        analyzer.Release();
        await _events.Finished.Task.WaitAsync(Wait);
        Assert.False(_rig.Row(LibrarySessionRig.Alpha).IsAnalyzing);
    }

    [Fact]
    public async Task A_failed_song_shows_its_error_on_the_row()
    {
        await ReadyAsync(A);

        Handler(new ScriptedBatchAnalyzer(new Dictionary<string, BatchTrackState> { [A] = BatchTrackState.Failed }))
            .Handle(new AnalyzeTrackList(_from));
        await _events.Finished.Task.WaitAsync(Wait);

        Assert.Equal("boom", _rig.Row(LibrarySessionRig.Alpha).AnalysisFailure);
    }

    [Fact]
    public async Task A_song_cut_short_by_a_cancel_is_counted_failed_but_not_marked_on_its_row()
    {
        await ReadyAsync(A);
        var analyzer = new CancelFailingBatchAnalyzer();
        var handler = Handler(analyzer);

        handler.Handle(new AnalyzeTrackList(_from));
        await analyzer.Started.Task.WaitAsync(Wait);
        handler.Handle(new CancelTrackListAnalysis(_from));
        var last = await _events.Finished.Task.WaitAsync(Wait);

        Assert.Equal(new TrackListAnalysisProgressChanged(0, 1, 1, false), last);
        var row = _rig.Row(LibrarySessionRig.Alpha);
        Assert.Null(row.AnalysisFailure);
        Assert.False(row.IsAnalyzing);
    }

    [Fact]
    public async Task A_second_analyse_while_one_is_running_is_ignored()
    {
        await ReadyAsync(A, B, C);
        var analyzer = new GatedBatchAnalyzer();
        var factory = new FakeBatchAnalyzerFactory(analyzer);
        var handler = Handler(factory);

        handler.Handle(new AnalyzeTrackList(_from));
        await analyzer.FirstStarted.Task.WaitAsync(Wait);
        handler.Handle(new AnalyzeTrackList(_from));

        Assert.Equal(1, analyzer.Runs);
        Assert.Equal(1, factory.Created);
        analyzer.Release();
        Assert.Equal(new TrackListAnalysisProgressChanged(3, 3, 0, false), await _events.Finished.Task.WaitAsync(Wait));
    }

    [Fact]
    public async Task Cancel_starts_no_further_songs_and_ends_the_run()
    {
        await ReadyAsync(A, B, C);
        var analyzer = new GatedBatchAnalyzer();
        var handler = Handler(analyzer);

        handler.Handle(new AnalyzeTrackList(_from));
        await analyzer.FirstStarted.Task.WaitAsync(Wait);
        handler.Handle(new CancelTrackListAnalysis(_from));
        analyzer.Release();
        var last = await _events.Finished.Task.WaitAsync(Wait);

        Assert.Equal([A], analyzer.Started);
        Assert.Equal(new TrackListAnalysisProgressChanged(1, 3, 0, false), last);
    }

    [Fact]
    public async Task Clearing_the_track_list_cancels_the_run()
    {
        await ReadyAsync(A, B, C);
        var analyzer = new GatedBatchAnalyzer();
        var handler = Handler(analyzer);

        handler.Handle(new AnalyzeTrackList(_from));
        await analyzer.FirstStarted.Task.WaitAsync(Wait);
        _list.Handle(new ClearTrackList(_from));
        analyzer.Release();
        var last = await _events.Finished.Task.WaitAsync(Wait);

        Assert.False(last.Running);
        Assert.True(last.Done < last.Total);
    }

    [Fact]
    public async Task After_a_cancelled_run_a_new_analyse_starts_again()
    {
        await ReadyAsync(A, B);
        var analyzer = new GatedBatchAnalyzer();
        var handler = Handler(analyzer);
        handler.Handle(new AnalyzeTrackList(_from));
        await analyzer.FirstStarted.Task.WaitAsync(Wait);
        handler.Handle(new CancelTrackListAnalysis(_from));
        analyzer.Release();
        await _events.Finished.Task.WaitAsync(Wait);

        handler.Handle(new AnalyzeTrackList(_from));

        Assert.Equal(2, analyzer.Runs);
    }

    [Fact]
    public async Task Cancel_with_nothing_running_does_nothing()
    {
        await ReadyAsync(A);

        Handler(new ScriptedBatchAnalyzer(new Dictionary<string, BatchTrackState>())).Handle(new CancelTrackListAnalysis(_from));

        Assert.Empty(_events.Events);
    }

    [Fact]
    public async Task Without_a_database_nothing_runs_and_one_empty_finished_event_is_sent()
    {
        await ReadyAsync(A);

        Handler(analyzer: null).Handle(new AnalyzeTrackList(_from));

        Assert.Equal([new TrackListAnalysisProgressChanged(0, 0, 0, false)], _events.Events);
    }
}
