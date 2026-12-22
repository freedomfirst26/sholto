using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Loudness;
using Sholto.App.Analysis.Scheduling;
using Sholto.Data.Appearance;

namespace Sholto.App.Analysis.Tests.Analyzers;

public class LoudnessBackfillAnalysisDecoratorTests
{
    private readonly RecordingLogFactory _logs = new();

    private BasicAnalysis Analysis(double? lufs) =>
        new(new WaveformPeaks([0f], [0.5f], [0f], [0f], [0f], 1024, 48000), 120, [0.5], [0.5], LoudnessLufs: lufs);

    private sealed class FixedProvider(BasicAnalysis analysis) : IAnalysisProvider
    {
        private readonly BasicAnalysis _analysis = analysis;
        public Task<BasicAnalysis> GetAsync(DecodedTrack track, CancellationToken ct = default) => Task.FromResult(_analysis);
        public IBasicAnalysisRequest Begin(string filePath, CancellationToken ct = default) =>
            new BasicAnalysisRequest(_ => Task.FromResult(_analysis));
        public Task<BasicAnalysis> RecomputeAsync(DecodedTrack track, CancellationToken ct = default) => Task.FromResult(_analysis);
    }

    private sealed class FixedLoudness(double? lufs) : ILoudnessAnalyzer
    {
        private readonly double? _lufs = lufs;
        public int Calls { get; private set; }
        public double? Measure(float[] samples, int channels, int sampleRate) { Calls++; return _lufs; }
    }

    private sealed class InlineBackground : IBackgroundWork
    {
        public Task RunAsync(Action work, CancellationToken ct = default) { work(); return Task.CompletedTask; }
        public Task<T> RunAsync<T>(Func<T> work, CancellationToken ct = default) => Task.FromResult(work());
    }

    private sealed class RecordingStore : Stores.IBasicAnalysisStore
    {
        public List<BasicAnalysis> Puts { get; } = [];
        public string Name => "test";
        public Task<BasicAnalysis?> TryGetAsync(string filePath) => Task.FromResult<BasicAnalysis?>(null);
        public Task PutAsync(string filePath, BasicAnalysis analysis) { Puts.Add(analysis); return Task.CompletedTask; }
        public Task<IReadOnlyDictionary<string, double>> GetDetectedBpmsAsync() =>
            Task.FromResult<IReadOnlyDictionary<string, double>>(new Dictionary<string, double>());
    }

    private readonly DecodedTrack _track = new("/music/a.mp3", new float[4096], 48000, 2);

    [Fact]
    public async Task An_older_analysis_gets_its_loudness_measured_and_written_back_with_beats_unchanged()
    {
        var store = new RecordingStore();
        var provider = new LoudnessBackfillAnalysisDecorator(
            new FixedProvider(Analysis(null)), new FixedLoudness(-7.5), new InlineBackground(), store, _logs);

        var result = await provider.GetAsync(_track);

        Assert.Equal(-7.5, result.LoudnessLufs);
        Assert.Equal([0.5], result.BeatTimes);
        Assert.Equal(120, result.Bpm);
        Assert.Equal(-7.5, Assert.Single(store.Puts).LoudnessLufs);
    }

    [Fact]
    public async Task An_analysis_that_has_its_loudness_passes_through_unmeasured()
    {
        var store = new RecordingStore();
        var loudness = new FixedLoudness(-7.5);
        var existing = Analysis(-11.0);
        var provider = new LoudnessBackfillAnalysisDecorator(
            new FixedProvider(existing), loudness, new InlineBackground(), store, _logs);

        Assert.Same(existing, await provider.GetAsync(_track));
        Assert.Equal(0, loudness.Calls);
        Assert.Empty(store.Puts);
    }

    [Fact]
    public async Task A_silent_track_is_not_written_back()
    {
        var store = new RecordingStore();
        var provider = new LoudnessBackfillAnalysisDecorator(
            new FixedProvider(Analysis(null)), new FixedLoudness(null), new InlineBackground(), store, _logs);

        Assert.Null((await provider.GetAsync(_track)).LoudnessLufs);
        Assert.Empty(store.Puts);
    }
}
