using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>The physical tempo fader is now here: 0 to 1 with 0.5 neutral. Only a control that has a fader sends it, because
/// soft takeover ignores it until the fader crosses the deck's tempo. To choose a BPM, send <see cref="SetTempoBpm"/>.</summary>
public readonly record struct SetTempo(int Deck, double Position, Origin Origin) : IDeckCommand;
