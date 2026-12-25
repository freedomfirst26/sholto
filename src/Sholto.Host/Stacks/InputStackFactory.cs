using Sholto.Data.Decks;
using Sholto.Data.Loading;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;
using Sholto.Interface.Controller;
using Sholto.App;
using Sholto.App.Commands;
using Sholto.App.Decks.Readiness;
using Sholto.App.Lifecycle;
using Sholto.App.Memory;
using Sholto.App.Mixer;
using Sholto.App.Performance;
using Sholto.App.SetLists;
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
    ISetPlayerFactory setPlayerFactory,
    ILogFactory logs) : IInputStackFactory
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
    private readonly ISetPlayerFactory _setPlayerFactory = setPlayerFactory;
    private readonly ILogFactory _logs = logs;

    public InputStack Build(IControlSurface surface, CoreStack core, IKeyboard keyboard,
        SholtoOptions options, IFrameClock clock, IAppThread appThread, IMasterCueOutput masterCueOutput,
        IAppLifecycle lifecycle)
    {
        // Cue, master cue and pad page live here, in the App; the command handlers tell it and the
        // controller adapter follows its events.
        var cueRouting = new CueRouting(core.Decks, masterCueOutput, _publisher);
        var performance = _performanceFactory.Build(core.Decks, core.Playback, options.Scratch, options.Magnetism, options.VocalClash,
            options.Transition, clock,
            core.ManualLoop, core.Memory, core.Magnalock);

        // Every command handler is registered through two gates. Inspect mode is App state: while it is on the
        // controller's and keyboard's commands are echoed (CommandReceived), not run; MainUI, Faceplate and Bench
        // commands always run. The interfaces know nothing about it. Behind it, a deck command runs only when its deck is
        // ready for it (DeckCommandPolicies says what each one needs).
        var inspectMode = new InspectMode(_publisher);
        var gatedRegistry = new ReadinessGatedCommandRegistry(
            new InspectGatedCommandRegistry(_registry, inspectMode, _publisher, [InterfaceIds.Controller, InterfaceIds.Keyboard]),
            new DeckReadiness(core.Decks, _publisher), new DeckCommandPolicies());
        // A followed set hands its joins to the phrase transition, so it needs that switched on too; building a set does not.
        var setPlayer = core.SetLists is { } setLists && options.Feature.Value.PhraseTransitions
            ? _setPlayerFactory.Create(core.Decks, performance.PlannedJoins, core.Loader, setLists.Reader, clock, _publisher, options.SetList, _logs)
            : null;
        if (setPlayer is not null)
        {
            _subscriber.Subscribe<SetListsChanged>(setPlayer);
            _subscriber.Subscribe<TrackLoadFailed>(setPlayer);
            _subscriber.Subscribe<TransitionChanged>(setPlayer);
        }
        // SHIFT + PLAY / T: queue the paused deck onto the playing deck's next phrase line, or cancel it.
        // Behind Features.PhraseTransitions: off, nothing handles QueueTransition, so it does nothing.
        _handlersFactory.Register(gatedRegistry, _queryRegistry, core, cueRouting, inspectMode, performance.Platter, lifecycle,
            options.Feature.Value.PhraseTransitions ? performance.Transition : null, setPlayer);
        if (options.Feature.Value.PhraseTransitions)
            gatedRegistry.Register<ChangeTransitionSettings>(new ChangeTransitionSettingsCommandHandler(performance.TransitionSettings));
        // BEAT SYNC: tempo-match and phase-snap through the magnet.
        gatedRegistry.Register<SyncDeck>(performance.Magnet);
        // A BPM chosen on purpose: the deck takes it and the magnet lets it.
        gatedRegistry.Register<SetTempoBpm>(new SetTempoBpmHandler(core.Decks, performance.Magnet));
        // The magnet's link flips become a bus event (the chain icon between the decks follows it).
        _ = new MagnetLinkPublisher(performance.Magnet, _publisher);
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
        var controllerInput = _controllerInputFactory.Create(surface, _sender, appThread, clock);
        controllerInput.Start();
        // Opening the guide lets go of every control the DJ is holding: its real release would only be explained, not run.
        _subscriber.Subscribe<InspectModeChanged>(controllerInput);
        _keyboardInputFactory.Create(keyboard, _sender).Start();

        return new InputStack(performance, feedback, setPlayer);
    }
}
