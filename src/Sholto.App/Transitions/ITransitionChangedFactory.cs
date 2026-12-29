using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

public interface ITransitionChangedFactory
{
    TransitionChanged CreateIdle();

    TransitionChanged CreateRefused(int toDeck, TransitionRefusal why);

    TransitionChanged Create(TransitionStage stage, TransitionPlan plan, int lengthBars, int autoLengthBars);
}
