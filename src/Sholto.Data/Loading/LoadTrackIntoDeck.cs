using Sholto.Data.Messaging;

namespace Sholto.Data.Loading;

/// <summary>Load a library track, named by its file path, into a deck. A playing deck is replaced only when
/// <see cref="ReplacePlaying"/> is true; otherwise the load guard answers as it does for LOAD.</summary>
public readonly record struct LoadTrackIntoDeck(int Deck, string FilePath, bool ReplacePlaying, Origin Origin) : ICommand;
