using Microsoft.Extensions.Options;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.Controls.Knob;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.Models;
using Sholto.Interface.MainUI.PhraseTransitions;
using Sholto.Interface.MainUI.SetLists;
using Sholto.Interface.MainUI.Shell;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.Tutorial;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.Glance;

namespace Sholto.Interface.MainUI.Tests.ViewModels;

/// <summary>Builds a real <see cref="MainViewModel"/> over the parts a rig cares about, with default options and a
/// recording file manager for the rest.</summary>
internal sealed class MainViewModelBuilder(DataBus bus, IAppThread appThread, ThemeStack themes, ITagRecency recency,
    LibraryRowsViewModel rows, GlanceViewModel glance, DeckViewModel deck1, DeckViewModel deck2, IRatingClickConfirm ratings)
{
    private readonly DataBus _bus = bus;
    private readonly IAppThread _appThread = appThread;
    private readonly ThemeStack _themes = themes;
    private readonly ITagRecency _recency = recency;
    private readonly LibraryRowsViewModel _rows = rows;
    private readonly GlanceViewModel _glance = glance;
    private readonly DeckViewModel _deck1 = deck1;
    private readonly DeckViewModel _deck2 = deck2;
    private readonly IRatingClickConfirm _ratings = ratings;

    /// <summary>Where the Track List sends its commands; the bus unless a rig records them.</summary>
    public ICommandSender TrackListSender { get; init; } = bus;

    public IFolderOpener FolderOpener { get; init; } = new FakeFolderOpener();

    public ITutorialViewModelFactory? Tutorial { get; init; }

    /// <summary>The feature flags; their defaults unless a test turns one on.</summary>
    public FeatureOptions Features { get; init; } = new();

    public MainViewModel Build()
    {
        var logs = new RecordingLogFactory();
        var waveformStyle = new WaveformStyleViewModel(new WaveformStylesFactory(Options.Create(new WaveformStyleOptions())).Create(), _bus);
        var themeViewModel = new ThemeViewModel(_themes.Context, _themes.Catalog, _bus, logs);
        var overlays = new OverlayViewModelFactory(_recency, _bus, _bus, _bus, _appThread);
        return new MainViewModelFactory(
            themeViewModel,
            overlays,
            _rows,
            _bus,
            _bus,
            _appThread,
            _glance,
            new LoadFeedbackViewModel(_bus, _bus),
            new TrackActionsViewModel(overlays.NewName()),
            new OutputPickerViewModel(),
            _deck1,
            _deck2,
            waveformStyle,
            new LayoutWizardViewModel(waveformStyle, new WaveformStyleOptionFactory(), new WaveformPreviewRenderer(),
                new DemoWaveformFactory(), new WaveformPreviewScroll(new ManualFrameClock()), _appThread,
                themeViewModel, new ThemeOptionFactory(), logs),
            new SettingsViewModel(_bus, _bus, new KnobScaleFactory()),
            new FoldersViewModel(_bus, _bus, _bus, new FolderRowViewModelFactory(),
                new RecordingFolderViewModel(_bus, _bus, new FakeFolderOpener()),
                Options.Create(new FoldersPanelOptions()), logs),
            new SystemReportViewModel(_bus, _bus),
            new CollapseToIconSequence(new FakeFrameClock(), new FixedMotionPreference(false),
                new CollapseToIconOptions("faceplate", new CollapseToIconTimingsFactory().Standard()),
                new AlwaysHintPolicy()),
            new TrackListViewModel(TrackListSender, _bus, _ratings),
            new TransitionChipViewModelFactory(_bus),
            new TransitionEditorViewModelFactory(_bus, _bus),
            Options.Create(new DropoutDisplayOptions()),
            searchColumns: null,
            Tutorial,
            new FaceplateStepDriverFactory(),
            new ToastDelay(Options.Create(new ToastOptions())),
            FolderOpener,
            autoGainChip: null,
            Options.Create(new CuePaneOptions()),
            Options.Create(Features),
            new FixedMotionPreference(false),
            Features.SetLists ? new SetListViewModelFactory(_bus, _bus, _bus, _appThread, _themes.Context, logs,
                Features.PhraseTransitions ? new SetPlayViewModel(_bus, _bus, _bus, _appThread, logs.Create("SetPlayView")) : null) : null).Create();
    }
}
