using Sholto.Data.Decks;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;
using Sholto.Interface.Controller;
using Sholto.App;
using Sholto.App.Commands;
using Sholto.App.Dsp;
using Sholto.App.Lifecycle;
using Sholto.App.Memory;
using Sholto.App.Mixer;
using Sholto.App.Performance;
using Sholto.App.Transitions;
using Sholto.Interface.Controller.Model;
using Sholto.Interface.Keyboard;
using Sholto.Interface.Controller.Gestures;
using Sholto.Host.Configuration;

namespace Sholto.Host.Stacks;

/// <summary>Constructs the performance buckets and registers every command handler, wires the two input
/// interfaces (controller, keyboard) to send commands, installs the Inspect gate in front of every
/// handler, and the controller's LED adapter. Shared by
/// <c>App</c> and Bench's gesture host.</summary>
public sealed class InputStackFactory(
    IEventPublisher publisher,
    IEventSubscriber subscriber,
    ICommandRegistry registry,
    IQueryRegistry queryRegistry,
    ICommandSender sender,
    ICommandHandlersFactory handlersFactory,
    IPerformanceFactory performanceFactory,
    IControllerInputFactory controllerInputFactory,
    IKeyboardInputFactory keyboardInputFactory,
    ICrossfadeCurve crossfade) : IInputStackFactory
{
    private readonly IEventPublisher _publisher = publisher;
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly ICommandRegistry _registry = registry;
    private readonly IQueryRegistry _queryRegistry = queryRegistry;
    private readonly ICommandSender _sender = sender;
    private readonly ICommandHandlersFactory _handlersFactory = handlersFactory;
    private readonly IPerformanceFactory _performanceFactory = performanceFactory;
    private readonly IControllerInputFactory _controllerInputFactory = controllerInputFactory;
    private readonly IKeyboardInputFactory _keyboardInputFactory = keyboardInputFactory;
    private readonly ICrossfadeCurve _crossfade = crossfade;

    public InputStack Build(IControlSurface surface, CoreStack core, IKeyboard keyboard,
        SholtoOptions options, IFrameClock clock, IAppThread appThread, IMasterCueOutput masterCueOutput,
        IAppLifecycle lifecycle)
    {
        // Cue, master cue and pad page live here, in the App; the command handlers tell it and the
        // controller adapter follows its events.
        var cueRouting = new CueRouting(core.Decks, masterCueOutput, _publisher);
        var performance = _performanceFactory.Build(core.Decks, core.Playback, options.Scratch, options.Magnetism, options.VocalClash,
            options.Transition, clock,
            core.ManualLoop, core.Memory, core.Magnalock, _crossfade);

        // Inspect mode is App state. Every command handler is registered through the gate, so while
        // Inspect is on the controller's and keyboard's commands are echoed (CommandReceived), not run;
        // MainUI, Faceplate and Bench commands always run. The interfaces know nothing about it.
        var inspectMode = new InspectMode(_publisher);
        var gatedRegistry = new InspectGatedCommandRegistry(_registry, inspectMode, _publisher,
            [InterfaceIds.Controller, InterfaceIds.Keyboard]);
        // SHIFT + PLAY / T: queue the paused deck onto the playing deck's next phrase line, or cancel it.
        // Behind Features.PhraseTransitions: off, nothing handles QueueTransition, so it does nothing.
        _handlersFactory.Register(gatedRegistry, _queryRegistry, core, cueRouting, inspectMode, performance.Platter, lifecycle,
            options.Feature.Value.PhraseTransitions ? performance.Transition : null);
        if (options.Feature.Value.PhraseTransitions)
            gatedRegistry.Register<ChangeTransitionSettings>(new ChangeTransitionSettingsCommandHandler(performance.TransitionSettings));
        // BEAT SYNC: tempo-match and phase-snap through the magnet.
        gatedRegistry.Register<SyncDeck>(performance.Magnet);
        // A BPM chosen on purpose: the deck takes it and the magnet lets it.
        gatedRegistry.Register<SetTempoBpm>(new SetTempoBpmHandler(core.Decks, performance.Magnet));
        // The magnet's link flips become a bus event (the chain icon between the decks follows it).
        _ = new MagnetLinkPublisher(performance.Magnet, _publisher);
        // Leaving Inspect releases any scratch touch it stranded.
        _subscriber.Subscribe<InspectModeChanged>(performance.Scratch);
        // While any deck plays, keep the GC out of blocking full collections: a track or stems loading on one deck must
        // not freeze the audio callback (and so the other, playing deck) for longer than its buffer.
        _subscriber.Subscribe<DeckPlayStateChanged>(new PlayingDecksGcLatency(new GcLatencyPolicy()));

        // The lights: the decks' sessions publish their state as events (they did so from construction, so
        // the adapter's subscribe replays a full picture), cue routing publishes its own, and the
        // controller adapter maps them all to LEDs.
        cueRouting.Start();
        var feedback = new ControllerFeedback(surface, _subscriber, new LoopLightBlinker(surface, clock));
        feedback.Subscribe();

        // Both input interfaces always send commands on the one bus; the gate above decides what happens
        // to them. The keyboard sends synchronously on the UI thread so Handled is set before the
        // view's key handling continues; the controller hops from the MIDI thread via the app thread.
        _controllerInputFactory.Create(surface, _sender, appThread, clock).Start();
        _keyboardInputFactory.Create(keyboard, _sender).Start();

        return new InputStack(performance, feedback);
    }
}
