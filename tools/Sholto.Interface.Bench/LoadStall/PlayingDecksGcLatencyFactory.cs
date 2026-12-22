using Sholto.App.Memory;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;

namespace Sholto.Interface.Bench.LoadStall;

public sealed class PlayingDecksGcLatencyFactory(IGcLatencyPolicy policy, IGcLatencyPolicy offPolicy) : IPlayingDecksGcLatencyFactory
{
    private readonly IGcLatencyPolicy _policy = policy;
    private readonly IGcLatencyPolicy _offPolicy = offPolicy;

    public IEventHandler<DeckPlayStateChanged> Create(bool gcPolicyOff) =>
        new PlayingDecksGcLatency(gcPolicyOff ? _offPolicy : _policy);
}
