using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Controls.PhraseTransitions;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>Turns the App's phrase-transition state into one deck's window on its waveform and minimap.</summary>
public interface ITransitionWindowFactory
{
    /// <summary>Null unless the transition is Armed, PreRoll or Running and <paramref name="deck"/> is its
    /// <c>FromDeck</c> or <c>ToDeck</c> (and the deck has a bar grid). The line sits on <c>FromBar</c> (outgoing) or
    /// <c>ToBar</c> (incoming); the end is the line plus <c>LengthBars</c>.</summary>
    WaveformTransitionWindow? Create(TransitionChanged t, TransitionShape shape, int deck, DeckBarClock clock);
}
