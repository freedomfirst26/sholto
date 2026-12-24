namespace Sholto.Data.Transitions;

/// <summary>Where a phrase transition stands. <see cref="Idle"/>: none queued. <see cref="Armed"/>: queued,
/// waiting for the outgoing deck's phrase line. <see cref="PreRoll"/>: the incoming deck has started silently,
/// bars before the line. <see cref="Running"/>: past the line, between the IN and OUT markers, while the DJ mixes. <see cref="Done"/>,
/// <see cref="Cancelled"/> and <see cref="Refused"/> are the three endings.</summary>
public enum TransitionStage
{
    Idle,
    Armed,
    PreRoll,
    Running,
    Done,
    Cancelled,
    Refused,
}
