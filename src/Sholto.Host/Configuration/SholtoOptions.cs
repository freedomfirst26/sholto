using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Dropouts;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Output;
using Sholto.App.Audio.Recording;
using Sholto.App.Audio.Stems;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.Timing;
using Sholto.App.Audio.Scheduling;
using Sholto.App.Audio.TimeStretch;
using Sholto.App.Analysis.Pooling;
using Sholto.App.Analysis.Scheduling;
using Sholto.App.Glance;
using Sholto.App.Lifecycle.Folders;
using Sholto.App.Loading;
using Sholto.App.Decks;
using Sholto.App.Decks.Loops;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Browsing.Rekordbox;
using Sholto.App.SetLists;
using Sholto.App.VocalClash;
using Sholto.App.Transitions;
using Sholto.App.SystemResources;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.BeatTracking;
using Sholto.App.Analysis.Analyzers.Complement;
using Sholto.App.Analysis.Analyzers.Keys;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Analysis.Analyzers.Waveform;
using Sholto.Interface.Controller.Mappings;
using Sholto.Interface.Mcp;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.WaveformStyles;

using Sholto.Interface.MainUI.Controls.Guide;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Data.Logging;
using Sholto.App.ProblemReports;
using Sholto.Host.Logging;

namespace Sholto.Host.Configuration;

/// <summary>One place that holds the app's configured options objects, so every
/// composition root — the real <c>App</c> and <c>tools/Sholto.Interface.Bench</c>'s
/// composers — constructs the same defaults instead of each declaring its own
/// <c>new XOptions()</c>.
///
/// <para>Bench already references <c>Sholto.Interface.MainUI</c>, which already references
/// <c>Sholto.Interface.Controller.Mappings</c>, so all options types here are visible
/// from Bench today: no new project is needed to construct one there. The one
/// condition that would change that: if <c>Sholto.App.Audio</c> or <c>Sholto.Interface.Controller</c> ever needed to READ configured
/// values, they could not reference <c>Sholto.Interface.MainUI</c> without inverting the
/// onion. Not true today.</para></summary>
public sealed class SholtoOptions
{
    public IOptions<FeatureOptions> Feature { get; }
    public IOptions<ControllerMappingsOptions> Controllers { get; }
    public IOptions<ScratchOptions> Scratch { get; }
    public IOptions<MagnetismOptions> Magnetism { get; }

    /// <summary>Thresholds of the vocal-clash warning.</summary>
    public IOptions<VocalClashOptions> VocalClash { get; }

    /// <summary>How the green vocal bars are found and which are thrown out as bleed or noise.</summary>
    public IOptions<VocalRegionOptions> VocalRegion { get; }

    /// <summary>Timing of the phrase transition (SHIFT + PLAY).</summary>
    public IOptions<TransitionOptions> Transition { get; }
    public IOptions<GlanceOptions> Glance { get; }
    public IOptions<WaveformBandOptions> WaveformBands { get; }
    public IOptions<WaveformDetailOptions> WaveformDetail { get; }
    public IOptions<KeyAnalysisOptions> KeyAnalysis { get; }

    /// <summary>How the beat tempo and phase are fitted to a tracker's detected beats.</summary>
    public IOptions<BeatFitOptions> BeatFit { get; }

    /// <summary>The thresholds of the grid health verdict.</summary>
    public IOptions<GridHealthOptions> GridHealth { get; }
    public IOptions<RenderingOptions> Rendering { get; }
    public IOptions<LoadOptions> Load { get; }
    public IOptions<HotCueOptions> HotCue { get; }

    /// <summary>Manual LOOP IN / LOOP OUT: quantize, the shortest loop, the edge adjust step.</summary>
    public IOptions<ManualLoopOptions> ManualLoop { get; }

    /// <summary>Memory cues and saved loops: quantize, default colours, how close counts as "here".</summary>
    public IOptions<MemoryCueOptions> MemoryCue { get; }

    /// <summary>The rekordbox import: matching tolerances, the steady-tempo test, the write batch size.</summary>
    public IOptions<RekordboxImportOptions> RekordboxImport { get; }

    /// <summary>Set lists: limits, when a join needs a check, how a set plays (used only with Features.SetLists on).</summary>
    public IOptions<SetListOptions> SetList { get; }
    public IOptions<AutoGainOptions> AutoGain { get; }
    public IOptions<BeatJumpOptions> BeatJump { get; }
    public IOptions<GlanceViewOptions> GlanceView { get; }
    public IOptions<DeckViewOptions> DeckView { get; }
    public IOptions<WaveformStyleOptions> WaveformStyle { get; }
    public IOptions<StemSeparationOptions> StemSeparation { get; }

