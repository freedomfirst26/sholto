using Sholto.App.Transitions;

namespace Sholto.App.Decks.MemoryCues;

/// <summary>Engages a track's active saved loop when playback reaches it: on each frame, for a deck that is playing
/// with no loop running, a playhead that crossed the active loop's start going forward (and is still before its
/// end) engages it. Never on a deck in a queued or running phrase transition. Ticked by the frame clock at order 51.</summary>
public interface IActiveLoopArming
{
    /// <summary>The phrase transition is up: from now on no active loop engages while a transition is queued or
    /// running (a loop would break the magnet lock and cancel it). Until then nothing is gated.</summary>
    void AttachTransitions(ITransitionConductor transitions);
}
