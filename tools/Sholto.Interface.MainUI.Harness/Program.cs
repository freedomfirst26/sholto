using Sholto.App;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Stores;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Timing;
using Sholto.App.Dsp;
using Sholto.App.Lifecycle;
using Sholto.App.Mixer;
using Sholto.App.Storage;
using Sholto.App.Storage.Backup;
using Sholto.App.Performance;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;
using Sholto.Data.Tutorial;
using Sholto.Host;
using Sholto.Interface.Bench.Controller;
using Sholto.Interface.Bench.Engines;
using Sholto.Interface.Bench.Headless;
using Sholto.Interface.Bench.Rendering;
using Sholto.Interface.Bench.Scenario;
using Sholto.Interface.Keyboard;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Dispatching;
using Sholto.Interface.MainUI.Harness.Ui;
using Sholto.Interface.MainUI.Harness.Showcase;
using Sholto.Interface.MainUI.Harness.State;
using Sholto.Interface.MainUI.Theming;
using Sholto.App.Analysis.Harmony;
using Sholto.App.Storage.Database;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.Controller.Gestures;
using Sholto.Host.Configuration;
using Sholto.Host.Logging;
using Sholto.Host.Stacks;

namespace Sholto.Interface.MainUI.Harness;

/// <summary>
/// Entry point and composition root of the MainUI harness. <c>Main</c> is the one static (forced by
/// the runtime); it builds each collaborator exactly once, hands them to <see cref="HarnessCli"/>
/// and runs it. The headless core underneath is the same one the bench builds
/// (<see cref="HeadlessCoreFactory"/>); the window, MainUI's input stack and Avalonia.Headless are
/// what this project adds.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        // The one console log factory: every logging collaborator below gets it.
        var logs = new ConsoleLogFactory(Console.Out);
        // Set lists are behind an off-by-default flag, as in the app; SHOLTO_HARNESS_SETLISTS=1 turns them on, with made-up sets.
        // SHOLTO_HARNESS_PHRASES=1 turns the phrase transitions on, as Features.PhraseTransitions does in the app; following a set
        // needs them, so SHOLTO_HARNESS_SETLISTS=1 does too.
        var setListsOn = Environment.GetEnvironmentVariable("SHOLTO_HARNESS_SETLISTS") == "1";
        var features = new FeatureOptions
        {
            SetLists = setListsOn,
            PhraseTransitions = setListsOn || Environment.GetEnvironmentVariable("SHOLTO_HARNESS_PHRASES") == "1",
        };
        var options = new SholtoOptions(logs, features);
        var decoder = new NoOpAudioFileDecoder();
        var stemStep = new NoOpStemAnalysisStep();
        var analysisProvider = new AnalysisProvider(
            compute: (_, _) => throw new NotSupportedException(
                "The MainUI harness does no beat analysis on the tracks it loads."));
        var appThread = new AvaloniaAppThread();
        var deckFactory = new BenchDeckFactory(decoder, stemStep, analysisProvider, options.WaveformBands, appThread, logs,
            new NullKeyAnalysisStore());
        // The track loader and the scenarios' load steps decode for real, so a library track loads onto a deck the way
        // it does in the app. MP3 and WAV only: no ffmpeg, no FLAC. The deck's own decode port stays the no-op one
        // above.
        var naudioDecoding = new NAudioDecoding();
        var loaderDecoder = new AudioFileDecoder([new Mp3DecodeStrategy(naudioDecoding), new WavDecodeStrategy(naudioDecoding)]);
        var engines = new NativeBenchEngineFactory(deckFactory, logs);
        var benchDeck = new BenchDeck(engines, loaderDecoder);
        var crossfade = new EqualPowerCrossfade();
        var deckAdvance = new NativeDeckAdvance(engines);

        // Avalonia allows its headless setup once per process: this is the ONE
        // BenchHeadlessApp, handed to the factory the UI host uses. A second
        // instance would throw (see BenchHeadlessApp's doc).
        var headlessApp = new BenchHeadlessApp();
        // The one bus, as in the app: the deck sessions publish, the controller adapter subscribes,
        // the view models follow, and the command handlers register.
        var bus = new DataBus(new ConsoleHandlerFailureSink(logs));
        // No audio device here: the system report's audio timing query answers "not available".
        bus.Register<GetAudioTiming, AudioTimingReading>(new AudioTimingQueryHandler(new NullAudioTimingSource()));
        // No database here: the tour's progress lives in memory, so F1 and the welcome have an answer to ask.
        var tutorialProgress = new MemoryTutorialProgressStore();
        bus.Register<SaveTutorialProgress>(tutorialProgress);
        bus.Register<GetTutorialProgress, Task<TutorialProgress>>(tutorialProgress);
        var setLists = features.SetLists ? new DemoSetLists(bus, appThread) : null;
        if (setLists is not null)
        {
            bus.Register<GetSetLists, Task<IReadOnlyList<SetListSummary>>>(setLists);
            bus.Register<GetSetList, Task<SetListDetail?>>(setLists);
            bus.Register<GetSongOverview, Task<SongOverview?>>(setLists);
            bus.Register<SaveSetList>(setLists);
            bus.Register<StartSetList>(setLists);
            bus.Register<StopSetList>(setLists);
            bus.Register<LoadNextSetSong>(setLists);
            bus.Register<SetJoins>(setLists);
        }
        var coreFactory = new HeadlessCoreFactory(benchDeck, loaderDecoder, bus, new ManualFrameClock(), appThread, logs);
        // Disposed when Main returns: deletes the temp library database the scans filled.
        using var demoLibrary = new DemoLibrary(new SholtoStorage(new DatabaseStackFactory(new KeyFactory(), logs), new SholtoDbContextOptionsFactory(), new LibraryBackup(), new LibraryLocation(), logs));
        var uiHost = new UiHost(
            new BenchAppFactory(headlessApp, coreFactory, bus, bus, bus, options, appThread, logs),
            deckAdvance,
            new GestureHostFactory(options.Controllers),
            new ScenarioGestureFactory(),
            new CoreSnapshot(),
            new StateDiff(),
            crossfade,
            new InputStackFactory(bus, bus, bus, bus, bus, new CommandHandlersFactory(appThread, bus, new NullHintCounter(), options.Glance, logs, options.BeatJump,
                    new Sholto.App.Recording.NullMixRecording()), new PerformanceFactory(logs, bus),
                new ControllerInputFactory(logs, options.Feature.Value.PhraseTransitions), new KeyboardInputFactory(options.Feature.Value.PhraseTransitions),
                new Sholto.App.SetLists.SetPlayerFactory(), logs),
            options,
            new ImmediateAppThread(),
            new MasterCueOutput(crossfade),
            new NullAppLifecycle(),
            loaderDecoder,
            new ShowcaseAnalysisFactory(new DemoWaveformFactory()),
            new KeyFactory(),
            bus,
            demoLibrary,
            new TransitionWatch(bus),
            setLists);

        var missingSound = new MissingSoundShot(headlessApp, new ThemeStackFactory(logs), new ThemeBrushesFactory());

        return new HarnessCli(new ScenarioFactory(), uiHost, missingSound).Run(args);
    }
}
