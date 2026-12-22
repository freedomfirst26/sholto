using Sholto.App.Decks;

namespace Sholto.App.Transitions;

public interface ITakeOverWatch
{
    double CueSec { get; }

    void Baseline(TransitionPlan plan);

    bool TookOver(TransitionPlan plan, bool started);

    bool HoldsQueuedTrack(IDeckSession incoming);
}
