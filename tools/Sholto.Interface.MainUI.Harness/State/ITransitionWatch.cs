using Sholto.Data.Transitions;

namespace Sholto.Interface.MainUI.Harness.State;

public interface ITransitionWatch
{
    TransitionChanged? Latest { get; }

    IReadOnlyList<TransitionStage> Stages { get; }

    /// <summary>The last settings published, or null before any.</summary>
    TransitionSettingsChanged? Settings { get; }
}
