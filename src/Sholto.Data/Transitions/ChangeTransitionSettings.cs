using Sholto.Data.Messaging;

namespace Sholto.Data.Transitions;

/// <summary>Set how the queued phrase transition sounds. Ignored from the phrase line until the transition is over.
/// Command (Apply in the transition editor).</summary>
public readonly record struct ChangeTransitionSettings(TransitionSettings Settings, Origin Origin) : ICommand;
