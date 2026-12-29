using Sholto.Data.Messaging;

namespace Sholto.Data.Loading;

/// <summary>Load a library track, named by its file path, into a deck. A playing deck is replaced only when
/// <see cref="ReplacePlaying"/> is true; otherwise the load guard answers as it does for LOAD.</summary>
/// <param name="Reload">Load it afresh even when the deck already holds this track; without it such a deck is left as it is.</param>
public readonly record struct LoadTrackIntoDeck(int Deck, string FilePath, bool ReplacePlaying, Origin Origin, bool Reload = false) : IDeckCommand;
