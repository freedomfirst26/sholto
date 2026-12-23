using Microsoft.Extensions.Options;
using Sholto.Data.Appearance;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Interface.MainUI.Configuration;
using Sholto.Interface.MainUI.Controls.WaveformStyles;
using Sholto.Interface.MainUI.PhraseTransitions;
using Sholto.Interface.MainUI.Theming;
using Sholto.Interface.MainUI.ViewModels.CuePane;
using Sholto.Interface.MainUI.ViewModels.Memory;

namespace Sholto.Interface.MainUI.ViewModels;

/// <summary>Holds the collaborators every <see cref="DeckViewModel"/> shares (the bus, the theme, the
/// display options, the phrase-transition window and ride-along) and creates one per call for the deck it is handed.</summary>
public sealed class DeckViewModelFactory(
    IEventSubscriber subscriber,
    ICommandSender sender,
    IThemeContext theme,
    IOptions<FeatureOptions> features,
    IOptions<DeckViewOptions> deckView,
    IOptions<WaveformStyleOptions> waveformStyle,
    IDiscBloomFactory bloomFactory,
    IFrameClock clock,
    ITransitionWindowFactory transitionWindows,
    IRideAlongProjector rideAlong) : IDeckViewModelFactory
{
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly ICommandSender _sender = sender;
    private readonly IThemeContext _theme = theme;
    private readonly IOptions<FeatureOptions> _features = features;
    private readonly IOptions<DeckViewOptions> _deckView = deckView;
    private readonly WaveformStyleOptions _waveformStyle = waveformStyle.Value;
    private readonly IDiscBloomFactory _bloomFactory = bloomFactory;
    private readonly IFrameClock _clock = clock;
    private readonly ITransitionWindowFactory _transitionWindows = transitionWindows;
    private readonly IRideAlongProjector _rideAlong = rideAlong;

    // What a deck shows before any analysis has landed: peaks that describe nothing renderable, the same instance for
    // every deck. The rate is nominal: with no columns there is no time to scale.
    private readonly WaveformPeaks _noPeaks = new([], [], [], [], [], 512, 48000);

    public DeckViewModel Create(int deck) =>
        new(deck, _subscriber, _bloomFactory,
            new DeckTuneEditorCommands(deck, _sender),
            new DeckChipLevels(_deckView.Value.StemChipMinOpacity),
            new DeckStemBands(_deckView.Value.StemBandDownLevel),
            new DeckRingColour(_theme),
            new DeckTempoDisplay(),
            new DeckAnalysisDisplay(_noPeaks, _theme),
            new DeckSectionMap(_features.Value.ShowSectionMap),
            new DeckGridFitDisplay(_deckView.Value.ShowGridFit, new GridFitMarkFactory(), _deckView.Value.GridFitMarkThresholdMs),
            _clock, _deckView.Value.PadEffectLabelLingerSeconds,
            _waveformStyle.DeckDevicePixelsPerDetailColumn, _waveformStyle.DeckMinifyAboveColumnsPerDevicePixel,
            _transitionWindows, _rideAlong,
            new MemoryListViewModel(new MemoryCommands(deck, _sender), new BarBeatFormatter()));
}
