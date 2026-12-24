using System.ComponentModel;
using Microsoft.Extensions.Options;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.CollapseToIcon;
using Sholto.Interface.MainUI.Controls.Knob;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Data.Analysis;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Models;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.Glance;
using Sholto.Interface.MainUI.PhraseTransitions;

namespace Sholto.Interface.MainUI.Tests.ViewModels;

/// <summary>The Track List analysis' progress shows as a toast while it runs and a summary toast at the end. Also
/// Settings ▸ Auto gain, the menu's App-backed entry.</summary>
[Collection(MainViewModelCollection.Name)]
public class MainViewModelMenuTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly FakeSender _sender = new();
    private readonly FakeToast _toast = new();
    private readonly MainViewModel _vm;

    public MainViewModelMenuTests()
    {
        AvaloniaTestApp.EnsureStarted();
        var themes = new ThemeStackFactory(new RecordingLogFactory()).Build();
        var appThread = new ImmediateAppThread();
        var recency = new TagRecency();
        var rows = new LibraryRowsViewModel(_bus, new TrackRowFactory(themes.Context));
        var clock = new FakeFrameClock();
        var decks = new DeckViewModelFactory(_bus, _bus, themes.Context, Options.Create(new FeatureOptions { ShowSectionMap = false }),
            Options.Create(new DeckViewOptions()), Options.Create(new WaveformStyleOptions()), new DiscBloomFactory(new ManualFrameClock()), new ManualFrameClock(), new TransitionWindowFactory(), new RideAlongProjector());
        var deck1 = decks.Create(0);
        var deck2 = decks.Create(1);
        var clocks = new DeckViewModelClockSource(deck1, deck2);
        var ratings = new RatingClickConfirm(_bus, clock, Options.Create(new RatingClickOptions()));
        var glance = new GlanceViewModelFactory(_bus, _bus, _bus, appThread, clock, rows, recency,
            new GlanceHeaderViewModel(clocks, clock, _bus, new DeckSlotFactory(clocks, new FixedMotionPreference(false), Options.Create(new GlanceViewOptions()))),
            new FixedMotionPreference(false), Options.Create(new GlanceViewOptions()), ratings, new RecordingLogFactory()).Create();
        var waveformStyle = new WaveformStyleViewModel(new WaveformStylesFactory(Options.Create(new WaveformStyleOptions())).Create(), _bus);
        var themeViewModel = new ThemeViewModel(themes.Context, themes.Catalog, _bus, new RecordingLogFactory());
        _vm = new MainViewModel(
            themeViewModel, rows, _sender, _bus, glance, new LoadFeedbackViewModel(_bus, _bus), new OutputPickerViewModel(),
            deck1, deck2, waveformStyle,
            new LayoutWizardViewModel(waveformStyle, new WaveformStyleOptionFactory(), new WaveformPreviewRenderer(),
                new DemoWaveformFactory(), new WaveformPreviewScroll(new ManualFrameClock()), appThread,
                themeViewModel, new ThemeOptionFactory(), new RecordingLogFactory()),
            new SettingsViewModel(_bus, _bus, new KnobScaleFactory()),
            new FoldersViewModel(_bus, _bus, _bus, new FolderRowViewModelFactory(),
                new RecordingFolderViewModel(_bus, _bus, new FakeFolderOpener()),
                Microsoft.Extensions.Options.Options.Create(new FoldersPanelOptions()), new RecordingLogFactory()),
            new Sholto.Interface.MainUI.ViewModels.RekordboxImport.RekordboxImportViewModel(_bus),
            new Sholto.Interface.MainUI.ViewModels.ProblemReports.ProblemReportViewModel(_sender, _bus, _toast, new FakeFolderOpener(), deck1, deck2),
            new TrackListViewModel(_bus, _bus, ratings),
            _toast,
            new MixRecordingViewModel(_sender, _bus, _toast, new FakeFolderOpener()),
            new ResourcesViewModel(_bus),
            new DropoutViewModel(_bus, appThread, TimeProvider.System, Microsoft.Extensions.Options.Options.Create(new DropoutDisplayOptions())),
            new TrackActionsCoordinator(new OverlayViewModelFactory(recency, _bus, _bus, _bus, appThread),
                new TrackActionsViewModel(new OverlayViewModelFactory(recency, _bus, _bus, _bus, appThread).NewName())),
            new SystemReportCoordinator(new SystemReportViewModel(_bus, _bus)),
            new FaceplateGuideCoordinator(new CollapseToIconSequence(new FakeFrameClock(), new FixedMotionPreference(false),
                new CollapseToIconOptions("faceplate", new CollapseToIconTimingsFactory().Standard()), new AlwaysHintPolicy())),
            new PhaseMeterViewModel(_bus),
            new VocalClashViewModel(_bus),
            new TransitionChipViewModel(_bus),
            new TransitionEditorViewModel(_bus, _bus, new KnobScaleFactory()));
    }

    [Fact]
    public void Each_progress_event_shows_the_count_as_a_toast_and_the_last_a_summary()
    {
        _bus.Publish(new TrackListAnalysisProgressChanged(0, 340, 0, true));
        _bus.Publish(new TrackListAnalysisProgressChanged(12, 340, 0, true));
        _bus.Publish(new TrackListAnalysisProgressChanged(338, 340, 2, false));

        Assert.Equal(
            ["Analysing Track List 0 of 340", "Analysing Track List 12 of 340", "Track List analysis finished · 338 of 340 analysed · 2 failed"],
            _toast.Shown);
    }

    [Fact]
    public void A_cancelled_run_reads_stopped_in_its_summary()
    {
        _bus.Publish(new TrackListAnalysisProgressChanged(12, 340, 0, false));

        Assert.Equal("Track List analysis stopped · 12 of 340 analysed", _toast.Shown[^1]);
    }

    [Fact]
    public void An_empty_run_says_there_was_nothing_to_analyse()
    {
        _bus.Publish(new TrackListAnalysisProgressChanged(0, 0, 0, false));

        Assert.Equal("Track List analysis: nothing to analyse", _toast.Shown[^1]);
    }

    [Fact]
    public void The_auto_gain_entry_shows_what_the_App_says()
    {
        _bus.Publish(new AutoGainChanged(true));
        Assert.True(_vm.IsAutoGainOn);

        _bus.Publish(new AutoGainChanged(false));
        Assert.False(_vm.IsAutoGainOn);
    }

    [Fact]
    public void Ticking_the_auto_gain_entry_sends_SetAutoGain_from_the_menu()
    {
        _bus.Publish(new AutoGainChanged(true));

        _vm.IsAutoGainOn = false;

        var sent = Assert.IsType<SetAutoGain>(Assert.Single(_sender.Sent));
        Assert.False(sent.On);
        Assert.Equal(new Origin(InterfaceIds.MainUI, "menu", "auto-gain"), sent.Origin);
    }

    private sealed class FakeSender : ICommandSender
    {
        public List<ICommand> Sent { get; } = [];

        public void Send<T>(in T command) where T : struct, ICommand => Sent.Add(command);
    }

    private sealed class FakeToast : IToastViewModel
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public List<string> Shown { get; } = [];

        public string? Toast => Shown.Count == 0 ? null : Shown[^1];

        public bool HasToast => Shown.Count > 0;

        public string? ToastAction => null;

        public bool HasToastAction => false;

        public void Show(string text)
        {
            Shown.Add(text);
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Toast)));
        }

        public void Show(string text, string actionText, Action action) => Show(text);

        public void Click()
        {
        }
    }
}
