using Sholto.Data.Messaging;

namespace Sholto.Data.Mixer;

/// <summary>A deck's EQ, filter and trim, whoever set them last: a knob on the controller, an assistant, or a track load.
/// State, one slot per deck, published once for each real change.
/// <para>These are the settings the deck plays with, not where the controller's knobs point: the controller reports a knob
/// only when it moves. A deck starts, and plays, with everything at the centre. Beginning a load puts the EQ and the filter
/// back there and keeps the trim; emptying a deck changes nothing. What automation takes away on top is not in here.</para>
/// The channel fader is on <see cref="Sholto.Data.Decks.DeckMixChanged"/>, the stems on
/// <see cref="Sholto.Data.Stems.StemLevelChanged"/>, auto gain on <see cref="DeckAutoGainChanged"/>.</summary>
/// <param name="Deck">0 for deck 1, 1 for deck 2.</param>
/// <param name="Low">The low EQ band, 0 to 1 as in <see cref="SetEq"/>: 0 cuts it fully, 0.5 is flat.</param>
/// <param name="Mid">The mid EQ band, as <paramref name="Low"/>.</param>
/// <param name="High">The high EQ band, as <paramref name="Low"/>.</param>
/// <param name="Filter">The filter, 0 to 1 as in <see cref="SetFilter"/>: 0.5 is off.</param>
/// <param name="Trim">The trim, 0 to 1 as in <see cref="SetTrim"/>: 0.5 is unity.</param>
public readonly record struct DeckChannelChanged(int Deck, double Low, double Mid, double High, double Filter, double Trim) : IStateEvent
{
    public int Slot => Deck;
}
