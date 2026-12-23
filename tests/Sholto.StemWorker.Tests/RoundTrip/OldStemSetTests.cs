using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.TestSupport.Logging;

namespace Sholto.StemWorker.Tests.RoundTrip;

/// <summary>A set of stems from before Sholto kept a manifest: separated again once, on the next load, and only then replaced.</summary>
public sealed class OldStemSetTests : IDisposable
{
    private const string Track = "/music/track.mp3";
    private readonly StemRoundTripRig _rig = new();
    private readonly RecordingLog _log = new("Stems");
    private readonly WritingStemStep _worker;
    private readonly CachingStemAnalysisStep _step;
    private readonly NullAnalysisReporter _reporter = new();

    public OldStemSetTests()
    {
        var song = new LoudSong(2);
        _worker = new WritingStemStep(_rig, song);
        _step = new CachingStemAnalysisStep(_worker, new StemFilePresence(_ => _rig.Folder, new StemSetManifestReader()), _log);
        // An old set is the same four files, without the manifest.
        _rig.Write(song);
        File.Delete(_rig.Paths.Manifest);
        File.WriteAllBytes(_rig.Paths.Bass, File.ReadAllBytes(_rig.Paths.Drums));
    }

    public void Dispose() => _rig.Dispose();

    private Dictionary<string, byte[]> Files() =>
        Directory.GetFiles(Path.GetDirectoryName(_rig.Paths.Drums)!).ToDictionary(f => f, File.ReadAllBytes);

    [Fact]
    public async Task Two_loads_separate_it_once_and_the_new_set_replaces_it()
    {
        var separator = new GatedStemSeparator(_step, new SemaphoreStemGate(), _reporter);
        var old = File.ReadAllBytes(_rig.Paths.Bass);

        await Task.WhenAll(separator.SeparateAsync(Track), separator.SeparateAsync(Track));

        Assert.Equal(1, _worker.Runs);
        Assert.NotEqual(old, File.ReadAllBytes(_rig.Paths.Bass));
        Assert.True((await _rig.ReadAsync()).MatchTrack);
        Assert.Equal(5, Files().Count);
    }

    [Fact]
    public async Task A_failed_separation_leaves_it_untouched_and_plays_it_as_it_is()
    {
        _worker.Fails = true;
        var before = Files();

        var paths = await _step.AnalyzeAsync(Track, _reporter);

        Assert.Equal(_rig.Paths, paths);
        Assert.Equal(1, _worker.Runs);
        Assert.Equal(before, Files());
        Assert.False((await _rig.ReadAsync()).MatchTrack);
        Assert.Contains("no model", Assert.Single(_log.Lines).Message);
    }

    [Fact]
    public async Task Without_the_worker_it_is_used_as_it_is()
    {
        _worker.IsAvailable = false;

        Assert.True(_step.CanSupply(Track));
        Assert.Equal(_rig.Paths, await _step.AnalyzeAsync(Track, _reporter));

        Assert.Equal(0, _worker.Runs);
        Assert.False((await _rig.ReadAsync()).MatchTrack);
    }

    [Fact]
    public async Task A_failed_first_separation_still_fails()
    {
        foreach (var file in Files().Keys) File.Delete(file);
        _worker.Fails = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _step.AnalyzeAsync(Track, _reporter));
        _worker.IsAvailable = false;
        Assert.False(_step.CanSupply(Track));
    }

    [Fact]
    public void A_write_that_fails_halfway_keeps_the_old_files_and_leaves_nothing_behind()
    {
        // A folder where the third stem's working file goes: the write fails after two stems.
        var blocker = Directory.CreateDirectory(_rig.Paths.Other + ".part").FullName;
        var before = Files();

        Assert.ThrowsAny<Exception>(() => _rig.Write(new LoudSong(2)));

        Directory.Delete(blocker);
        Assert.Equal(before, Files());
    }
}
