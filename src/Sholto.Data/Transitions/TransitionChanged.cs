using Sholto.Data.Messaging;

namespace Sholto.Data.Transitions;

/// <summary>The phrase transition's state. State, a singleton (slot 0): there is at most one transition.
/// <para><paramref name="FromDeck"/> is the outgoing (playing) deck and <paramref name="ToDeck"/> the incoming one;
/// both are <c>-1</c> while <see cref="TransitionStage.Idle"/>. <paramref name="FromBar"/> is the outgoing deck's
/// phrase line, the IN marker, and <paramref name="ToBar"/> the incoming deck's bar that lands on it.
/// <paramref name="LengthBars"/> is how many bars later the OUT marker is, by when the DJ should have finished the mix;
/// 0 once the transition is over. <paramref name="AutoLengthBars"/> is the length <see cref="TransitionLength.Auto"/>
/// gives this transition, whether or not it is the one in use; 0 when none is under way.</para>
/// <para><paramref name="BarsToGo"/> counts to the IN marker while Armed or PreRoll (<c>ceil(FromBar - outgoing bar)</c>)
/// and to the OUT marker while Running. <paramref name="BeatsToGo"/> is the beats left when
/// <paramref name="BarsToGo"/> is 1, else 0. <paramref name="FlashOn"/> is the blink phase for the PLAY lamp and
/// the chip. <paramref name="Why"/> says why it was refused, <see cref="TransitionRefusal.None"/> otherwise.</para></summary>
public readonly record struct TransitionChanged(
    TransitionStage Stage,
    int FromDeck,
    int ToDeck,
    int FromBar,
    int ToBar,
    int LengthBars,
    int BarsToGo,
    int BeatsToGo,
    bool FlashOn,
    TransitionRefusal Why,
    int AutoLengthBars = 0) : IStateEvent
{
    public int Slot => 0;
}
