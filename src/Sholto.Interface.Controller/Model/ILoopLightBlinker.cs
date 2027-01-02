using Sholto.Data.Loops;

namespace Sholto.Interface.Controller.Model;

public interface ILoopLightBlinker
{
    void Start();

    void Stop();

    void SetLoop(int deck, bool active);

    void SetEdit(int deck, bool loopInPending, LoopEdge adjusting);

    /// <summary>Tell the lights whether the deck is playing: while it is and no loop is showing, the
    /// IN, OUT and BEAT SYNC lights flash in sequence.</summary>
    void SetPlaying(int deck, bool playing);

    void Reapply(int deck);
}
