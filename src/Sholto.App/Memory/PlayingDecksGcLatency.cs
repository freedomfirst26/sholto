using Sholto.Data.Decks;
using Sholto.Data.Messaging;

namespace Sholto.App.Memory;

/// <summary>Follows every deck's transport and keeps the GC in its low-latency mode while at least one deck plays
/// (<see cref="PlayPhase.Playing"/> or <see cref="PlayPhase.Ending"/>), so loading a track or switching to stems on one deck
/// does not trigger a blocking collection that stalls the other deck's audio. Runs on the app thread.</summary>
public sealed class PlayingDecksGcLatency(IGcLatencyPolicy policy) : IEventHandler<DeckPlayStateChanged>
{
    private readonly IGcLatencyPolicy _policy = policy;
    private readonly HashSet<int> _playing = [];

    /// <summary>True while at least one deck is playing.</summary>
    public bool AnyPlaying => _playing.Count > 0;

    /// <inheritdoc/>
    public void Handle(in DeckPlayStateChanged e)
    {
        bool wasPlaying = AnyPlaying;
        if (e.Phase == PlayPhase.Stopped) _playing.Remove(e.Deck);
        else _playing.Add(e.Deck);

        if (!wasPlaying && AnyPlaying) _policy.EnterPlaying();
        else if (wasPlaying && !AnyPlaying) _policy.LeavePlaying();
    }
}
