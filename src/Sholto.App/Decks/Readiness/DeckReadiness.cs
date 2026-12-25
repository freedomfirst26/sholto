using Sholto.Data.Decks;
using Sholto.Data.Messaging;

namespace Sholto.App.Decks.Readiness;

/// <summary>See <see cref="IDeckReadiness"/>.</summary>
public sealed class DeckReadiness(IDecks decks, IEventPublisher publisher) : IDeckReadiness
{
    private readonly IDecks _decks = decks;
    private readonly IEventPublisher _publisher = publisher;

    public bool Admit(int deck, DeckCommandPolicy policy)
    {
        // A command for no deck in particular, or for one that does not exist, is its handler's to resolve.
        if (policy == DeckCommandPolicy.Always || (uint)deck >= IDecks.Count) return true;
        var session = _decks.DeckFor(deck);
        if (Allows(session, policy)) return true;
        if (policy != DeckCommandPolicy.WhileHeard) _publisher.Publish(new DeckNotReady(deck, WhyNot(session.Contents)));
        return false;
    }

    private bool Allows(IDeckSession session, DeckCommandPolicy policy) => policy switch
    {
        DeckCommandPolicy.Remember => session.Contents is not (DeckContents.Empty or DeckContents.Failed),
        DeckCommandPolicy.WhileHeard => session.Contents == DeckContents.Loaded
            || (session.Contents == DeckContents.LoadingOverOld && session.Loading.IsPlaying),
        DeckCommandPolicy.NeedsTrack => session.Contents == DeckContents.Loaded,
        DeckCommandPolicy.NeedsStems => session.Contents == DeckContents.Loaded && session.HasStems,
        _ => true,
    };

    private DeckNotReadyReason WhyNot(DeckContents contents) => contents switch
    {
        DeckContents.Empty => DeckNotReadyReason.Empty,
        DeckContents.Failed => DeckNotReadyReason.LoadFailed,
        DeckContents.Loaded => DeckNotReadyReason.NoStems,
        _ => DeckNotReadyReason.Loading,
    };
}
