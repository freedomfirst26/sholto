using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>Play <see cref="Deck"/> at <see cref="Bpm"/>, wherever its tempo fader is (clamped to the deck's tempo range).
/// A deck following a lock lets go of it. For the physical fader's own reading, see <see cref="SetTempo"/>.</summary>
public readonly record struct SetTempoBpm(int Deck, double Bpm, Origin Origin) : IDeckCommand;
