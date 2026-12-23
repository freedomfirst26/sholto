using Sholto.Data.Decks;
using Sholto.Data.Messaging;

namespace Sholto.Interface.Bench.LoadStall;

public interface IPlayingDecksGcLatencyFactory
{
    IEventHandler<DeckPlayStateChanged> Create(bool gcPolicyOff);
}
