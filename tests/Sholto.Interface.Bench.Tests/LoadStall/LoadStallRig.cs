using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Timing;
using Sholto.App.Memory;
using Sholto.Interface.Bench.Engines;
using Sholto.Interface.Bench.LoadStall;
using Sholto.Interface.Bench.Rendering;

namespace Sholto.Interface.Bench.Tests.LoadStall;

/// <summary>The load-stall probe composed as Bench's <c>Program</c> composes it, over tracks generated once into a temp folder
/// (five 5-minute WAVs, about 290 MB, deleted afterwards).</summary>
public sealed class LoadStallRig : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), $"sholto-load-stall-{Guid.NewGuid():N}");

    public LoadStallRig()
    {
        var naudio = new NAudioDecoding();
        var decoder = new AudioFileDecoder([new Mp3DecodeStrategy(naudio), new WavDecodeStrategy(naudio)]);
        var pool = new BufferPool<float>(Options.Create(new BufferPoolOptions()));
        var deckFactory = new BenchDeckFactory(decoder, new NoOpStemAnalysisStep(),
            new AnalysisProvider((_, _) => throw new NotSupportedException("the load-stall scenario models cached analysis")),
            Options.Create(new WaveformBandOptions()), new Sholto.Data.Timing.ImmediateAppThread(), new RecordingLogFactory(),
            new PreparedKeyAnalysisStore());
        NativeProbe = new LoadStallProbe(new BenchDeck(new NativeBenchEngineFactory(deckFactory, decoder, new RecordingLogFactory())), decoder,
            new StemDecoder(decoder, new PoolBackgroundWork(), pool, new StemManifestFile()),
            new CheckedStemMixtureBalancer(new StemMixtureBalancer(), new StemMixtureCheck(Options.Create(new StemMixtureOptions())), new RecordingLogFactory().Create("Deck")),
            new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()), Options.Create(new GainStagingOptions())),
            new PlayingDecksGcLatencyFactory(new GcLatencyPolicy(), new NoGcLatencyPolicy()), new PacedAudioThreadFactory(), new GcMeter(), pool, Options.Create(Settings));
        Probe = new LoadStallProbe(new BenchDeck(deckFactory), decoder, new StemDecoder(decoder, new PoolBackgroundWork(), pool, new StemManifestFile()),
            new CheckedStemMixtureBalancer(new StemMixtureBalancer(), new StemMixtureCheck(Options.Create(new StemMixtureOptions())), new RecordingLogFactory().Create("Deck")),
            new CueOutputRouterFactory(Options.Create(new AudioTimingOptions()), Options.Create(new GainStagingOptions())),
            new PlayingDecksGcLatencyFactory(new GcLatencyPolicy(), new NoGcLatencyPolicy()), new PacedAudioThreadFactory(), new GcMeter(), pool, Options.Create(Settings));
        Fixture = new LoadStallFixtureFactory().Create(_dir, Settings);
        new LoadStallFixtureWriter(new SyntheticTrackWriter(), new StemManifestFile()).Write(Fixture, Settings);
    }

    public LoadStallOptions Settings { get; } = new();
    public LoadStallProbe Probe { get; }
    /// <summary>The same scenario on the Rust engine, over the same tracks.</summary>
    public LoadStallProbe NativeProbe { get; }
    public LoadStallFixture Fixture { get; }

    public void Dispose()
    {
        if (Directory.Exists(_dir)) Directory.Delete(_dir, recursive: true);
    }
}
