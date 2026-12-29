using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Gestures;

/// <summary>Every control of the controller that is down right now and does something for as long as it is: SHIFT, a hand on a
/// platter, CUE, a hot-cue pad, a held pad effect, the browse knob. It is kept as the release each of them still owes, so letting go of all of
/// them (the cable came out, the guide opened) is playing those releases back, the same way they would have arrived.
/// App thread only.</summary>
internal sealed class HeldControls
{
    private readonly List<ControllerEvent> _owed = [];

    /// <summary>Follow one event. False for the release of a control that is not down: it was let go already (or its press meant
    /// something else, as SHIFT + pad does), so it must do nothing.</summary>
    public bool Follow(ControllerEvent evt)
    {
        if (ReleaseOf(evt) is not { } release) return true;
        if (!IsPress(evt)) return _owed.Remove(release);
        if (!_owed.Contains(release)) _owed.Add(release);   // some firmwares retransmit NoteOn
        return true;
    }

    /// <summary>The releases still owed, last pressed first; nothing is held afterwards.</summary>
    public IReadOnlyList<ControllerEvent> LetGo()
    {
        if (_owed.Count == 0) return [];
        ControllerEvent[] releases = [.. _owed];
        Array.Reverse(releases);
        _owed.Clear();
        return releases;
    }

    /// <summary>The release that ends what this event starts or ends, or null for a control that is not held. A unit may send the
    /// release of a control as a shifted one, when SHIFT went down in between: it is the same control, so it is named unshifted.</summary>
    private ControllerEvent? ReleaseOf(ControllerEvent evt) => evt switch
    {
        ControllerEvent.DeckShift e => e with { Pressed = false },
        ControllerEvent.JogTouch e => e with { Touching = false },
        ControllerEvent.TransportCuePressed { Pressed: true, Shifted: true } => null,   // restarts the track, once
        ControllerEvent.TransportCuePressed e => e with { Pressed = false, Shifted = false },
        ControllerEvent.HotCuePad { Pressed: true, Shifted: true } => null,             // deletes the cue, once
        ControllerEvent.HotCuePad e => e with { Pressed = false, Shifted = false },
        ControllerEvent.EchoHold e => e with { Pressed = false },
        ControllerEvent.RollHold e => e with { Pressed = false },
        ControllerEvent.CrushHold e => e with { Pressed = false },
        ControllerEvent.TransHold e => e with { Pressed = false },
        ControllerEvent.ReverbHold e => e with { Pressed = false },
        ControllerEvent.FlangerHold e => e with { Pressed = false },
        ControllerEvent.FilterHold e => e with { Pressed = false },
        ControllerEvent.BrowsePressed or ControllerEvent.BrowseReleased => new ControllerEvent.BrowseReleased(),
        _ => null,
    };

    private bool IsPress(ControllerEvent evt) => evt switch
    {
        ControllerEvent.DeckShift e => e.Pressed,
        ControllerEvent.JogTouch e => e.Touching,
        ControllerEvent.TransportCuePressed e => e.Pressed,
        ControllerEvent.HotCuePad e => e.Pressed,
        ControllerEvent.EchoHold e => e.Pressed,
        ControllerEvent.RollHold e => e.Pressed,
        ControllerEvent.CrushHold e => e.Pressed,
        ControllerEvent.TransHold e => e.Pressed,
        ControllerEvent.ReverbHold e => e.Pressed,
        ControllerEvent.FlangerHold e => e.Pressed,
        ControllerEvent.FilterHold e => e.Pressed,
        _ => evt is ControllerEvent.BrowsePressed,
    };
}
