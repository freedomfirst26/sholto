using Sholto.Data.Messaging;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>Executes <see cref="QueueTransition"/> (SHIFT + PLAY, T) through the transition conductor.</summary>
public sealed class QueueTransitionCommandHandler(ITransitionConductor conductor) : ICommandHandler<QueueTransition>
{
    private readonly ITransitionConductor _conductor = conductor;

    public void Handle(in QueueTransition command) => _conductor.Toggle(command.ToDeck);
}
