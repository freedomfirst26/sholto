using Sholto.App.Audio.Decks;
using Sholto.Interface.Bench.Engines;

namespace Sholto.Interface.Bench.Headless;

/// <summary>
/// Wraps the engine's decks and remembers each <see cref="Deck"/> it
/// builds, in creation order. The view model only exposes typed ports, but Bench
/// is a composition root and still needs the concrete Deck for internal members
/// (<c>CurrentFilePath</c>, <c>StemsLoaded</c>) and for attaching it.
/// The deck session factory creates Deck1 first, then Deck2, so index 0 is Deck1.
/// </summary>
/// <param name="engine">The engine that builds each deck.</param>
public sealed class CapturingDeckFactory(IBenchEngine engine) : IDeckFactory
{
    private readonly List<Deck> _created = [];

    /// <summary>Every deck built so far, in creation order.</summary>
    public IReadOnlyList<Deck> Created => _created;

    public IDeckPorts Create()
    {
        var deck = engine.CreateDeck();
        _created.Add(deck);
        return new DeckPorts(deck);
    }
}
