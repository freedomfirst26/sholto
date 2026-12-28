using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Analyzers.Beats;
using Microsoft.Extensions.Options;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Decoding;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.PipeWire;
using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.Data.Logging;
using Sholto.Data.Timing;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Analysis.Stages;
using Sholto.App.Analysis.Stems;
using Sholto.Interface.MainUI.Models;
using Sholto.App.Audio.TimeStretch;
using Sholto.App.Dsp;
using Sholto.App.Library;
using Sholto.App.Settings;
using Sholto.App.Storage;
using Sholto.App.Lifecycle;
using Sholto.Host.Platform;
using Sholto.Host.Stacks;

namespace Sholto.Host;

/// <summary>Builds the <see cref="SholtoStack"/>: every plain-.NET leaf, in the same
/// order App used to build them inline. Called once, from
/// <c>Program.BuildAvaloniaApp</c> (or the designer-only <c>App()</c> constructor),
/// before any Avalonia type exists.
///
/// <para>The sub-factories and the storage are handed in by the composition roots
/// (<c>Program.BuildAvaloniaApp</c> and the designer-only <c>App()</c>), which build
/// one <c>KeyFactory</c> and share it between the analysis stack factory and the
/// storage's database factory.</para></summary>
public sealed class SholtoStackFactory(
    IExternalToolStackFactory toolStackFactory,
    IAnalysisStackFactory analysisStackFactory,
    IBeatAnalyzer beatAnalyzer,
    ISholtoStorage storage,
    IAppThread appThread,
    IOptions<LoopOptions> loopOptions,
    IOptions<VarispeedOptions> varispeedOptions,
    IOptions<KeyLockOptions> keyLockOptions,
    IOptions<StemMixtureOptions> stemMixtureOptions,
    IOptions<PadEffectOptions> padEffectOptions,
    IOptions<TrimOptions> trimOptions,
    IOptions<EffectDriveOptions> effectDriveOptions,
    IBackgroundWork background,
    IBatchRunContext batchContext,
    IBackgroundCommandFactory backgroundCommands,
    ILogFactory logs,
    IBufferPool<float> samplePool,
    bool setLists,
    IDeckPlaybackFactory? nativeDecks = null) : ISholtoStackFactory
{
    private readonly bool _setLists = setLists;
    // The native engine's decks when it is the one chosen and usable; otherwise the C# engine's are built here.
    private readonly IDeckPlaybackFactory? _nativeDecks = nativeDecks;
    // Track and stem decodes reuse these arrays (shared with the track loader), so loads stop feeding the GC.
    private readonly IBufferPool<float> _samplePool = samplePool;
    private readonly IBackgroundWork _background = background;
    private readonly IBatchRunContext _batchContext = batchContext;
    private readonly IBackgroundCommandFactory _backgroundCommands = backgroundCommands;
    private readonly IExternalToolStackFactory _toolStackFactory = toolStackFactory;
    private readonly IAnalysisStackFactory _analysisStackFactory = analysisStackFactory;
    private readonly IBeatAnalyzer _beatAnalyzer = beatAnalyzer;
    private readonly ISholtoStorage _storage = storage;
    private readonly IAppThread _appThread = appThread;
    private readonly IOptions<LoopOptions> _loopOptions = loopOptions;
    private readonly IOptions<VarispeedOptions> _varispeedOptions = varispeedOptions;
    private readonly IOptions<KeyLockOptions> _keyLockOptions = keyLockOptions;
    private readonly IOptions<StemMixtureOptions> _stemMixtureOptions = stemMixtureOptions;
    private readonly IOptions<PadEffectOptions> _padEffectOptions = padEffectOptions;
    private readonly IOptions<TrimOptions> _trimOptions = trimOptions;
    private readonly IOptions<EffectDriveOptions> _effectDriveOptions = effectDriveOptions;
    private readonly ILogFactory _logs = logs;
    private readonly ILog _log = logs.Create("Tools");

    public SholtoStack Build()
    {
        // Composition root for the arm's-length external tools (stem worker,
        // ffmpeg) — see ExternalToolStack for what's inside and why.
        var toolStack = _toolStackFactory.Build();

        // Names and logs the boot-time tool probe that ToolSet's constructor
        // already ran (see ExternalToolStack.Check) — previously discarded, which
        // is why a missing beat tracker/stem worker/ffmpeg install was invisible at startup.
        _log.Info($"system check: {toolStack.Check.Summary}");
        if (toolStack.Check.AnyRequiredMissing)
        {
            _log.Warn(
                "beat detection unavailable — no BPM, beatgrid, waveform or key for any track. " +
                "The beat model file is missing; it is downloaded on first use, or fetch it with `just beat-model`.");
        }

        // Composition root for audio decoding: the strategy list is built once
        // here rather than hardcoded inside AudioFileDecoder, so this is the only
        // place that needs to know the decoder lineup. FlacDecodeStrategy is kept
        // out separately so StartAudioAsync can hand it the SoundFlow engine once
        // AudioEngine creates it — see AttachEngine there.
        var naudioDecoding = new NAudioDecoding();
        // The one deck format (48 kHz stereo F32): FLAC decodes straight to it, and
        // AudioEngine attaches every deck with it — carried on the stack for both.
        var deckFormat = new SoundFlowDeckFormat();
        var flacStrategy = new FlacDecodeStrategy(deckFormat.Value);
        var ffmpegStrategy = new FfmpegDecodeStrategy(toolStack.FfmpegPath, _backgroundCommands, _batchContext);
        // ffmpeg first for MP3, WAV/AIFF and FLAC (stems included), in-process decoders as
        // fallbacks; see AudioDecoderFactory for the lineup and why.
        var decoder = new AudioDecoderFactory().Create(ffmpegStrategy, flacStrategy, naudioDecoding);

        // Stems: the raw step (runs stem worker unconditionally) and the cache
        // (pure filesystem query, same StemWorkspaceFor) are separate
        // components on the stack — see ExternalToolStack/ToolStemAnalysisStep/
        // StemFilePresence. Deck gets the CACHING decorator (cache hit -> instant,
        // miss -> real run) since it's on the "double-click to load" path where a
        // hit should cost nothing; MainViewModel gets the bare cache for
        // HydrateStemStateAsync, which must NEVER trigger analysis for the
        // hundreds of rows it checks at startup.
        var stemStep = toolStack.Stems;
        var beats = _beatAnalyzer;

        // The library database object is built first so the analysis stack can defer its
        // persistent stores on LibraryDatabase.Opened. IDeckFactory needs real (never-null)
        // provider and key/grid ports up front, but the DB opens later (the window paints
        // before InitializeServices opens it); the deferred stores await it and then forward.
        var libraryDatabase = new LibraryDatabase(_storage, _logs);
        var analysisStack = _analysisStackFactory.Build(beats, libraryDatabase);

        // One slot for every stem worker run: the deck stage below and the re-analysis separator share it.
        var stemGate = new SemaphoreStemGate();
        IStemStage stemAnalysisStage = new StemAnalysisStage(stemStep, new StemDecoder(decoder, _background, _samplePool, new StemManifestFile()), analysisStack.Peaks, analysisStack.VocalRegions, analysisStack.Reporter,
            toolStack.StemDevice, stemGate);
        // Set lists plan joins around the vocals of songs that are on no deck, so with them on the found bars are kept.
        if (_setLists) stemAnalysisStage = new VocalSavingStemStage(stemAnalysisStage, analysisStack.VocalDetections, _logs.Create("Vocals"));

        var deckFactory = new DeckFactory(
            decoder, stemAnalysisStage, analysisStack.Reporter,
            analysisStack.Provider,
            analysisStack.KeyStore,
            analysisStack.VocalRegionEdits,
            analysisStack.GridStore,
            analysisStack.KeyAnalyzer,
            analysisStack.BeatgridFactory,
            // The ordered post-mix effect chain is decided here at the
            // composition root, not inside Deck/DeckFactory. See DeckEffectFactory.
            _nativeDecks ?? new SoundFlowDeckPlaybackFactory(
                new DeckEffectFactory(new TempoMath(), _trimOptions, _effectDriveOptions, _padEffectOptions).DeckChain,
                // One Key lock stretcher factory: every provider either deck loads gets its own stretcher from it.
                new PlaybackProviderFactory(_loopOptions, _varispeedOptions,
                    new KeyLockStretcherFactory(_keyLockOptions), _keyLockOptions),
                decoder, _logs),
            _appThread,
            _loopOptions,
            _keyLockOptions,
            _stemMixtureOptions,
            _logs);

        // Pass 1 chunk 7: the rest of the world-touching statics, composed once
        // here rather than reached through a static type name from wherever
        // they're needed.
        return new SholtoStack(
            toolStack,
            flacStrategy,
            decoder,
            new MiniAudioOutputEnumerator(),
            new PipeWireRouter(new PipeWireOwnPorts(), Environment.ProcessId, OperatingSystem.IsLinux(), new LibcProcessEnvironment(OperatingSystem.IsLinux()), _logs),
            libraryDatabase,
            new TrackScanner(new FileRatingScale()),
            analysisStack,
            deckFactory,
            deckFormat,
            new TagRecency(),
            new EqualPowerCrossfade(),
            new LibrarySearch(),
            new ProcessStats(),
            new SettingPreference(libraryDatabase, SettingsKeys.Theme),
            new SettingPreference(libraryDatabase, SettingsKeys.MusicDir),
            new SettingPreference(libraryDatabase, SettingsKeys.AnalysisDir),
            new SettingPreference(libraryDatabase, SettingsKeys.OutputDevice),
            new SettingPreference(libraryDatabase, SettingsKeys.WaveformStyle),
            new SettingPreference(libraryDatabase, SettingsKeys.BackspinTimeSeconds),
            new SettingPreference(libraryDatabase, SettingsKeys.BackspinDistanceBeats),
            new SettingPreference(libraryDatabase, SettingsKeys.GlanceShortlist),
            new SettingPreference(libraryDatabase, SettingsKeys.TrackList),
            stemGate);
    }
}
