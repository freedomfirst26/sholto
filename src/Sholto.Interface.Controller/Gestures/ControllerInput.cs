using System.Collections.Concurrent;
using Sholto.Data.Surface;
using Sholto.Data.Timing;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Gestures;

/// <summary>The controller's input half. A surface event may arrive on the MIDI thread; it is queued and
/// one drain is posted onto the app thread (no closure per event). On the app thread the recognizer
/// resolves it to a gesture, which the translator turns into a command and sends. The recognizer's
/// hold timer is ticked on the frame clock at an interface order, after the App core, as the old
/// orchestrator-then-recognizer tick was. It always sends: whether a command runs or is only echoed
/// (the guide is open) is the App's Inspect gate, not this interface's business. When the device drops out, and when the guide
/// opens, everything still held is let go here (<see cref="HeldControls"/>): its real release will never arrive, or never act.</summary>
internal sealed class ControllerInput(
    IControlSurface surface,
    IGestureRecognizer recognizer,
    IGestureCommandTranslator translator,
    IAppThread appThread,
    IFrameClock clock) : IControllerInput, IFrameTickHandler
{
    /// <summary>Interface order on the frame clock (the App core is 0..99).</summary>
    public const int FrameOrder = 100;

    private readonly IControlSurface _surface = surface;
    private readonly IGestureRecognizer _recognizer = recognizer;
    private readonly IGestureCommandTranslator _translator = translator;
    private readonly IAppThread _appThread = appThread;
    private readonly IFrameClock _clock = clock;
    // A null is the device dropping out, kept in order with the events around it.
    private readonly ConcurrentQueue<ControllerEvent?> _pending = new();
    private readonly HeldControls _held = new();
    private Action? _drain;

    public void Start()
    {
        _drain = Drain;
        _surface.Action += OnSurfaceEvent;
        _surface.ConnectionChanged += OnConnectionChanged;
        _clock.Subscribe(this, FrameOrder);
    }

    public void OnFrame(DateTime now)
    {
        var due = _recognizer.Tick(now);
        for (var i = 0; i < due.Count; i++) Route(due[i]);
    }

    private void OnSurfaceEvent(ControllerEvent evt) => Enqueue(evt);

    private void OnConnectionChanged(bool connected)
    {
        if (!connected) Enqueue(null);
    }

    private void Enqueue(ControllerEvent? evt)
    {
        _pending.Enqueue(evt);
        _appThread.Post(_drain!);
    }

    /// <summary>The guide opened: let go of everything, so nothing stays on behind it. Closing it needs nothing.</summary>
    public void Handle(in InspectModeChanged e)
    {
        if (e.On) LetGo();
    }

    private void LetGo()
    {
        foreach (var release in _held.LetGo())
        {
            var gesture = _recognizer.Recognize(release, _clock.Now);
            // A browse press that is taken away was not a short press either.
            if (gesture is { } g && release is not ControllerEvent.BrowseReleased) Route(g);
        }
    }

    private void Drain()
    {
        while (_pending.TryDequeue(out var evt))
        {
            if (evt is null) LetGo();
            else Resolve(evt);
        }
    }

    private void Resolve(ControllerEvent evt)
    {
        if (!_held.Follow(evt)) return;
        var gesture = _recognizer.Recognize(evt, _clock.Now);
        if (gesture is { } g) Route(g);
    }

    private void Route(in Gesture gesture) => _translator.Translate(gesture);
}
