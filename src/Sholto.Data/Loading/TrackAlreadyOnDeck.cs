using Sholto.Data.Messaging;

namespace Sholto.Data.Loading;

/// <summary>A load asked for the track the deck already holds (or is still loading), so nothing was loaded and the deck was
/// left alone. Fact: not replayed. Raised instead of <see cref="LoadAccepted"/>, never with it.</summary>
/// <param name="Deck">The deck asked for.</param>
/// <param name="FilePath">The track's file path.</param>
public readonly record struct TrackAlreadyOnDeck(int Deck, string FilePath) : IEvent;
