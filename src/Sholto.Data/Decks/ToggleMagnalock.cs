using Sholto.Data.Messaging;

namespace Sholto.Data.Decks;

/// <summary>Flip Magnalock, the automatic beat-snap between the decks. Off, nothing snaps, holds or glows by itself and
/// only BEAT SYNC (<see cref="SyncDeck"/>) locks the decks. The App remembers it for the next launch and answers with
/// <see cref="MagnalockChanged"/>.</summary>
public readonly record struct ToggleMagnalock(Origin Origin) : ICommand;
