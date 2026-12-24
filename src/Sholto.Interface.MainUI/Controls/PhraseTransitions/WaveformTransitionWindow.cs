using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.Controls.PhraseTransitions;

/// <summary>One deck's view of a phrase transition, in this deck's track seconds: <paramref name="LineSec"/> is the
/// phrase line (where the outgoing deck leaves, or where the incoming deck comes in), <paramref name="EndSec"/> the end of
/// the transition window (equal to the line when the window has no length). <paramref name="BarsToGo"/> and
/// <paramref name="BeatsToGo"/> are the countdown from <c>TransitionChanged</c>; <paramref name="IsOutgoing"/> is true on
/// the deck that is playing out. <paramref name="Shape"/> and <paramref name="LengthBars"/> give the level lines drawn while
/// mixing, and <paramref name="OutgoingDeck"/> (0 or 1) which deck's colour goes down.</summary>
public sealed record WaveformTransitionWindow(
    TransitionStage Stage, double LineSec, double EndSec, int BarsToGo, int BeatsToGo, bool IsOutgoing,
    TransitionShape Shape = TransitionShape.Blend, int LengthBars = 0, int OutgoingDeck = 0);
