using Sholto.App.Audio.BatchAnalysis;
using Sholto.App.Browsing;
using Sholto.Data.Timing;
using Xunit;

namespace Sholto.App.Tests.Library;

/// <summary>One library analysis at a time: what starts, what is refused, and what the caller is told.</summary>
public class LibraryAnalysisRunnerTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);
    private static readonly string A = LibrarySessionRig.Alpha.FilePath;
    private static readonly string B = LibrarySessionRig.Bravo.FilePath;
    private readonly LibrarySessionRig _rig = new();
    private readonly List<LibraryAnalysisProgress> _reports = [];
    private readonly TaskCompletionSource<LibraryAnalysisProgress> _finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public LibraryAnalysisRunnerTests() => _rig.Scan();

    private LibraryAnalysisRunner Runner(FakeBatchAnalyzerFactory factory) =>
        new(factory, _rig.LibraryCatalog, _rig.Library, new ImmediateAppThread(), _rig.Logs.Create("LibraryAnalysis"));

    private void Report(LibraryAnalysisProgress progress)
    {
        lock (_reports) _reports.Add(progress);
        if (!progress.Running) _finished.TrySetResult(progress);
    }

    [Fact]
    public void Known_songs_run_in_the_order_given_and_each_step_is_reported()
    {
        var analyzer = new ScriptedBatchAnalyzer(new Dictionary<string, BatchTrackState> { [A] = BatchTrackState.Failed });
        var runner = Runner(new FakeBatchAnalyzerFactory(analyzer));

        Assert.True(runner.TryStart([B, "/music/not-in-catalog.mp3", A], Report));

        Assert.Equal([B, A], analyzer.Paths);
        Assert.Equal([new(0, 0, 2, true), new(1, 0, 2, true), new(1, 1, 2, true), new(1, 1, 2, false)], _reports);
        Assert.False(runner.IsRunning);
    }

    [Fact]
    public void With_no_known_song_nothing_starts_and_no_analyser_is_built()
    {
        var factory = new FakeBatchAnalyzerFactory(new ScriptedBatchAnalyzer(new Dictionary<string, BatchTrackState>()));
        var runner = Runner(factory);

        Assert.False(runner.TryStart([], Report));
        Assert.False(runner.TryStart(["/music/not-in-catalog.mp3"], Report));

        Assert.Equal(0, factory.Created);
        Assert.Empty(_reports);
    }

    [Fact]
    public void Without_a_database_nothing_starts()
    {
        var runner = Runner(new FakeBatchAnalyzerFactory(null));

        Assert.False(runner.TryStart([A], Report));

        Assert.False(runner.IsRunning);
        Assert.Empty(_reports);
    }

    [Fact]
    public async Task A_second_start_is_refused_and_leaves_the_first_run_alone()
    {
        var analyzer = new GatedBatchAnalyzer();
        var runner = Runner(new FakeBatchAnalyzerFactory(analyzer));
        Assert.True(runner.TryStart([A], Report));
        var second = new List<LibraryAnalysisProgress>();

        Assert.True(runner.IsRunning);
        Assert.False(runner.TryStart([B], second.Add));
        analyzer.Release();

        Assert.Equal(new LibraryAnalysisProgress(1, 0, 1, false), await _finished.Task.WaitAsync(Wait));
        Assert.Equal(1, analyzer.Runs);
        Assert.Empty(second);
    }

    [Fact]
    public async Task Cancel_takes_no_further_songs_and_the_next_run_can_start()
    {
        var analyzer = new GatedBatchAnalyzer();
        var runner = Runner(new FakeBatchAnalyzerFactory(analyzer));
        runner.TryStart([A, B], Report);

        runner.Cancel();
        analyzer.Release();

        Assert.Equal(new LibraryAnalysisProgress(1, 0, 2, false), await _finished.Task.WaitAsync(Wait));
        Assert.True(runner.TryStart([B], _ => { }));
    }

    [Fact]
    public void Cancel_with_nothing_running_does_nothing()
    {
        Runner(new FakeBatchAnalyzerFactory(null)).Cancel();

        Assert.Empty(_reports);
    }
}
