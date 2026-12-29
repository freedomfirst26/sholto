using Sholto.App.Tests.SetLists;
using Sholto.Data.Timing;
using Sholto.App.Audio.Output;
using Sholto.App.Decks.MemoryCues;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Analysis.Stores;
using Sholto.App.SetLists;
using Sholto.App.Settings;
using Sholto.App.Tests.Library;
using Sholto.App.Tests.Loading;
using Sholto.App.Tests.TestDoubles;
using Sholto.Data.Appearance;
using Sholto.Data.Folders;
using Sholto.Data.Messaging;
using Sholto.Data.Output;
using Sholto.Data.PadEffects;
using Sholto.Data.Surface;
using Sholto.App.Decks;
using Sholto.App.Glance;
using Sholto.App.Browsing;
using Sholto.App.Lifecycle;
using Sholto.App.Lifecycle.Folders;
using Sholto.App.Performance;
using Sholto.App.Storage.Database;

namespace Sholto.App.Tests.Lifecycle;

/// <summary>The production <see cref="AppLifecycle"/> over a <see cref="LibrarySessionRig"/>'s library, a fake
/// database (with every port faked in memory, or unavailable), settings preferences over it, fake output
/// devices and a recording audio output. Every question the App asks is recorded on
/// <see cref="FoldersAsked"/> / <see cref="DeviceAsked"/>; a test answers by sending the command. The
/// app thread is one dedicated thread, as in the app.</summary>
internal sealed class AppLifecycleRig
{
    public static readonly Origin Origin = new(InterfaceIds.Bench, "test", "answer");

    private readonly SingleThreadAppThread _appThread;

    /// <summary>Run <paramref name="action"/> on the app thread and wait for it, then for the work it posted
    /// to the app thread to drain: domain state is only changed there, as in the app.</summary>
    public async Task OnAppThreadAsync(Action action)
    {
        await RunOnAppThreadAsync(action);
        await RunOnAppThreadAsync(() => { });
    }

    private Task RunOnAppThreadAsync(Action action)
    {
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _appThread.Post(() =>
        {
            try { action(); done.SetResult(); }
            catch (Exception e) { done.SetException(e); }
        });
        return done.Task;
    }

    public AppLifecycleRig(
        bool databaseAvailable = true,
        bool gated = false,
        string? musicDirOverride = null,
        string? analysisDirOverride = null,
        AudioDevice[]? devices = null,
        SystemCheck? systemCheck = null,
        bool rekordboxImport = true,
        bool setLists = true)
    {
        // A rig given a music override is not about the folders question, so the analysis folder is fixed too
        // (a temp folder) unless a test gives one: otherwise a fresh install would ask for it.
        analysisDirOverride ??= musicDirOverride is null ? null : Directory.CreateTempSubdirectory("sholto-analysis-").FullName;
        // One real thread for everything that touches the bus, as the UI thread is in the app.
        var appThread = new SingleThreadAppThread();
        _appThread = appThread;
        Library = new LibrarySessionRig(appThread);
        Tags = new FakeTagService(new Dictionary<Guid, IReadOnlyList<string>>());
        Stack = databaseAvailable
            ? new DatabaseStack(
                Tags, Library.Crates, new FakeHotCueStore(), new FakeCuePointStore(), Library.Catalog, Settings, Library.Multipliers,
                new FakeBasicAnalysisStore(new Dictionary<string, double>()), new NullKeyAnalysisStore(),
                new FakeGridAdjustmentStore(), new NullVocalRegionEditStore(), MemoryPoints, new FakeMarkerGridStore(), new FakeLibraryImportStore(),
                new EmptySetListStore(), new EmptyVocalDetectionStore())
            : null;
        Database = new FakeLibraryDatabase(Stack, gated);
        ThemePreference = new SettingPreference(Database, SettingsKeys.Theme);
        MusicDirPreference = new SettingPreference(Database, SettingsKeys.MusicDir);
        AnalysisDirPreference = new SettingPreference(Database, SettingsKeys.AnalysisDir);
        OutputDevicePreference = new SettingPreference(Database, SettingsKeys.OutputDevice);
        WaveformStylePreference = new SettingPreference(Database, SettingsKeys.WaveformStyle);
        BackspinTimePreference = new SettingPreference(Database, SettingsKeys.BackspinTimeSeconds);
        BackspinDistancePreference = new SettingPreference(Database, SettingsKeys.BackspinDistanceBeats);
        LegacyShortlistPreference = new SettingPreference(Database, SettingsKeys.GlanceShortlist);
        TrackListPreference = new SettingPreference(Database, SettingsKeys.TrackList);
        TrackList = new TrackList(Library.Library, appThread, Library.Bus, Logs.Create("TrackList"));
        Library.Bus.Subscribe(BackspinTimeAnnounced);
        Library.Bus.Subscribe(BackspinDistanceAnnounced);
        BackspinFeel = new BackspinFeel(Library.Bus);
        AutoGain = new DeckAutoGain(new DeckPair(Library.Deck1, Library.Deck2), new AutoGainLevel(Options.Create(new AutoGainOptions())),
            Library.Bus, new ManualFrameClock(), Options.Create(new AutoGainOptions()));
        AutoGain.Start();
        Magnalock = new MagnalockSwitch(Library.Bus, Options.Create(new MagnetismOptions()));
        Enumerator = new FakeAudioOutputEnumerator(devices ?? []);
        DeckMemory = new DeckMemory(new DeckPair(Library.Deck1, Library.Deck2),
            new DeckTrackSaves(new DeckPair(Library.Deck1, Library.Deck2), Library.Library, appThread, new MarkerWriteQueue(), Logs.Create("Memory")), appThread, Library.Bus,
            new BeatSnap(), new SavedLoopBeats(), Options.Create(new MemoryCueOptions()), Logs.Create("Memory"));
        var folderOptions = Options.Create(new AnalysisFolderOptions());
        Folders = new LibraryFolders(
            MusicDirPreference, AnalysisDirPreference, AnalysisFolder, new SemaphoreStemGate(),
            new StemFolderMover(new DirectoryRename(), folderOptions, Logs.Create("StemMove")), new FolderCheck(folderOptions),
            Library.Library, Database, appThread, Library.Bus, musicDirOverride, analysisDirOverride,
            Directory.CreateTempSubdirectory("sholto-legacy-").FullName, Logs.Create("Library"), Logs.Create("Folders"));
        Lifecycle = new AppLifecycle(
            Database, Library.Library, DeckMemory, new NullDeckHotCues(), new NullDeckCuePoint(), GridFollower, rekordboxImport ? RekordboxImport : null, setLists ? SetListStores : null,
            new SettingsRestorer(
                SavedChoice(ThemePreference, "Theme"), SavedChoice(WaveformStylePreference, "WaveformStyle"),
                SavedChoice(BackspinTimePreference, "BackspinTime"), SavedChoice(BackspinDistancePreference, "BackspinDistance"),
                BackspinFeel, Library.Bus),
            new KeyLockSettings(new DeckPair(Library.Deck1, Library.Deck2),
                [SavedSwitch(SettingsKeys.KeyLockDeckPrefix + "0", "KeyLock"), SavedSwitch(SettingsKeys.KeyLockDeckPrefix + "1", "KeyLock")]),
            new AutoGainSettings(AutoGain, SavedSwitch(SettingsKeys.AutoGain, "AutoGain")),
            new MagnalockSettings(Magnalock, SavedSwitch(SettingsKeys.Magnalock, "Magnalock")),
            new TrackListPersistence(
                Database, Library.Library, TrackListPreference, LegacyShortlistPreference, TrackList, Codec, appThread,
                Logs.Create("TrackList"), Logs.Create("Shortlist")),
            Folders,
            new OutputDeviceChooser(
                Enumerator, Audio, new FakeControllerSoundCard(ControllerCard), OutputDevicePreference, appThread, Library.Bus, Logs.Create("")),
            Audio, systemCheck ?? new SystemCheck([]), appThread, Library.Bus, Logs.Create(""));
        Library.Bus.Subscribe(FoldersAsked);
        Library.Bus.Subscribe(DeviceAsked);
        Library.Bus.Subscribe(ThemeFound);
        Library.Bus.Subscribe(WaveformStyleFound);
    }

