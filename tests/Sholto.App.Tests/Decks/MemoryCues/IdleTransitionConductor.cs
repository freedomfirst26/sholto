using Sholto.App.Transitions;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.Decks.MemoryCues;

internal sealed class IdleTransitionConductor : ITransitionConductor
{
    public TransitionStage Stage => TransitionStage.Idle;

    public void Start() { }

    public void Handle(in QueueTransition command) { }

    public void OnFrame(DateTime now) { }
}
