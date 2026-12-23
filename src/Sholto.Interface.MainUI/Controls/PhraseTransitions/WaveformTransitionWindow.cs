using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.Controls.PhraseTransitions;

/// <summary>One deck's view of a phrase transition, in this deck's track seconds: <paramref name="LineSec"/> is the
/// phrase line (where the outgoing deck leaves, or where the incoming deck comes in), <paramref name="EndSec"/> the end of
/// the transition window (equal to the line when the window has no length). <paramref name="BarsToGo"/> and
/// <paramref name="BeatsToGo"/> are the countdown from <c>TransitionChanged</c>; <paramref name="IsOutgoing"/> is true on
/// the deck that is playing out. <paramref name="ShowCountdown"/> is false for a set's planned join that is not armed yet: the
/// line and the window only.</summary>
public sealed record WaveformTransitionWindow(
    TransitionStage Stage, double LineSec, double EndSec, int BarsToGo, int BeatsToGo, bool IsOutgoing,
    bool ShowCountdown = true);
