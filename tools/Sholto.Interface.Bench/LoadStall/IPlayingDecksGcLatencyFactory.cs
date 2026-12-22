using Sholto.Data;

namespace Sholto.Interface.Bench.LoadStall;

public interface IPlayingDecksGcLatencyFactory
{
    IEventHandler<DeckPlayStateChanged> Create(bool gcPolicyOff);
}
