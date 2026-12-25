using System.Globalization;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.PipeWire;
using Sholto.App.Decks;
using Sholto.App.ExternalTools.Checks;
using Sholto.App.Lifecycle.Folders;
using Sholto.App.Mixer;
using Sholto.App.Settings;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using SoundFlow.Structs;

namespace Sholto.App.Lifecycle;

/// <summary>Holds the leaves the lifecycle shares and builds one <see cref="AppLifecycle"/> (and the
/// <see cref="AudioOutput"/> behind it) per call.</summary>
/// <remarks><c>musicOverride</c> and <c>analysisOverride</c> are the <c>SHOLTO_MUSIC_DIR</c> and
/// <c>SHOLTO_CACHE_ROOT</c> environment variables, read once by the composition root.
/// <c>legacyAnalysisRoot</c> is where stems lived before the analysis folder could be chosen.
/// The <see cref="LibraryFolders"/> is built here because it needs the session in the <see cref="CoreStack"/>.</remarks>
public sealed class AppLifecycleFactory(
    ILibraryDatabase database,
    ISettingPreference themePreference,
    ISettingPreference musicDirPreference,
    ISettingPreference analysisDirPreference,
    IAnalysisFolder analysisFolder,
    IStemGate stemGate,
    IStemFolderMover stemMover,
    IFolderCheck folderCheck,
    ISettingPreference outputDevicePreference,
    ISettingPreference waveformStylePreference,
    ISettingPreference backspinTimePreference,
    ISettingPreference backspinDistancePreference,
    ISettingPreference legacyShortlistPreference,
    ISettingPreference trackListPreference,
    ISavedTrackListCodec trackListCodec,
    IAudioOutputEnumerator outputEnumerator,
    IAudioEngineFactory audioEngineFactory,
    IReadOnlyList<INeedsAudioEngine> engineDependents,
    IPipeWireRouter pipeWireRouter,
    AudioFormat deckFormat,
    IMasterCueEngineSink masterCue,
    SystemCheck systemCheck,
    IAppThread appThread,
    IEventPublisher publisher,
    string? musicOverride,
    string? analysisOverride,
    string legacyAnalysisRoot,
    ILogFactory logs) : IAppLifecycleFactory
{
    private readonly ILibraryDatabase _database = database;
    private readonly ILogFactory _logs = logs;
    private readonly ISettingPreference _themePreference = themePreference;
    private readonly ISettingPreference _musicDirPreference = musicDirPreference;
    private readonly ISettingPreference _analysisDirPreference = analysisDirPreference;
    private readonly IAnalysisFolder _analysisFolder = analysisFolder;
    private readonly IStemGate _stemGate = stemGate;
    private readonly IStemFolderMover _stemMover = stemMover;
    private readonly IFolderCheck _folderCheck = folderCheck;
    private readonly ISettingPreference _outputDevicePreference = outputDevicePreference;
    private readonly ISettingPreference _waveformStylePreference = waveformStylePreference;
    private readonly ISettingPreference _backspinTimePreference = backspinTimePreference;
    private readonly ISettingPreference _backspinDistancePreference = backspinDistancePreference;
    private readonly ISettingPreference _legacyShortlistPreference = legacyShortlistPreference;
    private readonly ISettingPreference _trackListPreference = trackListPreference;
    private readonly ISavedTrackListCodec _trackListCodec = trackListCodec;
    private readonly IAudioOutputEnumerator _outputEnumerator = outputEnumerator;
    private readonly IAudioEngineFactory _audioEngineFactory = audioEngineFactory;
    private readonly IReadOnlyList<INeedsAudioEngine> _engineDependents = engineDependents;
    private readonly IPipeWireRouter _pipeWireRouter = pipeWireRouter;
    private readonly AudioFormat _deckFormat = deckFormat;
    private readonly IMasterCueEngineSink _masterCue = masterCue;
    private readonly SystemCheck _systemCheck = systemCheck;
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly string? _musicOverride = musicOverride;
    private readonly string? _analysisOverride = analysisOverride;
    private readonly string _legacyAnalysisRoot = legacyAnalysisRoot;

    public IAppLifecycle Create(CoreStack core, IControllerSoundCard controllerSoundCard)
    {
        var audio = new AudioOutput(
            _audioEngineFactory, _engineDependents, _pipeWireRouter, controllerSoundCard, _deckFormat,
            core.Decks, _masterCue, _logs.Create(""), _logs.Create("Audio"));
        var trackListPersistence = new TrackListPersistence(
            _database, core.Library, _trackListPreference, _legacyShortlistPreference, core.TrackList, _trackListCodec, _appThread,
            _logs.Create("TrackList"), _logs.Create("Shortlist"));
        return new AppLifecycle(
            _database, core.Library, core.Memory, core.HotCues, core.CuePoint, core.GridFollower, core.RekordboxImport, core.SetLists?.Stores,
            new SettingsRestorer(
                SavedChoice(_themePreference, "Theme"), SavedChoice(_waveformStylePreference, "WaveformStyle"),
                SavedChoice(_backspinTimePreference, "BackspinTime"), SavedChoice(_backspinDistancePreference, "BackspinDistance"),
                core.BackspinFeel, _publisher),
            new KeyLockSettings(core.Decks, [.. Enumerable.Range(0, IDecks.Count).Select(KeyLockSwitch)]),
            new AutoGainSettings(core.AutoGain, SavedSwitch(SettingsKeys.AutoGain, "AutoGain")),
            new MagnalockSettings(core.Magnalock, SavedSwitch(SettingsKeys.Magnalock, "Magnalock")),
            trackListPersistence,
            new LibraryFolders(
                _musicDirPreference, _analysisDirPreference, _analysisFolder, _stemGate, _stemMover, _folderCheck,
                core.Library, _database, _appThread, _publisher, _musicOverride, _analysisOverride, _legacyAnalysisRoot,
                _logs.Create("Library"), _logs.Create("Folders")),
            new OutputDeviceChooser(_outputEnumerator, audio, controllerSoundCard, _outputDevicePreference, _appThread, _publisher, _logs.Create("")),
            audio, _systemCheck, _appThread, _publisher, _logs.Create("Lifecycle"));
    }

    private IPersistedSwitch KeyLockSwitch(int deck) =>
        SavedSwitch(SettingsKeys.KeyLockDeckPrefix + deck.ToString(CultureInfo.InvariantCulture), "KeyLock");

    private IPersistedSwitch SavedSwitch(string key, string logName) =>
        new PersistedSwitch(SavedChoice(new SettingPreference(_database, key), logName));

    private IPersistedChoice SavedChoice(ISettingPreference preference, string logName) =>
        new PersistedChoice(preference, _appThread, _logs.Create(logName));
}
