using Sholto.Data.Transitions;
using Sholto.Interface.MainUI.Controls.PhraseTransitions;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>Turns the App's phrase-transition state into one deck's window on its waveform and minimap.</summary>
public interface ITransitionWindowFactory
{
    /// <summary>The playing set's next join, or the one the decks hold of the set on screen, changed, so a deck should ask for its window again.</summary>
    event Action? Changed;

    /// <summary>Null unless the transition is Armed, PreRoll or Running and <paramref name="deck"/> is its
    /// <c>FromDeck</c> or <c>ToDeck</c> (and the deck has a bar grid). The line sits on <c>FromBar</c> (outgoing) or
    /// <c>ToBar</c> (incoming); the end is the line plus <c>LengthBars</c>. With no transition under way it is the playing
    /// set's next join, from the moment that is planned, and with no set playing the join of the set on screen whose two songs
    /// are on the decks.</summary>
    WaveformTransitionWindow? Create(TransitionChanged t, int deck, DeckBarClock clock);
}
