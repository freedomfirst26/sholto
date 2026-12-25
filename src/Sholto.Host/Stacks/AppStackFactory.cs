using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Timing;
using Sholto.App.Dsp;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.BeatTracking;
using Sholto.App.GpuPack;
using Sholto.App.Analysis.Harmony;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Audio.Scheduling;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.ToolBoundary;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.ProblemReports;
using Sholto.Data.Recording;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Data.Tutorial;
using Sholto.App.Audio.Dropouts;
using Sholto.App.Audio.Native;
using Sholto.Data.Health;
using Sholto.App.Audio.Recording;
using Sholto.App.ExternalTools.Discovery;
using Sholto.App.ExternalTools.Processes;
using Sholto.App.Storage;
using Sholto.App.Storage.Backup;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Keyboard;
using Sholto.App;
using Sholto.App.Decks;
using Sholto.App.Lifecycle;
using Sholto.App.Lifecycle.Folders;
using Sholto.App.Mixer;
using Sholto.App.Performance;
using Sholto.App.ProblemReports;
using Sholto.App.Recording;
using Sholto.App.SetLists;
using Sholto.App.Settings;
using Sholto.App.Storage.Database;
using Sholto.App.SystemResources;
using Sholto.Interface.Mcp;
using Sholto.Interface.MainUI.Capture;
using Sholto.Interface.MainUI.Dispatching;
using Sholto.Interface.MainUI.Lifecycle;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Views;

using Sholto.Interface.Controller.Gestures;
using Sholto.Host.AssistantAccess;
using Sholto.Host.Configuration;
using Sholto.Host.Crash;
using Sholto.Host.Logging;
using Sholto.Host.SoundEngine;

namespace Sholto.Host.Stacks;

/// <summary>Builds the app. <paramref name="logsFolder"/> is the data folder's logs directory, where the daily log
/// file is written beside the crash logs. <paramref name="start"/> is what <c>Main</c> found out before; null in tests
/// that compose the app without it.</summary>
public sealed class AppStackFactory(ICrashLogLocator logsFolder, StartFacts? start = null) : IAppStackFactory
{
    private const string SettingsFolderName = "sholto";
    private const string SettingsFileName = "settings.json";

    private readonly ICrashLogLocator _logsFolder = logsFolder;
    private readonly StartFacts _start = start ?? new StartFacts("unknown", "unknown", new LastRun(false, []));
    // Without the start facts (tests, the designer) the DJ's saved choice of sound engine is not read.
    private readonly bool _readsSavedEngine = start is not null;

