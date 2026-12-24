using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio.Decoding;
using Sholto.App.Decks;
using Sholto.App.Dsp;
using Sholto.App.Library;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.App.Loading;

namespace Sholto.App.Tests.Performance;

/// <summary>A real headless <see cref="CoreStack"/> built from the Sholto.App factories: real pure-compute
/// collaborators, no database, no audio device, no stems on disk, decks from <see cref="TestDeckFactory"/>.
/// The app thread is immediate and the bus throws on a failed handler.</summary>
internal sealed class HeadlessCore
{
    /// <param name="rekordboxImport">False builds the core as the host does with Features.RekordboxImport off.</param>
    /// <param name="setLists">True builds the core as the host does with Features.SetLists on.</param>
    public HeadlessCore(bool rekordboxImport = true, bool setLists = false)
    {
        var bus = new DataBus(new ThrowingFailureSink());
        var appThread = new ImmediateAppThread();
        var stemPresence = new StemFilePresence(_ => Path.Combine(Path.GetTempPath(), "sholto-tests-no-stems"), new StemManifestFile());
        var clock = new SettableFrameClock();
        var barFeatures = new BarFeatureExtractor(new PhraseSectionOptions());
        var sections = new PhraseSectionAnalyzer(barFeatures, new PhraseSectionLabeler(new PhraseSectionOptions()), new PhraseSectionOptions());
        var sessions = new DeckSessionFactory(
            new TestDeckFactory(), sections, clock, appThread, bus, new RecordingLogFactory(), new NullAudioCallbackStamp());
        Core = new CoreFactory(
            new TrackScanner(new FileRatingScale()), new NullKeyAnalysisStore(), stemPresence,
            new AnalysisReporter(new[] { AnalysisSteps.Beats }), new KeyAnalyzer(Microsoft.Extensions.Options.Options.Create(new KeyAnalysisOptions())), new AudioFileDecoder([]),
            new EqualPowerCrossfade(), appThread, bus, clock, new Sholto.TestSupport.Tools.UnavailableStemSeparator(),
            Microsoft.Extensions.Options.Options.Create(new LoadOptions()),
            Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.HotCueOptions()), new RecordingLogFactory(),
            Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.Loops.ManualLoopOptions()), Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.MemoryCues.MemoryCueOptions()),
            rekordboxImport ? Microsoft.Extensions.Options.Options.Create(new Sholto.App.Browsing.Rekordbox.RekordboxImportOptions()) : null, Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.AutoGainOptions()), Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.MagnetismOptions()),
            new Sholto.App.Analysis.Pooling.BufferPool<float>(Microsoft.Extensions.Options.Options.Create(new Sholto.App.Analysis.Pooling.BufferPoolOptions())),
            setLists ? Microsoft.Extensions.Options.Options.Create(new Sholto.App.SetLists.SetListOptions()) : null, Microsoft.Extensions.Options.Options.Create(new Sholto.App.Transitions.TransitionOptions()),
            new SectionLayoutFactory(sections, new RecordingLogFactory().Create("Deck")), barFeatures, TimeProvider.System).Build(sessions.Create(0), sessions.Create(1));
        Bus = bus;
    }

    public CoreStack Core { get; }
    public DataBus Bus { get; }
}
