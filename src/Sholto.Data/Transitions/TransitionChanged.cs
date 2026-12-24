using Sholto.Data.Messaging;

namespace Sholto.Data.Transitions;

/// <summary>The phrase transition's state. State, a singleton (slot 0): there is at most one transition.
/// <para><paramref name="FromDeck"/> is the outgoing (playing) deck and <paramref name="ToDeck"/> the incoming one;
/// both are <c>-1</c> while <see cref="TransitionStage.Idle"/>. <paramref name="FromBar"/> is the outgoing deck's
/// phrase line and <paramref name="ToBar"/> the incoming deck's bar that lands on it. <paramref name="LengthBars"/>
/// is the transition window's length in bars: 0 for a cut, and once the transition is over.</para>
/// <para><paramref name="BarsToGo"/> is <c>ceil(FromBar - outgoing bar)</c> while Armed or PreRoll, and the bars
/// left in the window while Running. <paramref name="BeatsToGo"/> is the beats left when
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
    TransitionRefusal Why) : IStateEvent
{
    public int Slot => 0;
}