    public AppStack Create()
    {
        // One KeyFactory, shared by the analysis stack and the storage's
        // database factory (which builds the key serializer).
        var keyFactory = new KeyFactory();
        // The app's one log factory: every logging assembly's entry type below gets it. Each line goes to the console
        // and, UTC-stamped, to today's sholto-<date>.log in the logs folder (written off-thread; flushed at exit).
        var logNames = new DailyLogNames();
        var logFile = new DailyLogFile(_logsFolder, TimeProvider.System, logNames, Environment.ProcessId);
        AppDomain.CurrentDomain.ProcessExit += (_, _) => logFile.Dispose();
        var logs = new TeeLogFactory(new ConsoleLogFactory(Console.Out), logFile);
        var options = new SholtoOptions(logs, new FeatureOptionsReader(logs, new FeatureOptionsFactory(), Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFolderName, SettingsFileName)).Read());
        // Old daily log files go in the background, so start-up never waits on the disk.
        var logRetention = new LogFileRetention(_logsFolder, TimeProvider.System, logNames, options.LogFile);
        _ = Task.Run(logRetention.Prune);
        // What Sholto runs on, and what became of the last run: first in the log, read off the start-up path.
        var systemSummary = new LinuxSystemSummary(_start.Version, _start.Renderers, "/", Environment.GetEnvironmentVariable);
        var systemLog = logs.Create("System");
        foreach (var note in _start.LastRun.Notes)
            systemLog.Warn(note);
        _ = Task.Run(() =>
        {
            foreach (var line in systemSummary.Lines())
                systemLog.Info(line);
        });
        // The app thread (the UI thread), shared by the decks, the entities and the input stack.
        var appThread = new AvaloniaAppThread();
        var toolOutcomes = new ToolOutcomeFactory();
        // One tempo fitter:: the BPM (DetectedBeatsFactory) and the grid anchor (BeatgridAnalyzer) come from the same fit.
        var beatTempoFitter = new BeatTempoFitter(options.BeatFit);
        var detectedBeats = new DetectedBeatsFactory(beatTempoFitter);
        // The analysis folder, late-bound: it has no root until LibraryFolders settles it at startup, and stems fail
        // closed until then.
        var analysisFolder = new AnalysisFolder();
        // Priority ranking: the audio thread real-time, analysis at idle priority and paused while a deck plays.
        var linux = OperatingSystem.IsLinux();
        IThreadScheduling threadScheduling = linux ? new LinuxThreadScheduling() : new NullThreadScheduling();
        var backgroundWork = new BackgroundWork(options.BackgroundWork, threadScheduling);
        var playbackActivity = new PlaybackActivity();
        var batchContext = new BatchRunContext();
        IBackgroundCommandFactory backgroundCommands = new BackgroundCommandFactory(
            options.BackgroundWork, linux ? new LinuxBackgroundToolProbe(Environment.GetEnvironmentVariable) : new NoBackgroundToolProbe());
        var batchPauser = new BatchProcessPauser(playbackActivity, batchContext,
            linux ? new LinuxProcessTreeSignaller() : new NullProcessTreeSignaller(), options.BackgroundWork, logs.Create("Batch"));
        IRealtimeKit realtimeKit = linux ? new RtkitRealtimeKit() : new NullRealtimeKit();
        var audioPromoter = new AudioThreadPromoter(threadScheduling, realtimeKit, options.AudioPriority,
            logs.Create("AudioPriority"));
        // One stamp: the audio callback writes it, the deck sessions read it to anchor the playhead in time.
        var callbackStamp = new AudioCallbackStamp();
        // The GPU pack folder is the one sholto-setup installs to and the stems worker reads (SHOLTO_GPU_DIR overrides it).
        var gpuPack = new GpuPackFolderFactory().Create();
        // Beat detection runs in process: the Beat This! network (MIT weights) in src/Sholto.App.BeatTracking.
        var beatTracking = new BeatAnalyzerFactory(new HttpClient { Timeout = Timeout.InfiniteTimeSpan }, gpuPack)
            .Create(options.BeatTracker, detectedBeats, batchContext, backgroundWork);
        // One pool of track-sized sample arrays for the app's life: the track loader and the stem decoder rent from it, the
        // decks hand arrays back when a track comes off, so loading does not make the GC pause the playing deck.
        var samplePool = new BufferPool<float>(options.BufferPool);
        var storage = new SholtoStorage(new DatabaseStackFactory(keyFactory, logs), new SholtoDbContextOptionsFactory(), new LibraryBackup(), new LibraryLocation(), logs);
        // Which sound engine: SHOLTO_AUDIO_ENGINE when set, else the switch in Settings, read before the database is opened
        // because the decks are built for one engine or the other.
        var engineMarker = new RustEngineRunMarker(_logsFolder, logs.Create("AudioEngine"));
        var engineStart = new SoundEngineSelector(engineMarker).Select(options.AudioEngine.Value,
            _readsSavedEngine ? storage.ReadSetting(SettingsKeys.RustSoundEngine) : null, _start.LastRun);
        if (engineStart.SkippedAfterCrash)
            logs.Create("AudioEngine").Warn("the last run on the Rust sound engine did not end properly: using the C# engine this once");
        // The Rust engine, if it is wanted and its library will do. The C# engine otherwise.
        var native = engineStart.UseRust
            ? new NativeAudioFactory(options.GainStaging, options.Varispeed, options.KeyLock, options.Loop, options.Trim,
                options.EffectDrive, options.PadEffect, options.AudioTiming, options.MixRecording, logs).Create()
            : null;
        var stackFactory = new SholtoStackFactory(
            new ExternalToolStackFactory(
                new ExternalToolFinderFactory(),
                beatTracking.Locator,
                toolOutcomes,
                options.StemSeparation,
                options.BeatTracker,
                analysisFolder,
                logs,
                backgroundCommands,
                batchPauser),
            new AnalysisStackFactory(keyFactory, beatTempoFitter, options.GridHealth, options.WaveformBands, options.WaveformDetail, options.KeyAnalysis, options.VocalRegion, backgroundWork, logs),
            beatTracking.Analyzer,
            storage,
            appThread,
            options.Loop,
            options.Varispeed,
            options.KeyLock,
            options.StemMixture,
            options.PadEffect,
            options.Trim,
            options.EffectDrive,
            backgroundWork,
            batchContext,
            backgroundCommands,
            logs,
            samplePool,
            options.Feature.Value.SetLists,
            native?.Audio?.Decks);
        var stack = stackFactory.Build();
        // The one bus: the App side publishes onto it, the interfaces subscribe to it.
        var bus = new DataBus(new ConsoleHandlerFailureSink(logs));
        if (native?.Refusal is { } refusal)
        {
            engineMarker.Clear();
            bus.Publish(new AudioEngineNotice(refusal));
        }
        if (engineStart.SkippedAfterCrash)
            bus.Publish(new AudioEngineNotice(
                "Sholto did not close properly last time it ran on the Rust sound engine, so this time it is using its usual one."));
        var rustPlaying = native?.Audio is not null;
        var soundEngine = new SoundEngineSwitch(engineStart, rustPlaying,
            new PersistedSwitch(new PersistedChoice(new SettingPreference(stack.LibraryDatabase, SettingsKeys.RustSoundEngine), appThread, logs.Create("AudioEngine"))),
            bus);
        bus.Register(soundEngine);
        soundEngine.Announce();
        // Settings ▸ Save a problem report…: a zip of the logs, made only when the DJ asks and never sent.
        if (_start.LastRun.Crashed)
            bus.Publish(new LastRunCrashed());
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        bus.Register(new ProblemReportHandler(
            new ProblemReportWriter(
                new ProblemReportFiles(_logsFolder.LogsFolder,
                [
                    new LogFileKind(logNames.SearchPattern, options.ProblemReport.Value.DailyLogs),
                    new LogFileKind(CrashLogNotice.SearchPattern, options.ProblemReport.Value.CrashLogs),
                    new LogFileKind(new RunErrorFileNames().SearchPattern, options.ProblemReport.Value.ErrorOutputs),
                ]),
                new SoundEngineSummary(systemSummary, rustPlaying), new PersonalDetailsFilter(home, Environment.UserName),
                new ReportFolders(home, Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)),
                TimeProvider.System, options.ProblemReport),
            bus, appThread, logs));
        // The hint count is asked while the window is being built (the faceplate dock's hint policy), before the
        // input stack registers the other handlers, so it is answered from here.
        var hintCounter = new HintCounter(stack.LibraryDatabase, logs);
        bus.Register<GetHintShownCount, Task<int>>(hintCounter);
        // The tour's progress is asked as soon as its view model is built with the window, so it is answered from here too.
        var tutorialProgress = new TutorialProgressStore(stack.LibraryDatabase, new TutorialProgressCodec(), logs);
        bus.Register<SaveTutorialProgress>(tutorialProgress);
        bus.Register<GetTutorialProgress, Task<TutorialProgress>>(tutorialProgress);
        // Its frame clock, shared by the entities and the input stack.
        var frameClock = new DispatcherFrameClock();
        // MASTER CUE reaches the audio engine through this once the engine exists.
        var crossfade = new EqualPowerCrossfade();
        var masterCueOutput = new MasterCueOutput(crossfade);
        // The mix recording's master tap: one for the app's life, so every router the engine builds (one per
        // output-device switch) feeds the same recording.
        var mixRecorder = new MixRecorder();
        // Where recordings go: the DJ's chosen folder (remembered), else the default; it answers SetMixRecordingFolder.
        var mixRecordingPaths = new MixRecordingPaths(options.MixRecording);
        var mixRecordingFolder = new MixRecordingFolder(
            new PersistedChoice(new SettingPreference(stack.LibraryDatabase, SettingsKeys.MixRecordingFolder), appThread, logs.Create("MixRecordingFolder")),
            mixRecordingPaths, bus, appThread, logs);
        bus.Register<SetMixRecordingFolder>(mixRecordingFolder);
        mixRecordingFolder.Start();
        // SHOLTO_ASSISTANT_SCREENSHOTS=1 → the assistant has a screenshot tool, for working on Sholto itself.
        bool assistantScreenshots = Environment.GetEnvironmentVariable("SHOLTO_ASSISTANT_SCREENSHOTS") == "1";
        // The AI assistant switch: it answers SetAssistantAccess and owns the MCP adapter. It listens to nobody until
        // SholtoStartup starts it.
        var assistantAccess = new AssistantAccessSwitch(
            new McpAdapterFactory(bus, bus, bus, appThread, frameClock, options.Mcp, logs, TimeProvider.System, options.Feature.Value.PhraseTransitions,
                options.Feature.Value.SetLists, assistantScreenshots),
            stack.LibraryDatabase,
            new PersistedSwitch(new PersistedChoice(new SettingPreference(stack.LibraryDatabase, SettingsKeys.AssistantAccess), appThread, logs.Create("AssistantAccess"))),
            options.Feature.Value.Mcp, bus, logs.Create("AssistantAccess"));
        bus.Register(assistantAccess);
        var mixRecording = new MixRecording(native?.Audio?.MixRecorder ?? mixRecorder,
            native?.Audio?.RecordingRings ?? new StereoSampleRingFactory(options.MixRecording),
            mixRecordingPaths, mixRecordingFolder, new WavSinkFactory(), new MixRecordingWriterFactory(options.MixRecording),
            bus, frameClock, logs, options.MixRecording);
        // CPU and memory headroom for the top bar's resources dot. Only Linux can be read; elsewhere the null sampler never
        // reports and the dot stays hidden.
        IResourceSampler resourceSampler = linux
            ? new ProcResourceSampler("/proc/stat", "/proc/meminfo")
            : new NullResourceSampler();
        var cpuMonitor = new ResourceMonitor(resourceSampler, new ResourceLevelClassifier(options.Resources), bus, appThread,
            TimeProvider.System, options.Resources);
        // The NVIDIA GPU's load for the system report (not the top bar), through NVML; no driver, no row.
        IGpuSource gpuSource = linux
            ? new NvmlGpuSource(new NvmlLibrary("libnvidia-ml.so.1"))
            : new NullGpuSource();
        var gpuMonitor = new GpuMonitor(gpuSource, stack.ToolStack.StemDevice, bus, appThread, TimeProvider.System, options.Resources);
        IResourceMonitor resourceMonitor = new CompositeResourceMonitor([cpuMonitor, gpuMonitor]);
        // Audio dropouts: Sholto's late callbacks and PipeWire's xruns (Linux), merged into one AudioDropout event for the top bar.
        var dropoutReporter = new DropoutReporter(appThread, bus, TimeProvider.System, options.Dropouts, logs.Create("Dropout"));
        IPipeWireXrunMonitor xrunMonitor = linux
            ? new PipeWireXrunMonitor(new PwTopProcessFeed(options.Dropouts, logs.Create("Dropout")), new PwTopRowFactory(),
                new PwDumpOwnStreamLocator(new OwnStreamFactory(), Environment.ProcessId), dropoutReporter, TimeProvider.System,
                options.Dropouts, logs.Create("Dropout"))
            : new NoPipeWireXrunMonitor();
        // The audio callback timing: logged once a minute, watched for late callbacks, and readable on demand (the system report asks).
        var timingReporter = new AudioTimingSourceReporter(new DropoutWatchingTimingReporter(
            new AudioTimingReporter(options.AudioTiming, new RuntimeStopWatcher(), logs.Create("AudioTiming")), dropoutReporter, options.Dropouts));
        bus.Register<GetAudioTiming, AudioTimingReading>(new AudioTimingQueryHandler(timingReporter));
        var coreFactory = new CoreFactory(
            stack.TrackScanner, stack.AnalysisStack.KeyStore, stack.ToolStack.StemCache, stack.AnalysisStack.Reporter,
            stack.AnalysisStack.KeyAnalyzer, stack.Decoder, stack.Crossfade, appThread, bus, frameClock,
            new GatedStemSeparator(stack.ToolStack.Stems, stack.StemGate, stack.AnalysisStack.Reporter), options.Load, options.HotCue, logs,
            options.ManualLoop, options.MemoryCue,
            // Behind Features.RekordboxImport: off, the core builds no import, so nothing handles its command.
            options.Feature.Value.RekordboxImport ? options.RekordboxImport : null, options.AutoGain, options.Magnetism, samplePool,
            // Behind Features.SetLists: off, the core builds no set list stack, so nothing handles its commands.
            options.Feature.Value.SetLists ? options.SetList : null, options.Transition,
            new SectionLayoutFactory(stack.AnalysisStack.SongSegments, logs.Create("SongProfiles")), stack.AnalysisStack.BarFeatures, TimeProvider.System,
            new BatchScheduling(backgroundWork, playbackActivity, batchContext, options.BackgroundWork), playbackActivity);
        var lifecycleFactory = new AppLifecycleFactory(
            stack.LibraryDatabase, stack.ThemePreference, stack.MusicDirPreference, stack.AnalysisDirPreference,
            analysisFolder, stack.StemGate, new StemFolderMover(new DirectoryRename(), options.AnalysisFolder, logs.Create("StemMove")),
            new FolderCheck(options.AnalysisFolder), stack.OutputDevicePreference,
            stack.WaveformStylePreference, stack.BackspinTimePreference, stack.BackspinDistancePreference, stack.LegacyShortlistPreference,
            stack.TrackListPreference, new SavedTrackListCodec(),
            stack.OutputEnumerator, native?.Audio?.CreateEngineFactory(options.AudioOutput, options.AudioTiming, timingReporter, options.AudioPriority,
                threadScheduling, realtimeKit, frameClock, appThread, bus)
                ?? new AudioEngineFactory(new CueOutputRouterFactory(options.AudioTiming, options.GainStaging, audioPromoter, callbackStamp), logs, mixRecorder,
                options.AudioOutput, timingReporter, stack.DeckFormat),
                [stack.FlacStrategy],
            stack.PipeWireRouter, masterCueOutput, stack.ToolStack.Check, appThread, bus,
            // The two environment overrides and the legacy default stem root, read here and nowhere else.
            Environment.GetEnvironmentVariable("SHOLTO_MUSIC_DIR"),
            Environment.GetEnvironmentVariable(ExternalToolOptionsFactory.CacheRootVariable),
            new ExternalToolOptionsFactory(new ExternalToolCatalog()).Linux().CacheRoot,
            logs);
        // The MCP screenshot tool's picture of the window. Not behind Features.Mcp: the AI assistant switch can let an assistant in later.
        if (assistantScreenshots)
            bus.Register<CaptureMainWindow, Task<WindowPicture?>>(new MainWindowCapture(
                () => (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow));
        var iconFactory = new AppIconFactory();
        var entities = new LiveEntities(bus, bus, bus, bus, frameClock, appThread, iconFactory, options.Tutorial, options.Guide, options.ModalBlur, logs,
            native?.Audio?.CallbackStamp ?? callbackStamp);
        return new AppStack(entities, entities, stack, options,
            coreFactory, lifecycleFactory, new LifecyclePromptsFactory(bus, bus, appThread, logs),
            new ThemeStackFactory(logs), new ControllerStackFactory(logs, new AlsaRawMidiOpener(logs)),
            new InputStackFactory(bus, bus, bus, bus, bus, new CommandHandlersFactory(appThread, bus, hintCounter, options.Glance, logs, options.BeatJump, mixRecording),
                new PerformanceFactory(logs, bus),
                new ControllerInputFactory(logs, options.Feature.Value.PhraseTransitions), new KeyboardInputFactory(options.Feature.Value.PhraseTransitions),
                new SetPlayerFactory(), logs),
            masterCueOutput, mixRecording, resourceMonitor, xrunMonitor, frameClock, appThread, bus, new TrayFactory(iconFactory, logs),
            assistantAccess, logs);
    }
}
