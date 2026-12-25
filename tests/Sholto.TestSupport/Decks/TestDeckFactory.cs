using Sholto.App.Audio.Playback;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stages;
using Sholto.App.Analysis.Stores;
using Sholto.App.Analysis.ToolBoundary;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.TimeStretch;
using Sholto.Data.Timing;
using Sholto.TestSupport.Tools;

namespace Sholto.TestSupport.Decks;

/// <summary>Builds a deck through the real <see cref="DeckFactory"/>, wired as
/// SholtoStackFactory wires it, except that every collaborator that would reach a
/// subprocess, the database or a basic-analysis run is its inert stand-in
/// (<see cref="NullExternalTool"/>, the Null* stores, an analysis provider that throws).
/// The tests using it never run analysis, so none of those is reached. A test that loads a
/// track (attached to an engine) can hand in its own <see cref="IPlaybackProviderFactory"/> to
/// see the providers the deck builds.</summary>
internal sealed class TestDeckFactory : IDeckFactory
{
    private readonly IPlaybackProviderFactory _providers;
    private readonly bool _liveChain;
    // Null: the SoundFlow playback over _providers.
    private readonly IDeckPlaybackFactory? _playbacks;

    /// <summary>Decks whose providers are the real ones at default options.</summary>
    public TestDeckFactory()
        : this(new PlaybackProviderFactoryBuilder().Build())
    {
    }

    public TestDeckFactory(IPlaybackProviderFactory providers)
    {
        _providers = providers;
    }

    /// <summary>Decks over a playback the test supplies.</summary>
    public TestDeckFactory(IDeckPlaybackFactory playbacks)
        : this()
    {
        _playbacks = playbacks;
    }

    /// <param name="liveChain">True builds the deck with the app's own chain (<see cref="DeckEffectFactory.DeckChain"/>: TRIM
    /// first, as SholtoStackFactory wires it); false the bare effect chain, as before.</param>
    public TestDeckFactory(IPlaybackProviderFactory providers, bool liveChain)
    {
        _providers = providers;
        _liveChain = liveChain;
    }

    /// <summary>What basic analysis finds in a track these decks load; null (the default) makes it throw, as a deck that is never analysed does.</summary>
    public Func<DecodedTrack, BasicAnalysis>? Finds { get; init; }

    public IDeckPorts Create()
    {
        var decoder = new AudioFileDecoder([]);
        var reporter = new AnalysisReporter(Array.Empty<string>());
        var peaks = new WaveformPeakAnalyzer(
            new WaveformBandSplitterFactory(new BiquadFactory(), Options.Create(new WaveformBandOptions())));
        var stemStage = new StemAnalysisStage(
            new ToolStemAnalysisStep(new NullExternalTool(), _ => Path.GetTempPath(), new FixedStemDevice(StemDevice.Cpu), new ToolOutcomeFactory(), "ffmpeg"),
            new StemDecoderBuilder().Build(decoder), peaks, new VocalRegionAnalyzer(Options.Create(new VocalRegionOptions()), new VocalRegionMeter(Options.Create(new VocalRegionOptions())), new RecordingLogFactory().Create("Deck")), reporter,
            new FixedStemDevice(StemDevice.Cpu), new SemaphoreStemGate());
        var decks = new DeckFactory(
            decoder, stemStage, reporter,
            new AnalysisProvider((track, _) => Finds is { } finds
                ? Task.FromResult(finds(track))
                : throw new NotImplementedException("TestDeckFactory decks never run basic analysis.")),
            new NullKeyAnalysisStore(), new NullVocalRegionEditStore(), new NullGridAdjustmentStore(), new KeyAnalyzer(Options.Create(new KeyAnalysisOptions())), new BeatgridFactory(),
            _playbacks ?? new SoundFlowDeckPlaybackFactory(
                _liveChain ? new DeckEffectFactoryBuilder().Build().DeckChain : new DeckEffectFactoryBuilder().Build().Chain,
                _providers, decoder, new RecordingLogFactory()),
            new ImmediateAppThread(), Options.Create(new LoopOptions()), Options.Create(new KeyLockOptions()),
            Options.Create(new StemMixtureOptions()),
            new RecordingLogFactory());
        return decks.Create();
    }
}