    private PersistedSwitch SavedSwitch(string key, string logName) => new(SavedChoice(new SettingPreference(Database, key), logName));

    private PersistedChoice SavedChoice(ISettingPreference preference, string logName) => new(preference, _appThread, Logs.Create(logName));

    public const string ControllerCard = "DDJ-FLX4 Analog";

    public LibrarySessionRig Library { get; }
    /// <summary>Every line the lifecycle's parts wrote.</summary>
    public RecordingLogFactory Logs { get; } = new();
    public FakeTagService Tags { get; }
    public FakeMemoryPointStore MemoryPoints { get; } = new();
    public RecordingGridFollower GridFollower { get; } = new();
    public RecordingRekordboxImport RekordboxImport { get; } = new();
    public SetListStoreHolder SetListStores { get; } = new();
    public FakeSettingsStore Settings { get; } = new();
    public DatabaseStack? Stack { get; }
    public FakeLibraryDatabase Database { get; }
    public ISettingPreference ThemePreference { get; }
    public ISettingPreference MusicDirPreference { get; }
    public ISettingPreference AnalysisDirPreference { get; }
    public ISettingPreference OutputDevicePreference { get; }
    public ISettingPreference WaveformStylePreference { get; }
    public ISettingPreference BackspinTimePreference { get; }
    public ISettingPreference BackspinDistancePreference { get; }
    public ISettingPreference LegacyShortlistPreference { get; }
    public ISettingPreference TrackListPreference { get; }
    public TrackList TrackList { get; }
    public SavedTrackListCodec Codec { get; } = new();
    public BackspinFeel BackspinFeel { get; }
    public DeckAutoGain AutoGain { get; }
    public MagnalockSwitch Magnalock { get; }
    public FakeAudioOutputEnumerator Enumerator { get; }
    public RecordingAudioOutput Audio { get; } = new();
    public DeckMemory DeckMemory { get; }
    public AnalysisFolder AnalysisFolder { get; } = new();
    public LibraryFolders Folders { get; }
    public AppLifecycle Lifecycle { get; }

    public RecordingHandler<FoldersNeeded> FoldersAsked { get; } = new();
    public RecordingHandler<OutputDeviceNeeded> DeviceAsked { get; } = new();
    public RecordingHandler<SavedThemeFound> ThemeFound { get; } = new();
    public RecordingHandler<SavedWaveformStyleFound> WaveformStyleFound { get; } = new();
    public RecordingHandler<BackspinTimeChanged> BackspinTimeAnnounced { get; } = new();
    public RecordingHandler<BackspinDistanceChanged> BackspinDistanceAnnounced { get; } = new();
}
