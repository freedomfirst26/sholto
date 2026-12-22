using Sholto.Data.Messaging;

namespace Sholto.Interface.Mcp.Snapshot;

/// <summary>The snapshot, kept current from the bus's state events. Skeleton: it subscribes to nothing yet.</summary>
public sealed class AppSnapshot(IEventSubscriber subscriber, bool phraseTransitions) : IAppSnapshot, IAppSnapshotFeed
{
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly DeckSnapshot[] _decks = [new(0), new(1)];

    public MixSnapshot Mix { get; } = new() { PhraseTransitionsOn = phraseTransitions };

    public DeckSnapshot Deck(int deck) => _decks[deck];

    public void Start()
    {
    }

    public void Dispose()
    {
    }
}
