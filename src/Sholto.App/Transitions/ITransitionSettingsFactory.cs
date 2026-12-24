using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

public interface ITransitionSettingsFactory
{
    /// <summary>The settings a transition has until the DJ changes them.</summary>
    TransitionSettings Create();
}
