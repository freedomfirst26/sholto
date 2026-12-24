using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.Controls.PhraseTransitions;

/// <summary>One deck's view of a phrase transition, in this deck's track seconds: <paramref name="LineSec"/> is the IN marker
/// (the phrase line the incoming deck starts on) and <paramref name="EndSec"/> the OUT marker (by when the mix should be
/// done). <paramref name="BarsToGo"/> and <paramref name="BeatsToGo"/> are the countdown from <c>TransitionChanged</c>, to IN
/// while queued and to OUT while Running; <paramref name="IsOutgoing"/> is true on the deck that is playing out.
/// <paramref name="ShowCountdown"/> is false for a set list's planned join that the DJ has not queued: the two markers, no count.</summary>
public sealed record WaveformTransitionWindow(
    TransitionStage Stage, double LineSec, double EndSec, int BarsToGo, int BeatsToGo, bool IsOutgoing,
    bool ShowCountdown = true);