    /// <summary>The built-in beat tracker: model file, threads, concurrent runs.</summary>
    public IOptions<BeatTrackerOptions> BeatTracker { get; }
    public IOptions<LoopOptions> Loop { get; }
    public IOptions<AudioTimingOptions> AudioTiming { get; }

    /// <summary>Idle-priority analysis: threads, tool wrappers, pausing while a deck plays.</summary>
    public IOptions<BackgroundWorkOptions> BackgroundWork { get; }

    /// <summary>How the audio callback thread is promoted.</summary>
    public IOptions<AudioPriorityOptions> AudioPriority { get; }

    /// <summary>The output device's period and period count.</summary>
    public IOptions<AudioOutputOptions> AudioOutput { get; }

    /// <summary>The output's headroom and the master/headphone limiters.</summary>
    public IOptions<GainStagingOptions> GainStaging { get; }
    public IOptions<AnalysisFolderOptions> AnalysisFolder { get; }
    public IOptions<FoldersPanelOptions> FoldersPanel { get; }

    /// <summary>Slide timings of the deck hot-cue pane.</summary>
    public IOptions<CuePaneOptions> CuePane { get; }
    /// <summary>How long the main window's toast stays up.</summary>
    public IOptions<ToastOptions> Toast { get; }

    /// <summary>The frosted blur and light veil behind an open modal.</summary>
    public IOptions<ModalBlurOptions> ModalBlur { get; }

    /// <summary>How long a first click on a rated song's stars waits for the confirming second click.</summary>
    public IOptions<RatingClickOptions> RatingClick { get; }
    public IOptions<ComplementOptions> Complement { get; }
    public IOptions<MixRecordingOptions> MixRecording { get; }
    public IOptions<VarispeedOptions> Varispeed { get; }

    /// <summary>Key lock: the stretcher's grain and search, the speeds it stretches between, on by default.</summary>
    public IOptions<KeyLockOptions> KeyLock { get; }

    /// <summary>When a track's stems match it well enough to be subtracted from it.</summary>
    public IOptions<StemMixtureOptions> StemMixture { get; }
    public IOptions<ResourceOptions> Resources { get; }

    /// <summary>How audio dropouts are detected and merged.</summary>
    public IOptions<DropoutOptions> Dropouts { get; }

    /// <summary>How the top-bar dropout indicator and the waveform ticks behave.</summary>
    public IOptions<DropoutDisplayOptions> DropoutDisplay { get; }

    /// <summary>How the top-bar MCP activity robot lights and lingers.</summary>
    public IOptions<McpActivityOptions> McpActivity { get; }

    /// <summary>How the tour's amber ring pulses and fades.</summary>
    public IOptions<GuideOptions> Guide { get; }

    /// <summary>Whether the tour is offered at first start, and how long a done try step shows its check.</summary>
    public IOptions<TutorialOptions> Tutorial { get; }

    /// <summary>The sound of the reverb, flanger and filter sweep pad effects.</summary>
    public IOptions<PadEffectOptions> PadEffect { get; }
    public IOptions<TrimOptions> Trim { get; }
    public IOptions<EffectDriveOptions> EffectDrive { get; }
    public IOptions<LogFileOptions> LogFile { get; }

    /// <summary>How many logs a problem report holds, and how much of each.</summary>
    public IOptions<ProblemReportOptions> ProblemReport { get; }

    /// <summary>How many idle track-sized sample arrays are kept for the next load.</summary>
    public IOptions<BufferPoolOptions> BufferPool { get; }

    /// <summary>The MCP adapter: its socket, waits and limits (used only while the AI assistant switch is on).</summary>
    public IOptions<McpOptions> Mcp { get; }

