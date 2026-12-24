using Microsoft.Extensions.Options;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.App.Decks;
using Sholto.App.Decks.Loops;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Dsp;
using Sholto.App.Transitions;
using Sholto.App.VocalClash;

namespace Sholto.App.Performance;

/// <summary>Builds the performance buckets: one <see cref="JogRecency"/> shared by the jog paths (writer)
/// and the scrub flag, magnet and transition conductor (readers).</summary>
public sealed class PerformanceFactory(ILogFactory logs, IEventPublisher publisher) : IPerformanceFactory
{
    private readonly ILogFactory _logs = logs;
    private readonly IEventPublisher _publisher = publisher;

    public PerformanceStack Build(IDecks decks, IPlaybackRequests playback,
        IOptions<ScratchOptions> scratchOptions, IOptions<MagnetismOptions> magnetismOptions, IOptions<VocalClashOptions> vocalClashOptions,
        IOptions<TransitionOptions> transitionOptions, IFrameClock clock,
        IManualLoopControl manualLoop, IDeckMemory memory, IMagnalockSwitch magnalock, ICrossfadeCurve crossfade)
    {
        var recency = new JogRecency(clock, scratchOptions);
        var seek = new JogSeek(decks, recency);
        var scratch = new ScratchEngine(decks, playback, recency, clock, scratchOptions, _logs.Create("scratch"));
        var positions = new BeatPositionReader();
        var barPhase = new BarPhaseError();
        var magnet = new MagnetSnapFactory().Create(decks, recency, positions, clock, magnetismOptions, _logs.Create("Magnet"), barPhase, magnalock);
        var platter = new Platter(decks, scratch, seek, recency, scratchOptions, manualLoop);
        var tick = new PerformanceTick(clock, decks, magnet, seek, scratch);
        var phaseMeter = new PhaseMeter(clock, decks, positions, recency, _publisher, barPhase, magnet);
        var vocalClash = new VocalClashMonitor(clock, decks, new DeckVocalSnapshotReader(vocalClashOptions),
            new VocalClashForecaster(vocalClashOptions), _publisher, vocalClashOptions);
        var bars = new DeckBars(decks);
        var plans = new TransitionPlanFactory(decks, bars, new PhraseLines(decks, transitionOptions), transitionOptions);
        var transitionSettings = new TransitionSettingsStore(new TransitionSettingsFactory(transitionOptions), _publisher);
        var automation = new BlendCutAutomation(decks, bars, transitionSettings, new TransitionLanes(crossfade),
            new TransitionTouchWatcher(decks, transitionOptions), new DeckAutomationFactory(decks), transitionOptions);
        var transition = new TransitionConductor(decks, bars, plans, automation, transitionSettings, magnet, new TakeOverWatch(decks, recency, clock, transitionOptions),
            new TransitionChangedFactory(bars, automation, transitionOptions), clock, _publisher, transitionOptions, _logs.Create("Transition"));
        _ = new ActiveLoopArming(decks, memory, new SavedLoopBeats(), transition, clock);
        return new PerformanceStack(platter, scratch, magnet, tick, phaseMeter, vocalClash, transition, transitionSettings);
    }
}
