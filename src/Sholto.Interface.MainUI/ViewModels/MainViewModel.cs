using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Sholto.Data.Analysis;
using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Folders;
using Sholto.Data.Health;
using Sholto.Data.Library;
using Sholto.Data.Loading;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Output;
using Sholto.Data.RekordboxImport;
using Sholto.Data.Surface;
using Sholto.Data.Tracklist;
using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.Controls.Modal;
using Sholto.Interface.MainUI.PhraseTransitions;
using Sholto.Interface.MainUI.SetLists;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.ViewModels.Glance;
using Sholto.Interface.MainUI.ViewModels.ProblemReports;
using Sholto.Interface.MainUI.ViewModels.RekordboxImport;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>The main window's view model: overlays, the Track List strip, the load target
/// choice, the faceplate mount, the theme, the toast and the system report. It talks to the App only
/// through the bus: it subscribes to the library, mixer, controller and toast-worthy events, caches what it
/// shows, and sends commands for every action. Events arrive on the app thread (the UI thread), so the
/// handlers update directly.</summary>
public sealed class MainViewModel :
    INotifyPropertyChanged,
    IEventHandler<SelectionChanged>,
    IEventHandler<LibraryUnreachableChanged>,
    IEventHandler<HarmonyReferenceChanged>,
    IEventHandler<LibraryDatabaseAttached>,
    IEventHandler<CrossfaderChanged>,
    IEventHandler<MagnetLinkChanged>,
    IEventHandler<MagnalockChanged>,
    IEventHandler<DeviceConnectionChanged>,
    IEventHandler<MarkerAdded>,
    IEventHandler<TrackAddedToCrate>,
    IEventHandler<TrackListSavedAsCrate>,
    IEventHandler<TrackLoadFailed>,
    IEventHandler<DeckNotReady>,
    IEventHandler<SystemCheckReported>,
    IEventHandler<AudioEngineNotice>,
    IEventHandler<TrackListAnalysisProgressChanged>,
    IEventHandler<AutoGainChanged>
{
    private MagnetLink _magnetLink;
    private bool _magnalockOn = true;

    public event PropertyChangedEventHandler? PropertyChanged;

    private readonly LibraryRowsViewModel _rows;

    /// <summary>The visible library rows; the library list and the search overlay bind to it.</summary>
    public ObservableCollection<TrackRow> Tracks => _rows.Items;

    /// <summary>The Track List strip above the library list, and its reorder drag.</summary>
    public TrackListViewModel TrackList { get; }

    /// <summary>The Glance search overlay (Space).</summary>
    public GlanceViewModel Glance { get; }

    /// <summary>The search table's column widths, kept between runs; null when nothing keeps them (the view then uses defaults).</summary>
    public ISearchColumnWidths? SearchColumns { get; init; }

    /// <summary>The two slide-out cue panels, each level with its deck; null when the window is built without them.</summary>
    public (CuePane.CuePaneViewModel Deck1, CuePane.CuePaneViewModel Deck2)? CuePanes { get; init; }

    public CuePane.CuePaneViewModel? CuePane1 => CuePanes?.Deck1;
    public CuePane.CuePaneViewModel? CuePane2 => CuePanes?.Deck2;

    /// <summary>The replace-a-playing-deck warning, the undo toast and the undo confirmation.</summary>
    public LoadFeedbackViewModel LoadFeedback { get; }

    /// <summary>The overlay is open. Setting it opens or closes <see cref="Glance"/>.</summary>
    public bool IsSearchOpen
    {
        get => Glance.IsOpen;
        set
        {
            if (value) Glance.Open();
            else Glance.Close();
        }
    }

    /// <summary>The load warning on the main window: shown only while the overlay is closed, since the
    /// overlay carries its own copy.</summary>
    public bool ShowLoadWarning => LoadFeedback.HasWarning && !Glance.IsOpen;

    /// <summary>The load warning lies across the deck it is about.</summary>
    public bool ShowLoadWarningOnDeck1 => ShowLoadWarning && LoadFeedback.WarningDeck == 0;

    /// <summary>See <see cref="ShowLoadWarningOnDeck1"/>.</summary>
    public bool ShowLoadWarningOnDeck2 => ShowLoadWarning && LoadFeedback.WarningDeck == 1;

    private void NotifyLoadWarning()
    {
        Notify(nameof(ShowLoadWarning));
        Notify(nameof(ShowLoadWarningOnDeck1));
        Notify(nameof(ShowLoadWarningOnDeck2));
    }

    /// <summary>Load the currently-selected library row into the given deck. Used by Enter in the search
    /// overlay AND by the 1 / 2 hotkeys / FLX-4 LOAD buttons (which send the same command): the headless
    /// track loader does the work.</summary>
    public void LoadSelectedToDeck(int deckIndex) =>
        _sender.Send(new LoadSelectedIntoDeck(deckIndex, new Origin(InterfaceIds.MainUI, "search", "load", deckIndex)));

    public TagEditorViewModel? TagEditor => _trackActions.TagEditor;
    public bool IsTagEditorOpen => _trackActions.IsTagEditorOpen;

    /// <summary>The database is up (the App announces it): the track actions build the tag editor and crate picker.</summary>
    void IEventHandler<LibraryDatabaseAttached>.Handle(in LibraryDatabaseAttached e) => _trackActions.AttachLibrary(e.Available);

    public Task OpenTagEditorAsync(TrackRow row) => _trackActions.OpenTagEditorAsync(row);

    // ---- Enter-mode: the track action menu + crate picker ----------------------

    public TrackActionsViewModel TrackActions => _trackActions.TrackActions;
    public Naming.NewNameEntryViewModel NewName => _trackActions.NewName;
    public OutputPickerViewModel OutputPicker { get; }

    /// <summary>Whether the output picker is showing (a pass-through to <see cref="OutputPicker"/>).</summary>
    public bool IsOutputPickerOpen => OutputPicker.IsOpen;
    public CratePickerViewModel? CratePicker => _trackActions.CratePicker;
    public bool IsTrackActionsOpen => _trackActions.IsTrackActionsOpen;

    /// <summary>Whether the crate picker is showing (a pass-through to <see cref="CratePicker"/>).</summary>
    public bool IsCratePickerOpen => _trackActions.IsCratePickerOpen;

    // ---- Controller guide (Faceplate) -------------------------------------------

    /// <summary>The controller guide's own state; null until <see cref="AttachFaceplate"/> runs.</summary>
    public Sholto.Interface.Faceplate.ViewModels.FaceplateViewModel? Faceplate => _faceplate.Faceplate;

    /// <summary>Hand in the guide's own view model once the overlay hosting it exists.</summary>
    public void AttachFaceplate(Sholto.Interface.Faceplate.ViewModels.FaceplateViewModel faceplate) =>
        _faceplate.AttachFaceplate(faceplate);

    /// <summary>When the controller guide is open, collapsing into its top-bar icon, hinting or idle.</summary>
    public ICollapseToIconSequence FaceplateDock => _faceplate.FaceplateDock;

    /// <summary>Where the controller guide is shown.</summary>
    public Sholto.Interface.Faceplate.FaceplateMount Mount
    {
        get => _faceplate.Mount;
        set => _faceplate.Mount = value;
    }

    /// <summary>Whether the controller guide overlay is showing; a bool view over <see cref="Mount"/>.</summary>
    public bool IsFaceplateOpen
    {
        get => _faceplate.IsFaceplateOpen;
        set => _faceplate.IsFaceplateOpen = value;
    }

    /// <summary>False while the controller in use has no picture in the guide.</summary>
    public bool IsGuideAvailable => _faceplate.IsGuideAvailable;

    /// <summary>The guide button's hover text.</summary>
    public string GuideTooltip => IsGuideAvailable ? "Controller guide" : $"No picture of the {_controllerName} yet";

    /// <summary>Brief confirmation text (e.g. "Added to Warmup Set"); null = hidden.</summary>
    public string? Toast => _toast.Toast;
    public bool HasToast => _toast.HasToast;

    /// <summary>What clicking the toast does (e.g. "Click to open the folder"); null when a click does nothing.</summary>
    public string? ToastAction => _toast.ToastAction;
    public bool HasToastAction => _toast.HasToastAction;

    /// <summary>The toast was clicked: it hides and runs its action, if it has one.</summary>
    public void ClickToast() => _toast.Click();

    private void WireOutputPicker() =>
        OutputPicker.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(IModal.IsOpen)) Notify(nameof(IsOutputPickerOpen));
        };

    /// <summary>Enter on a library row opens the action menu for it.</summary>
    public void OpenTrackActions(TrackRow row, bool fromSearch = false) => _trackActions.OpenTrackActions(row, fromSearch);

    public Task OpenCratePickerAsync(TrackRow row) => _trackActions.OpenCratePickerAsync(row);

    /// <summary>MEMORY saved a point on a deck (M key; Shift = Deck 2): confirm it with a toast, naming a saved loop or a memory cue.</summary>
    void IEventHandler<MarkerAdded>.Handle(in MarkerAdded e) =>
        _toast.Show($"{(e.IsLoop ? "Saved loop" : "Memory cue")} · Deck {e.Deck + 1} · {TimeSpan.FromSeconds(e.Seconds):m\\:ss}");

    /// <summary>A track went into a crate (from the crate picker): confirm it with a toast.</summary>
    void IEventHandler<TrackAddedToCrate>.Handle(in TrackAddedToCrate e) => _toast.Show($"Added to {e.CrateName}");

    /// <summary>The Track List was copied into a crate: confirm it with a toast.</summary>
    void IEventHandler<TrackListSavedAsCrate>.Handle(in TrackListSavedAsCrate e) =>
        _toast.Show($"Saved {e.Count} {(e.Count == 1 ? "song" : "songs")} to crate {e.CrateName}");

    /// <summary>A track could not be loaded: the deck stays usable; say so.</summary>
    void IEventHandler<TrackLoadFailed>.Handle(in TrackLoadFailed e) =>
        _toast.Show($"Couldn't load {e.Title} · Deck {e.Deck + 1}");

    /// <summary>A press the deck was not ready for: say what is missing, once while it shows (a turned knob asks many times).</summary>
    void IEventHandler<DeckNotReady>.Handle(in DeckNotReady e)
    {
        var text = e.Reason switch
        {
            DeckNotReadyReason.Empty => $"Deck {e.Deck + 1} is empty",
            DeckNotReadyReason.LoadFailed => $"Deck {e.Deck + 1} has no song: it couldn't be loaded",
            DeckNotReadyReason.NoStems => $"Deck {e.Deck + 1} has no stems yet: loops need them",
            _ => $"Deck {e.Deck + 1} is still loading",
        };
        if (_toast.Toast != text) _toast.Show(text);
    }

    /// <summary>Something about the sound engine: say it, and offer the Settings panel, which keeps it.</summary>
    void IEventHandler<AudioEngineNotice>.Handle(in AudioEngineNotice e) =>
        _toast.Show(e.Message, "Open Settings", OpenSettings);

    /// <summary>The top bar's record button and elapsed time.</summary>
    public MixRecordingViewModel MixRecording { get; }

    /// <summary>The top bar's resources dot (CPU and memory headroom).</summary>
    public ResourcesViewModel ResourceHealth { get; }

    /// <summary>The top bar's dropout indicator (the audio tore).</summary>
    public DropoutViewModel Dropouts { get; }

    /// <summary>The top bar's MCP activity robot (an AI assistant is calling Sholto).</summary>
    public McpActivityViewModel? McpActivity { get; init; }


    private bool _isAutoGainOn;
    /// <summary>Auto gain, as the App last said (Settings ▸ Auto gain). Setting it asks the App; the App's answer is what
    /// the menu then shows.</summary>
    public bool IsAutoGainOn
    {
        get => _isAutoGainOn;
        set
        {
            if (_isAutoGainOn == value) return;
            _sender.Send(new SetAutoGain(value, new Origin(InterfaceIds.MainUI, "menu", "auto-gain")));
        }
    }

    void IEventHandler<AutoGainChanged>.Handle(in AutoGainChanged e)
    {
        if (_isAutoGainOn == e.On) return;
        _isAutoGainOn = e.On;
        Notify(nameof(IsAutoGainOn));
    }

    private IAutoGainChipStore? _chipStore;
    private bool _showAutoGainOnDecks;
    /// <summary>Where the "Show auto gain on the decks" choice is kept; setting it loads the saved choice onto the decks.</summary>
    public IAutoGainChipStore? AutoGainChipStore
    {
        get => _chipStore;
        init
        {
            _chipStore = value;
            if (value is null) return;
            _showAutoGainOnDecks = value.Load();
            Deck1.ShowAutoGainChip = Deck2.ShowAutoGainChip = _showAutoGainOnDecks;
        }
    }

    /// <summary>Settings ▸ Show auto gain on the decks: whether each deck draws its auto gain chip (presentation only;
    /// auto gain itself is unaffected, and the deck's hover text always names the gain).</summary>
    public bool ShowAutoGainOnDecks
    {
        get => _showAutoGainOnDecks;
        set
        {
            if (_showAutoGainOnDecks == value) return;
            _showAutoGainOnDecks = value;
            Deck1.ShowAutoGainChip = Deck2.ShowAutoGainChip = value;
            _chipStore?.Save(value);
            Notify();
        }
    }

    /// <summary>The Track List analysis moved on: its progress as a toast while it runs, a summary at the end.</summary>
    void IEventHandler<TrackListAnalysisProgressChanged>.Handle(in TrackListAnalysisProgressChanged e) =>
        _toast.Show(e.Running ? $"Analysing Track List {e.Done + e.Failed} of {e.Total}" : TrackListAnalysisSummary(e));

    private string TrackListAnalysisSummary(in TrackListAnalysisProgressChanged e)
    {
        if (e.Total == 0) return "Track List analysis: nothing to analyse";
        var failed = e.Failed > 0 ? $" · {e.Failed} failed" : "";
        var verb = e.Done + e.Failed < e.Total ? "stopped" : "finished";
        return $"Track List analysis {verb} · {e.Done} of {e.Total} analysed{failed}";
    }

    public DeckViewModel Deck1 { get; }
    public DeckViewModel Deck2 { get; }

    private string? _debugStats;
    /// <summary>Top-bar CPU/RAM readout when SHOLTO_DEBUG_STATS=1. Null otherwise — the
    /// bound TextBlock auto-hides via its IsVisible binding on string-empty.</summary>
    public string? DebugStats
    {
        get => _debugStats;
        set { _debugStats = value; Notify(); Notify(nameof(DebugStatsVisible)); }
    }
    public bool DebugStatsVisible => !string.IsNullOrEmpty(_debugStats);

    /// <summary>The saved music folder that could not be reached (the App's
    /// <see cref="LibraryUnreachableChanged"/>), for the unreachable-banner bindings.</summary>
    private string? _libraryUnreachablePath;
    public string? LibraryUnreachablePath => _libraryUnreachablePath;
    /// <summary>The Track List holds no songs AND the main list has no rows to show: the empty state replaces
    /// the list. Rows with an empty Track List (before the first restore) never show it, so the screen is never
    /// half empty and half full.</summary>
    public bool ShowTrackListEmpty => TrackList.IsEmpty && Tracks.Count == 0;

    private readonly SetListViewModel? _setLists;

    /// <summary>The set lists; null while <c>Features.SetLists</c> is off, and then nothing of them is on screen.</summary>
    public SetListViewModel? SetLists
    {
        get => _setLists;
        init
        {
            _setLists = value;
            if (value is null) return;
            value.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName != nameof(SetListViewModel.IsShown)) return;
                Notify(nameof(ShowSetList));
                Notify(nameof(ShowTrackListRows));
            };
            value.Notice += text => _toast.Show(text);
            value.EditJoinRequested += join => TransitionEditor.OpenJoin(new JoinEdit(join.SongsText, join.Settings, join.Window.LengthBars, join.Choose));
        }
    }

    public bool HasSetLists => SetLists is not null;

    /// <summary>The list area shows a set, not the Track List.</summary>
    public bool ShowSetList => SetLists is { IsShown: true };

    /// <summary>The Track List with its strip, column headers and watermark: it is not empty and no set covers it.</summary>
    public bool ShowTrackListRows => !ShowTrackListEmpty && !ShowSetList;

    public bool LibraryUnreachableVisible => !string.IsNullOrEmpty(_libraryUnreachablePath);

    void IEventHandler<LibraryUnreachableChanged>.Handle(in LibraryUnreachableChanged e)
    {
        _libraryUnreachablePath = e.Path;
        Notify(nameof(LibraryUnreachablePath));
        Notify(nameof(LibraryUnreachableVisible));
    }

    /// <summary>Controller USB connection state, surfaced as a top-bar indicator.
    /// The App publishes it (<see cref="DeviceConnectionChanged"/>); the reconnect
    /// supervisor keeps trying, so "Reconnect USB" is a prompt to unplug/replug
    /// when auto-recovery can't (device fully gone from the bus).</summary>
    private bool _controllerConnected;
    private string? _controllerName;
    private bool _controllerExperimental;
    public bool ControllerConnected => _controllerConnected;

    void IEventHandler<DeviceConnectionChanged>.Handle(in DeviceConnectionChanged e)
    {
        if (_controllerName != e.DeviceName || _controllerExperimental != e.IsExperimental)
        {
            _controllerName = e.DeviceName;
            _controllerExperimental = e.IsExperimental;
            _faceplate.FollowDevice(e.DeviceName);
            Notify(nameof(GuideTooltip));
            Notify(nameof(ControllerStatusText));
            Notify(nameof(IsControllerLabelShown));
        }
        if (_controllerConnected == e.Connected) return;
        _controllerConnected = e.Connected;
        Notify(nameof(ControllerConnected));
        Notify(nameof(ControllerStatusText));
        Notify(nameof(IsControllerLabelShown));
        // Red outranks amber: a dropped USB is urgent and fixable in seconds,
        // a missing tool needs an install and a restart. So the amber flag has
        // to be re-evaluated whenever the controller flips.
        Notify(nameof(SystemDegraded));
    }
    public string ControllerStatusText =>
        !_controllerConnected ? "Reconnect USB"
        : _controllerExperimental ? $"{_controllerName} (experimental)"
        : "Controller";

    /// <summary>Connected is just the green dot; words appear to ask for a reconnect, or to say that support for this
    /// controller is experimental.</summary>
    public bool IsControllerLabelShown => !_controllerConnected || _controllerExperimental;

    // ---- Boot-time tool check: amber dot + system report ------------------------

    /// <summary>The system report modal (the amber status dot): one row per external tool and a headline.</summary>
    public SystemReportViewModel SystemReportModal => _systemReport.SystemReportModal;

    /// <summary>The boot-time tool probe's result, published once at startup by the App side. Nothing here
    /// re-probes the filesystem, and availability deliberately never goes live (see ExternalToolFinder: a
    /// tool installed mid-session needs a restart).</summary>
    void IEventHandler<SystemCheckReported>.Handle(in SystemCheckReported e)
    {
        _systemReport.Report(e);
        Notify(nameof(SystemDegraded));
    }

    /// <summary>Amber dot: some tool is missing AND the controller is fine. Never true
    /// while the controller is down — red wins, and the dot only ever shows one
    /// colour. Both <c>Degraded</c> and <c>Offline</c> land here; the severity shows
    /// up in the report's headline, not in the colour.</summary>
    public bool SystemDegraded =>
        _controllerConnected && _systemReport.ToolsMissing;

    /// <summary>Whether the system report is showing (a pass-through to <see cref="SystemReportModal"/>).
    /// Opened by a click on the controller dot or the resources dot.</summary>
    public bool IsSystemReportOpen => _systemReport.IsSystemReportOpen;

    /// <summary>Click handler's entry point: the controller dot and the resources dot open the
    /// report in every state, so system diagnostics are always one click away.</summary>
    public void OpenSystemReport() => SystemReportModal.Open();

    public void CloseSystemReport() => SystemReportModal.Close();

    /// <summary>Which waveform style the decks draw (and the Layout Wizard's choice).</summary>
    public WaveformStyleViewModel WaveformStyle { get; }

    /// <summary>The Layout Wizard overlay (Settings ▸ Layout Wizard…).</summary>
    public LayoutWizardViewModel LayoutWizard { get; }

    /// <summary>Open the Layout Wizard. Its preview cards play a demo track in the current theme's colours.</summary>
    public void OpenLayoutWizard() => LayoutWizard.Open(Theme.Waveform);

    /// <summary>The Settings overlay (Settings ▸ Settings…): the backspin release knob.</summary>
    public SettingsViewModel Settings { get; }

    /// <summary>The Folders panel (Settings ▸ Folders…, first run, upgrade, drive missing): the music and analysis folders.</summary>
    public FoldersViewModel Folders { get; }

    /// <summary>The "Import from rekordbox" modal (Settings ▸ Import rekordbox library…): it follows the import's progress
    /// and shows what came across.</summary>
    public RekordboxImportViewModel RekordboxImport { get; }

    /// <summary>The "Save a problem report" modal (Settings ▸ Save a problem report…, or the toast after a crash).</summary>
    public ProblemReportViewModel ProblemReport { get; }

    /// <summary>Whether Settings lists Import rekordbox library… (<c>Features.RekordboxImport</c>, off by default). It is
    /// the import's only way in: off, no import runs, so <see cref="RekordboxImport"/> never opens.</summary>
    public bool ShowRekordboxImport { get; init; }

    /// <summary>Every modal, in key priority order (first open one gets the key): output picker, tag editor, crate
    /// picker, system report, layout wizard, settings, folders, rekordbox import, problem report, transition editor, track actions, and last the tour menu when there is a
    /// tour. The tag editor and crate picker are built lazily with the library, so they are skipped until then. Built
    /// on each read.</summary>
    public IReadOnlyList<IModal> Modals
    {
        get
        {
            var modals = new List<IModal>(12) { OutputPicker };
            if (TagEditor is not null) modals.Add(TagEditor);
            if (CratePicker is not null) modals.Add(CratePicker);
            modals.Add(SystemReportModal);
            modals.Add(LayoutWizard);
            modals.Add(Settings);
            modals.Add(Folders);
            modals.Add(RekordboxImport);
            modals.Add(ProblemReport);
            modals.Add(TransitionEditor);
            modals.Add(TrackActions);
            if (Tutorial is not null) modals.Add(Tutorial.Menu);
            return modals;
        }
    }

    // ---- The first-run tour ------------------------------------------------------

    private readonly ITutorialViewModel? _tutorial;

    /// <summary>The tour; null when the host builds none. Setting it wires <see cref="ShowGuide"/> and
    /// <see cref="IsGuideBlocked"/> to the tour and to every modal.</summary>
    public ITutorialViewModel? Tutorial
    {
        get => _tutorial;
        init
        {
            _tutorial = value;
            WireTutorial();
        }
    }

    /// <summary>A modal is open, so the guide layer hides and keys go to the modal. The Faceplate is not a modal and
    /// does not block.</summary>
    public bool IsGuideBlocked => Modals.Any(modal => modal.IsOpen);

    /// <summary>A tour step is on screen and nothing covers it.</summary>
    public bool ShowGuide => Tutorial is { IsShowing: true } && !IsGuideBlocked;

    private readonly HashSet<IModal> _guideWatchedModals = new(ReferenceEqualityComparer.Instance);

    private void WireTutorial()
    {
        if (_tutorial is null) return;
        _tutorial.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ITutorialViewModel.IsShowing)) NotifyGuide();
        };
        // The tag editor and crate picker appear with the library; watch them once they exist.
        _trackActions.PropertyChanged += (_, _) => WatchGuideModals();
        WatchGuideModals();
    }

    private void WatchGuideModals()
    {
        foreach (var modal in Modals)
        {
            if (!_guideWatchedModals.Add(modal)) continue;
            modal.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(IModal.IsOpen)) NotifyGuide();
            };
        }
    }

    private void NotifyGuide()
    {
        Notify(nameof(IsGuideBlocked));
        Notify(nameof(ShowGuide));
    }

    public void OpenSettings() => Settings.Open();

    private readonly ThemeViewModel _themes;
    private readonly ICommandSender _sender;
    private readonly IToastViewModel _toast;
    private readonly ITrackActionsCoordinator _trackActions;
    private readonly ISystemReportCoordinator _systemReport;
    private readonly IFaceplateGuideCoordinator _faceplate;

    public MainViewModel(ThemeViewModel themes,
                         LibraryRowsViewModel rows,
                         ICommandSender sender,
                         IEventSubscriber subscriber,
                         GlanceViewModel glance,
                         LoadFeedbackViewModel loadFeedback,
                         OutputPickerViewModel outputPicker,
                         DeckViewModel deck1,
                         DeckViewModel deck2,
                         WaveformStyleViewModel waveformStyle,
                         LayoutWizardViewModel layoutWizard,
                         SettingsViewModel settings,
                         FoldersViewModel folders,
                         RekordboxImportViewModel rekordboxImport,
                         ProblemReportViewModel problemReport,
                         TrackListViewModel trackList,
                         IToastViewModel toast,
                         MixRecordingViewModel mixRecording,
                         ResourcesViewModel resources,
                         DropoutViewModel dropouts,
                         ITrackActionsCoordinator trackActions,
                         ISystemReportCoordinator systemReport,
                         IFaceplateGuideCoordinator faceplate,
                         PhaseMeterViewModel phaseMeter,
                         VocalClashViewModel vocalClash,
                         TransitionChipViewModel transitionChip,
                         TransitionEditorViewModel transitionEditor)
    {
        TransitionChip = transitionChip;
        TransitionEditor = transitionEditor;
        TransitionChip.EditRequested += TransitionEditor.Open;
        PhaseMeter = phaseMeter;
        VocalClash = vocalClash;
        TrackList = trackList;
        TrackList.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(TrackListViewModel.IsEmpty)) NotifyTrackListEmpty();
        };
        rows.Items.CollectionChanged += (_, _) => NotifyTrackListEmpty();
        WaveformStyle = waveformStyle;
        LayoutWizard = layoutWizard;
        Settings = settings;
        Folders = folders;
        RekordboxImport = rekordboxImport;
        ProblemReport = problemReport;
        _themes = themes;
        _sender = sender;
        _rows = rows;
        OutputPicker = outputPicker;
        _toast = toast;
        MixRecording = mixRecording;
        ResourceHealth = resources;
        Dropouts = dropouts;
        _trackActions = trackActions;
        _systemReport = systemReport;
        _faceplate = faceplate;
        // The collaborators raise only names this view model has; relay them before the first Subscribe,
        // since state events replay on subscribe.
        _toast.PropertyChanged += (_, e) => Notify(e.PropertyName);
        _trackActions.PropertyChanged += (_, e) => Notify(e.PropertyName);
        _systemReport.PropertyChanged += (_, e) => Notify(e.PropertyName);
        _faceplate.PropertyChanged += (_, e) => Notify(e.PropertyName);
        RekordboxImport.Finished += _toast.Show;

        // A theme worn for any reason (menu pick, restore, the wizard's live try-on) re-emits the theme-derived
        // bindings; only a choice is sent to the App.
        _themes.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(ThemeViewModel.Shown)) OnThemeShown();
        };

        Glance = glance;
        Glance.AddedAllToTrackList += n => _toast.Show($"Added {n} {(n == 1 ? "track" : "tracks")}");
        _trackActions.TrackActions.Invoked += kind =>
        {
            if (kind == TrackActionKind.AddAllResults) Glance.AddAllToTrackList();
        };
        _trackActions.TrackActions.Rated += RateActionsRow;
        LoadFeedback = loadFeedback;
        Glance.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(GlanceViewModel.IsOpen)) return;
            Notify(nameof(IsSearchOpen));
            NotifyLoadWarning();
        };
        LoadFeedback.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LoadFeedbackViewModel.HasWarning)) NotifyLoadWarning();
        };
        WireOutputPicker();

        Deck1 = deck1;
        Deck2 = deck2;

        // The App announces; this view model caches and re-emits for the bindings. State events are
        // replayed on subscribe, so a view model built after the App started still shows the real picture.
        subscriber.Subscribe<LibraryUnreachableChanged>(this);
        subscriber.Subscribe<AutoGainChanged>(this);
        subscriber.Subscribe<HarmonyReferenceChanged>(this);
        subscriber.Subscribe<SelectionChanged>(this);
        subscriber.Subscribe<CrossfaderChanged>(this);
        subscriber.Subscribe<MagnetLinkChanged>(this);
        subscriber.Subscribe<MagnalockChanged>(this);
        subscriber.Subscribe<DeviceConnectionChanged>(this);
        subscriber.Subscribe<LibraryDatabaseAttached>(this);
        subscriber.Subscribe<MarkerAdded>(this);
        subscriber.Subscribe<TrackAddedToCrate>(this);
        subscriber.Subscribe<TrackListSavedAsCrate>(this);
        subscriber.Subscribe<TrackLoadFailed>(this);
        subscriber.Subscribe<DeckNotReady>(this);
        subscriber.Subscribe<SystemCheckReported>(this);
        subscriber.Subscribe<AudioEngineNotice>(this);
        subscriber.Subscribe<TrackListAnalysisProgressChanged>(this);
    }

    private Origin Ui(string control, string gesture) => new(InterfaceIds.MainUI, control, gesture);

    /// <summary>The theme the app wears now. Setting it is the user's choice (saved by the App).</summary>
    public SholtoTheme Theme
    {
        get => _themes.Shown;
        set => _themes.Choose(value);
    }

    private void NotifyTrackListEmpty()
    {
        Notify(nameof(ShowTrackListEmpty));
        Notify(nameof(ShowTrackListRows));
    }

    private void OnThemeShown()
    {
        Notify(nameof(Theme));
        // Re-emit theme-derived bindings on each track and deck so KeyBrush
        // re-evaluates against the new palette. Cheaper than a static event
        // subscription (which would pin every TrackRow until app exit).
        _rows.RefreshThemeBindings();
        Deck1.RefreshThemeBindings();
        Deck2.RefreshThemeBindings();
        SetLists?.RefreshThemeBindings();
    }

    /// <summary>Apply the theme saved last time, if the catalog still has one of that name. Not a user
    /// choice: the App already has the name.</summary>
    public void RestoreTheme(string savedName) => _themes.Restore(savedName);

    private int _selectedTrackIndex = -1;

    /// <summary>The highlighted row. The list box sets it (two-way); the App owns it, so a set is a command and
    /// the cache follows the App's <see cref="SelectionChanged"/>.</summary>
    public int SelectedTrackIndex
    {
        get => _selectedTrackIndex;
        set
        {
            if (_selectedTrackIndex == value) return;
            SetSelectedTrackIndex(value);
            _sender.Send(new SelectTrack(value, false, Ui("library", "select")));
        }
    }

    private void SetSelectedTrackIndex(int value)
    {
        if (_selectedTrackIndex == value) return;
        _selectedTrackIndex = value;
        Notify(nameof(SelectedTrackIndex));
        Notify(nameof(SelectedTrack));
    }

    void IEventHandler<SelectionChanged>.Handle(in SelectionChanged e) => SetSelectedTrackIndex(e.Index);

    public TrackSummary? SelectedTrack => SelectedTrackRow?.Summary;

    public TrackRow? SelectedTrackRow =>
        SelectedTrackIndex >= 0 && SelectedTrackIndex < Tracks.Count
            ? Tracks[SelectedTrackIndex]
            : null;

    /// <summary>Highlight row <paramref name="index"/>, clamped to the visible rows by the App.</summary>
    public void SelectTrack(int index) => _sender.Send(new SelectTrack(index, true, Ui("library", "select")));

    /// <summary>Esc on the main view: closes an open deck tuner (true), else does nothing (false).</summary>
    public bool HandleEscape()
    {
        if (Deck1.EditOpen || Deck2.EditOpen)
        {
            Deck1.CloseEditor();
            Deck2.CloseEditor();
            return true;
        }
        return false;
    }

    /// <summary>Delete on the main view: take the highlighted song out of the Track List.</summary>
    public void RemoveHighlighted() => TrackList.RemoveSong(SelectedTrackRow?.FilePath);

    /// <summary>Alt+0 to Alt+5 on the main view: rate the highlighted song (0 clears).</summary>
    public void RateHighlighted(int stars) => TrackList.RateSong(SelectedTrackRow?.FilePath, stars);

    /// <summary>A digit in the song actions menu: rate that menu's song, whichever list it was opened from.</summary>
    public void RateActionsRow(int stars) => TrackList.RateSong(TrackActions.Row?.FilePath, stars);

    /// <summary>Double-click on a library row: re-analyze the highlighted track. The headless track loader
    /// does it, the same as for the browse-knob long-press.</summary>
    public void RequestReanalyzeSelected() =>
        _sender.Send(new ReanalyzeSelected(new Origin(InterfaceIds.MainUI, "library", "double-click")));

    /// <summary>Menu or the unreachable-library banner: change the music and analysis folders. The App asks (the
    /// Folders panel shows) and applies the answer. Refused while the output picker is open: the two questions are
    /// never open together.</summary>
    public void RequestChangeFolders()
    {
        if (IsOutputPickerOpen) return;
        _sender.Send(new ChangeFolders(new Origin(InterfaceIds.MainUI, "menu", "change-folders")));
    }

    /// <summary>Settings ▸ Import rekordbox library…, once the DJ picked the collection XML: the App imports it and
    /// reports through <c>RekordboxImportChanged</c>, which opens <see cref="RekordboxImport"/>.</summary>
    public void RequestImportRekordbox(string xmlPath) =>
        _sender.Send(new ImportRekordboxLibrary(xmlPath, new Origin(InterfaceIds.MainUI, "menu", "import-rekordbox")));

    /// <summary>Menu: choose a different output device. The App asks (the device picker shows) and switches.
    /// Refused while the Folders panel is open: the two questions are never open together.</summary>
    public void RequestChangeOutputDevice()
    {
        if (Folders.IsOpen) return;
        _sender.Send(new ChangeOutputDevice(new Origin(InterfaceIds.MainUI, "menu", "change-output-device")));
    }

    public DeckViewModel DeckFor(int deck) => deck == 1 ? Deck2 : Deck1;

    /// <summary>The deck whose tune editor is open (deck 1 first), or null. The arrow keys tune this deck.</summary>
    public DeckViewModel? EditingDeck => Deck1.EditOpen ? Deck1 : Deck2.EditOpen ? Deck2 : null;

    private double _crossfader = 0.5;

    /// <summary>0..1, 0 = full Deck 1, 1 = full Deck 2. A set is a command; the cache follows the App's
    /// <see cref="CrossfaderChanged"/> (the mixer applies equal-power gains to each deck).</summary>
    public double Crossfader
    {
        get => _crossfader;
        set => _sender.Send(new SetCrossfader(value, Ui("crossfader", "move")));
    }

    void IEventHandler<CrossfaderChanged>.Handle(in CrossfaderChanged e)
    {
        _crossfader = e.Position;
        Notify(nameof(Crossfader));
    }

    private KeyRef? _harmonyReferenceKey;

    /// <summary>Camelot key of whichever deck is the harmony anchor — Deck 1 if it
    /// has a loaded key, else Deck 2. Drives row dimming in the library list.</summary>
    public KeyRef? HarmonyReferenceKey => _harmonyReferenceKey;

    void IEventHandler<HarmonyReferenceChanged>.Handle(in HarmonyReferenceChanged e)
    {
        _harmonyReferenceKey = e.Key;
        Notify(nameof(HarmonyReferenceKey));
    }

    /// <summary>The phase meter strip between the decks: the offset gauge.</summary>
    public PhaseMeterViewModel PhaseMeter { get; }

    /// <summary>The vocal-clash badge in the sync strip, right of the offset text.</summary>
    public VocalClashViewModel VocalClash { get; }

    /// <summary>The phrase-transition countdown chip in the sync strip.</summary>
    public TransitionChipViewModel TransitionChip { get; }

    /// <summary>How the queued phrase transition sounds; the chip's pencil opens it.</summary>
    public TransitionEditorViewModel TransitionEditor { get; }

    /// <summary>Notifying mirrors of the magnet link the App publishes (<see cref="MagnetLinkChanged"/>). XAML binds to these
    /// so the chain icon between the decks can show open (eligible) or closed (locked) via style-class transitions.</summary>
    public MagnetLink MagnetLink => _magnetLink;
    public bool IsMagnetEligible => _magnetLink == MagnetLink.Eligible;
    public bool IsMagnetLocked => _magnetLink == MagnetLink.Locked;
    public bool IsMagnetShown => _magnetLink != MagnetLink.Off;

    /// <summary>Magnalock's switch as the App last announced it (<see cref="MagnalockChanged"/>). Off, the chain is drawn
    /// slashed whatever the link: a BEAT SYNC lock still holds, but nothing locks by itself.</summary>
    public bool IsMagnalockOn => _magnalockOn;

    /// <summary>The open chain: on, and not locked. Faint while the decks can't link (<see cref="IsMagnetChainFaint"/>).</summary>
    public bool IsMagnetChainOpen => _magnalockOn && !IsMagnetLocked;
    public bool IsMagnetChainFaint => _magnalockOn && !IsMagnetShown;
    public bool IsMagnetChainClosed => _magnalockOn && IsMagnetLocked;
    public string MagnalockTip => _magnalockOn ? "Magnalock on. Click to turn off" : "Magnalock off. Click to turn on";

    /// <summary>The chain was clicked: ask the App, which answers with <see cref="MagnalockChanged"/>.</summary>
    public void ToggleMagnalock() => _sender.Send(new ToggleMagnalock(Ui("magnalock", "click")));

    void IEventHandler<MagnalockChanged>.Handle(in MagnalockChanged e)
    {
        if (_magnalockOn == e.On) return;
        _magnalockOn = e.On;
        Notify(nameof(IsMagnalockOn));
        Notify(nameof(MagnalockTip));
        NotifyChain();
    }

    private void NotifyChain()
    {
        Notify(nameof(IsMagnetChainOpen));
        Notify(nameof(IsMagnetChainFaint));
        Notify(nameof(IsMagnetChainClosed));
    }

    void IEventHandler<MagnetLinkChanged>.Handle(in MagnetLinkChanged e)
    {
        if (_magnetLink == e.Link) return;
        _magnetLink = e.Link;
        Notify(nameof(MagnetLink));
        Notify(nameof(IsMagnetEligible));
        Notify(nameof(IsMagnetLocked));
        Notify(nameof(IsMagnetShown));
        NotifyChain();
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
