using Sholto.Data.Messaging;

namespace Sholto.Data.PadEffects;

/// <summary>Halve (<see cref="Steps"/> = -1) or double (+1) the beat length of the pad effect held now or held last (BEAT
/// ◀ ▶). <see cref="Deck"/> -1 means the deck it was held on, since the BEAT arrows are shared by both decks.</summary>
public readonly record struct ChangePadEffectLength(int Deck, int Steps, Origin Origin) : IDeckCommand;
