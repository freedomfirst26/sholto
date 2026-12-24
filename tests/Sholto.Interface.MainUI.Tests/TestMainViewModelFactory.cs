using Sholto.App.Audio.Decoding;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.Controls.Knob;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.App.Analysis.Processing;
using Sholto.App.Analysis.Reporting;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.App;
using Sholto.App.Decks;
using Sholto.Interface.MainUI.Models;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.Glance;
using Sholto.App.Dsp;
using Sholto.App.Library;
using Sholto.App.Loading;
using Sholto.Interface.MainUI.PhraseTransitions;
using Sholto.Interface.MainUI.Tests.ViewModels;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>Builds a real <see cref="MainViewModel"/> over a real headless core the way Bench's
/// BenchAppFactory does: real pure-compute collaborators, no database, no audio device, no stems on
/// disk, and decks from <see cref="TestDeckFactory"/>. Callers run
/// <see cref="AvaloniaTestApp.EnsureStarted"/> first (themes load through the
/// AssetLoader). The app thread is immediate and the bus throws on a failed handler. A tour factory, when given,
/// is passed through to the main view model's factory.</summary>
internal sealed class TestMainViewModelFactory(ITutorialViewModelFactory? tutorial = null)
{
    private readonly ITutorialViewModelFactory? _tutorial = tutorial;

    public TestApp Create(IAudioFileDecoder decoder)
    {
        var themes = new ThemeStackFactory(new RecordingLogFactory()).Build();
        // A filesystem query against a directory that never exists always answers
        // "not present".
        var stemPresence = new StemFilePresence(_ => Path.Combine(Path.GetTempPath(), "sholto-tests-no-stems"), new StemManifestFile());
        var tagRecency = new TagRecency();
        var bus = new DataBus(new ThrowingFailureSink());
        var appThread = new ImmediateAppThread();
        var clock = new SettableFrameClock();
        var barFeatures = new BarFeatureExtractor(new PhraseSectionOptions());
        var sections = new PhraseSectionAnalyzer(barFeatures, new PhraseSectionLabeler(new PhraseSectionOptions()), new PhraseSectionOptions());
        var sessions = new DeckSessionFactory(
            new TestDeckFactory(), sections, clock, appThread, bus, new RecordingLogFactory(), new NullAudioCallbackStamp());
        var deck1 = sessions.Create(0);
        var deck2 = sessions.Create(1);
        var core = new CoreFactory(
            new TrackScanner(new FileRatingScale()), new NullKeyAnalysisStore(), stemPresence,
            new AnalysisReporter(new[] { AnalysisSteps.Beats }), new KeyAnalyzer(Options.Create(new KeyAnalysisOptions())), decoder,
            new EqualPowerCrossfade(), appThread, bus, clock, new Sholto.TestSupport.Tools.UnavailableStemSeparator(),
            Microsoft.Extensions.Options.Options.Create(new LoadOptions()),
            Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.HotCueOptions()), new RecordingLogFactory(),
            Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.Loops.ManualLoopOptions()), Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.MemoryCues.MemoryCueOptions()),
            Microsoft.Extensions.Options.Options.Create(new Sholto.App.Browsing.Rekordbox.RekordboxImportOptions()), Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.AutoGainOptions()), Microsoft.Extensions.Options.Options.Create(new Sholto.App.Decks.MagnetismOptions()),
            new Sholto.App.Analysis.Pooling.BufferPool<float>(Microsoft.Extensions.Options.Options.Create(new Sholto.App.Analysis.Pooling.BufferPoolOptions())),
            setListOptions: null, Microsoft.Extensions.Options.Options.Create(new Sholto.App.Transitions.TransitionOptions()), new SectionLayoutFactory(sections, new RecordingLogFactory().Create("Deck")), barFeatures, TimeProvider.System).Build(deck1, deck2);
        var rows = new LibraryRowsViewModel(bus, new TrackRowFactory(themes.Context));
        var deckViewModels = new DeckViewModelFactory(
            bus, bus, themes.Context, Options.Create(new FeatureOptions()), Options.Create(new DeckViewOptions()), Options.Create(new WaveformStyleOptions()),
            new DiscBloomFactory(new ManualFrameClock()), new ManualFrameClock(), new TransitionWindowFactory(), new RideAlongProjector());
        var deck1ViewModel = deckViewModels.Create(0);
        var deck2ViewModel = deckViewModels.Create(1);
        var clocks = new DeckViewModelClockSource(deck1ViewModel, deck2ViewModel);
        var ratings = new RatingClickConfirm(bus, clock, Options.Create(new RatingClickOptions()));
        var glance = new GlanceViewModelFactory(
            bus, bus, bus, appThread, clock, rows, tagRecency,
            new GlanceHeaderViewModel(clocks, clock, bus, new DeckSlotFactory(clocks, new FixedMotionPreference(false), Options.Create(new GlanceViewOptions()))),
            new FixedMotionPreference(false), Options.Create(new GlanceViewOptions()), ratings, new RecordingLogFactory()).Create();
        var vm = new MainViewModelBuilder(bus, appThread, themes, tagRecency, rows, glance,
            deck1ViewModel, deck2ViewModel, ratings) { Tutorial = _tutorial }.Build();
        return new TestApp(vm, core, bus);
    }
}
