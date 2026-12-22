using Sholto.Data.Messaging;
using Sholto.Data.Timing;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>Owns a phrase transition's timing: queue, silent pre-roll, the line, the window, and the endings. It
/// keeps its plan in bars, so a grid nudge or a jump on the outgoing deck moves it; the sound belongs to an
/// <see cref="ITransitionAutomation"/>. Runs on the app thread, ticked by the frame clock at order 5 (after the
/// performance tick at 0, before the meters).
/// <para>Handles <see cref="QueueTransition"/> (SHIFT + PLAY, T): queue its deck to come in on the other deck's next
/// phrase line, or cancel the transition already queued for it.</para></summary>
public interface ITransitionConductor : IFrameTickHandler, ICommandHandler<QueueTransition>
{
    /// <summary>Subscribe to the frame clock and publish the idle state.</summary>
    void Start();

    /// <summary>Where the transition stands now.</summary>
    TransitionStage Stage { get; }
}
