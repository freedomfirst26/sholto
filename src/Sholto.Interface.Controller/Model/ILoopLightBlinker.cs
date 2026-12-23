using Sholto.Data.Loops;

namespace Sholto.Interface.Controller.Model;

public interface ILoopLightBlinker
{
    void Start();

    void Stop();

    void SetLoop(int deck, bool active);

    void SetEdit(int deck, bool loopInPending, LoopEdge adjusting);

    void Reapply(int deck);
}
