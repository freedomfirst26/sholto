using Sholto.App.Transitions;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Decks.MemoryCues;

internal sealed class IdleTransitionConductor : ITransitionConductor
{
    public TransitionStage Stage => TransitionStage.Idle;

    public TransitionRefusal Why => TransitionRefusal.None;

    public void Start() { }

    public void Arm(int toDeck, PlannedJoin join) { }

    public void Cancel(int toDeck) { }

    public void Handle(in QueueTransition command) { }

    public void OnFrame(DateTime now) { }
}
