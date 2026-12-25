using Microsoft.Extensions.Options;
using Sholto.App;
using Sholto.App.Commands;
using Sholto.App.Decks;
using Sholto.App.Decks.Readiness;
using Sholto.App.Lifecycle;
using Sholto.App.Mixer;
using Sholto.App.Performance;
using Sholto.App.Transitions;
using Sholto.App.VocalClash;
using Sholto.Data.Messaging;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;
using Sholto.Interface.Bench.Controller;
using Sholto.Interface.Controller;
using Sholto.Interface.Controller.Gestures;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Bench.Headless;

/// <summary>Constructs the performance buckets and registers every command handler over the headless
/// core, installs the Inspect gate in front of every handler, wires the controller input and its LED
/// adapter to a scripted surface. The same steps as the app's <c>InputStackFactory</c> in MainUI, minus
/// the keyboard: Bench references no UI toolkit, so it cannot use that one. Bench has no database, audio
/// device or pickers, so the lifecycle is the do-nothing one and master cue goes nowhere.</summary>
public sealed class HeadlessInputStackFactory(
    IEventPublisher publisher,
    IEventSubscriber subscriber,
    ICommandRegistry registry,
    IQueryRegistry queryRegistry,
    ICommandSender sender,
    ICommandHandlersFactory handlersFactory,
    IPerformanceFactory performanceFactory,
    IControllerInputFactory controllerInputFactory,
    IOptions<ScratchOptions> scratch,
    IOptions<MagnetismOptions> magnetism,
    IMasterCueOutput masterCueOutput,
    IAppLifecycle lifecycle) : IHeadlessInputStackFactory
{
    private readonly IEventPublisher _publisher = publisher;
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly ICommandRegistry _registry = registry;
    private readonly IQueryRegistry _queryRegistry = queryRegistry;
    private readonly ICommandSender _sender = sender;
    private readonly ICommandHandlersFactory _handlersFactory = handlersFactory;
    private readonly IPerformanceFactory _performanceFactory = performanceFactory;
    private readonly IControllerInputFactory _controllerInputFactory = controllerInputFactory;
    private readonly IOptions<ScratchOptions> _scratch = scratch;
    private readonly IOptions<MagnetismOptions> _magnetism = magnetism;
    private readonly IMasterCueOutput _masterCueOutput = masterCueOutput;
    private readonly IAppLifecycle _lifecycle = lifecycle;

    public PerformanceStack Build(CoreStack core, GestureHost gestures, IAppThread appThread)
    {
        var cueRouting = new CueRouting(core.Decks, _masterCueOutput, _publisher);
        var performance = _performanceFactory.Build(core.Decks, core.Playback, _scratch, _magnetism, Options.Create(new VocalClashOptions()),
            Options.Create(new TransitionOptions()), gestures.Clock,
            core.ManualLoop, core.Memory, core.Magnalock);

        // Inspect is App state; Bench commands always run (only Controller/Keyboard are gated), but the
        // handlers are registered through the same gates the app uses.
        var inspectMode = new InspectMode(_publisher);
        var gatedRegistry = new ReadinessGatedCommandRegistry(
            new InspectGatedCommandRegistry(_registry, inspectMode, _publisher, [InterfaceIds.Controller, InterfaceIds.Keyboard]),
            new DeckReadiness(core.Decks, _publisher), new DeckCommandPolicies());
        _handlersFactory.Register(gatedRegistry, _queryRegistry, core, cueRouting, inspectMode, performance.Platter, _lifecycle, performance.Transition,
            setPlayer: null);
        gatedRegistry.Register<ChangeTransitionSettings>(new ChangeTransitionSettingsCommandHandler(performance.TransitionSettings));
        _ = new MagnetLinkPublisher(performance.Magnet, _publisher);

        cueRouting.Start();
        var feedback = new ControllerFeedback(gestures.Surface, _subscriber, new LoopLightBlinker(gestures.Surface, gestures.Clock));
        feedback.Subscribe();

        var controllerInput = _controllerInputFactory.Create(gestures.Surface, _sender, appThread, gestures.Clock);
        controllerInput.Start();
        _subscriber.Subscribe<InspectModeChanged>(controllerInput);

        gestures.Start(performance);
        return performance;
    }
}