    /// <summary>The app's configured options, at their defaults. Each composition
    /// root (Program, Bench's composers) builds one instance and hands it down. An
    /// environment override is reported through <paramref name="logs"/>.</summary>
    public SholtoOptions(ILogFactory logs, FeatureOptions features)
    {
        Feature = Options.Create(features);
        Controllers = Options.Create(new ControllerMappingsOptions());
        var environment = new EnvironmentOptionsFactory(Environment.GetEnvironmentVariable);
        // The one place the SHOLTO_SCRATCH_LOG and SHOLTO_AUDIO_TIMING environment switches are read.
        Scratch = Options.Create(environment.Scratch());
        Magnetism = Options.Create(new MagnetismOptions());
        VocalClash = Options.Create(new VocalClashOptions());
        VocalRegion = Options.Create(new VocalRegionOptions());
        Transition = Options.Create(new TransitionOptions());
        Glance = Options.Create(new GlanceOptions());
        WaveformBands = Options.Create(new WaveformBandOptions());
        WaveformDetail = Options.Create(new WaveformDetailOptions());
        KeyAnalysis = Options.Create(new KeyAnalysisOptions());
        BeatFit = Options.Create(new BeatFitOptions());
        GridHealth = Options.Create(new GridHealthOptions());
        Rendering = Options.Create(new RenderingOptions());
        Load = Options.Create(new LoadOptions());
        HotCue = Options.Create(new HotCueOptions());
        ManualLoop = Options.Create(new ManualLoopOptions());
        MemoryCue = Options.Create(new MemoryCueOptions());
        RekordboxImport = Options.Create(new RekordboxImportOptions());
        SetList = Options.Create(new SetListOptions());
        AutoGain = Options.Create(new AutoGainOptions());
        BeatJump = Options.Create(new BeatJumpOptions());
        // One tempo for "no analysed BPM": the platter's and the LOAD TO slot's agree.
        GlanceView = Options.Create(new GlanceViewOptions
        {
            FallbackBpm = Scratch.Value.FallbackBpm,
            KeyboardShortcutsEnabled = Glance.Value.KeyboardShortcutsEnabled,
        });
        DeckView = Options.Create(new DeckViewOptions());
        WaveformStyle = Options.Create(new WaveformStyleOptions());
        StemSeparation = Options.Create(new StemSeparationOptions());
        BeatTracker = Options.Create(new BeatTrackerOptions());
        // The one place the SHOLTO_LOOP_* environment overrides are read.
        var loop = new LoopOptionsFactory(Environment.GetEnvironmentVariable, logs).Create();
        // One shortest loop in seconds: halving a loop with no tempo stops where a moved loop edge does.
        loop.MinLengthSec = ManualLoop.Value.MinLengthSec;
        Loop = Options.Create(loop);
        AudioTiming = Options.Create(environment.AudioTiming());
        // The one place SHOLTO_BACKGROUND_PRIORITY, SHOLTO_AUDIO_PRIORITY and SHOLTO_AUDIO_PERIOD_MS are read.
        BackgroundWork = Options.Create(environment.BackgroundWork());
        AudioPriority = Options.Create(environment.AudioPriority());
        AudioOutput = Options.Create(environment.AudioOutput());
        GainStaging = Options.Create(new GainStagingOptions());
        AnalysisFolder = Options.Create(new AnalysisFolderOptions());
        FoldersPanel = Options.Create(new FoldersPanelOptions());
        CuePane = Options.Create(new CuePaneOptions());
        Toast = Options.Create(new ToastOptions());
        ModalBlur = Options.Create(new ModalBlurOptions());
        RatingClick = Options.Create(new RatingClickOptions());
        Complement = Options.Create(new ComplementOptions());
        MixRecording = Options.Create(new MixRecordingOptions());
        Varispeed = Options.Create(new VarispeedOptions());
        KeyLock = Options.Create(new KeyLockOptions());
        StemMixture = Options.Create(new StemMixtureOptions());
        Resources = Options.Create(new ResourceOptions());
        Dropouts = Options.Create(new DropoutOptions());
        DropoutDisplay = Options.Create(new DropoutDisplayOptions());
        McpActivity = Options.Create(new McpActivityOptions());
        Guide = Options.Create(new GuideOptions());
        Tutorial = Options.Create(new TutorialOptions());
        PadEffect = Options.Create(new PadEffectOptions());
        Trim = Options.Create(new TrimOptions());
        EffectDrive = Options.Create(new EffectDriveOptions());
        BufferPool = Options.Create(new BufferPoolOptions());
        LogFile = Options.Create(new LogFileOptions());
        ProblemReport = Options.Create(new ProblemReportOptions());
        // The one place SHOLTO_MCP_SOCKET is read (the bridge reads it for itself).
        Mcp = Options.Create(new McpOptionsFactory(Environment.GetEnvironmentVariable, Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)).Create());
    }
}
