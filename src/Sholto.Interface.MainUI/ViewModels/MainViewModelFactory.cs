using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.PhraseTransitions;
using Sholto.Interface.MainUI.SetLists;
using Sholto.Interface.MainUI.Shell;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels.CuePane;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.ViewModels.Glance;
using Sholto.Interface.MainUI.ViewModels.ProblemReports;
using Sholto.Interface.MainUI.ViewModels.RekordboxImport;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Holds the main view model's dependencies and builds it: <see cref="Create"/> makes the
/// toast, record-button, rekordbox-import, problem-report, track-actions, system-report, faceplate-guide, transition-chip and transition-editor collaborators and hands them in through the
/// constructor.</summary>
public sealed class MainViewModelFactory(
    ThemeViewModel themes, IOverlayViewModelFactory overlays, LibraryRowsViewModel rows, ICommandSender sender,
    IEventSubscriber subscriber, IAppThread appThread, GlanceViewModel glance, LoadFeedbackViewModel loadFeedback,
    TrackActionsViewModel trackActions, OutputPickerViewModel outputPicker, DeckViewModel deck1, DeckViewModel deck2,
    WaveformStyleViewModel waveformStyle, LayoutWizardViewModel layoutWizard, SettingsViewModel settings,
    FoldersViewModel folders,
    SystemReportViewModel systemReport, ICollapseToIconSequence faceplateDock, TrackListViewModel trackList,
    ITransitionChipViewModelFactory transitionChip, ITransitionEditorViewModelFactory transitionEditor,
    IOptions<DropoutDisplayOptions> dropoutDisplay, ISearchColumnWidths? searchColumns,
    ITutorialViewModelFactory? tutorial, IFaceplateStepDriverFactory stepDrivers,
    IToastDelay toastDelay, IFolderOpener folderOpener,
    IAutoGainChipStore? autoGainChip, IOptions<CuePaneOptions> cuePane, IOptions<FeatureOptions> features,
    IMotionPreference motion, ISetListViewModelFactory? setLists = null, IOptions<McpActivityOptions>? mcpActivity = null)
    : IMainViewModelFactory
{
    private readonly IToastDelay _toastDelay = toastDelay;
    private readonly IFolderOpener _folderOpener = folderOpener;
    private readonly IOptions<DropoutDisplayOptions> _dropoutDisplay = dropoutDisplay;
    private readonly ThemeViewModel _themes = themes;
    private readonly IOverlayViewModelFactory _overlays = overlays;
    private readonly LibraryRowsViewModel _rows = rows;
    private readonly ICommandSender _sender = sender;
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly IAppThread _appThread = appThread;
    private readonly GlanceViewModel _glance = glance;
    private readonly LoadFeedbackViewModel _loadFeedback = loadFeedback;
    private readonly TrackActionsViewModel _trackActions = trackActions;
    private readonly OutputPickerViewModel _outputPicker = outputPicker;
    private readonly DeckViewModel _deck1 = deck1;
    private readonly DeckViewModel _deck2 = deck2;
    private readonly WaveformStyleViewModel _waveformStyle = waveformStyle;
    private readonly LayoutWizardViewModel _layoutWizard = layoutWizard;
    private readonly SettingsViewModel _settings = settings;
    private readonly FoldersViewModel _folders = folders;
    private readonly SystemReportViewModel _systemReport = systemReport;
    private readonly ICollapseToIconSequence _faceplateDock = faceplateDock;
    private readonly TrackListViewModel _trackList = trackList;
    private readonly ITransitionChipViewModelFactory _transitionChip = transitionChip;
    private readonly ITransitionEditorViewModelFactory _transitionEditor = transitionEditor;
    private readonly ISearchColumnWidths? _searchColumns = searchColumns;
    private readonly ITutorialViewModelFactory? _tutorial = tutorial;
    private readonly IFaceplateStepDriverFactory _stepDrivers = stepDrivers;
    private readonly IAutoGainChipStore? _autoGainChip = autoGainChip;
    private readonly IOptions<CuePaneOptions> _cuePane = cuePane;
    private readonly IOptions<FeatureOptions> _features = features;
    private readonly IMotionPreference _motion = motion;
    private readonly ISetListViewModelFactory? _setLists = setLists;
    private readonly IOptions<McpActivityOptions>? _mcpActivity = mcpActivity;

    /// <summary>Call once: the handed-in view models are wired by each call. The tour, when a factory is given, watches
    /// the same search, decks and faceplate coordinator the window shows.</summary>
    public MainViewModel Create()
    {
        var faceplate = new FaceplateGuideCoordinator(_faceplateDock);
        var toast = new ToastViewModel(_appThread, _toastDelay);
        return new(
            _themes, _rows, _sender, _subscriber, _glance, _loadFeedback, _outputPicker, _deck1, _deck2,
            _waveformStyle, _layoutWizard, _settings, _folders, new RekordboxImportViewModel(_subscriber),
            new ProblemReportViewModel(_sender, _subscriber, toast, _folderOpener, _deck1, _deck2), _trackList,
            toast,
            new MixRecordingViewModel(_sender, _subscriber, toast, _folderOpener),
            new ResourcesViewModel(_subscriber),
            new DropoutViewModel(_subscriber, _appThread, TimeProvider.System, _dropoutDisplay),
            new TrackActionsCoordinator(_overlays, _trackActions),
            new SystemReportCoordinator(_systemReport),
            faceplate,
            new PhaseMeterViewModel(_subscriber),
            new VocalClashViewModel(_subscriber),
            _transitionChip.Create(),
            _transitionEditor.Create())
        {
            SearchColumns = _searchColumns,
            AutoGainChipStore = _autoGainChip,
            CuePanes = CreateCuePanes(),
            ShowRekordboxImport = _features.Value.RekordboxImport,
            SetLists = _setLists?.Create(_trackList),
            Tutorial = _tutorial?.Create(new TutorialStage(_glance, _deck1, _deck2, faceplate, _stepDrivers)),
            McpActivity = new McpActivityViewModel(_subscriber, _appThread, TimeProvider.System, _mcpActivity ?? Options.Create(new McpActivityOptions())),
        };
    }

    private (CuePaneViewModel Deck1, CuePaneViewModel Deck2) CreateCuePanes()
    {
        var positions = new BarBeatFormatter();
        var left = new CueDeckCardViewModel(0, _subscriber, _sender, positions);
        var right = new CueDeckCardViewModel(1, _subscriber, _sender, positions);
        return (new CuePaneViewModel(left, _deck1.Memory, _cuePane, _motion),
            new CuePaneViewModel(right, _deck2.Memory, _cuePane, _motion));
    }
}
