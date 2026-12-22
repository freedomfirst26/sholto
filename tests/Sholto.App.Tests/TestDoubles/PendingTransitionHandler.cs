using Sholto.Data.Messaging;
using Sholto.Data.Transitions;

namespace Sholto.App.Tests.TestDoubles;

/// <summary>Stands in for the phrase transition's <see cref="QueueTransition"/> handler, which the host's input
/// stack registers once the conductor exists (phrase transitions plan, Task 9). Drops every command. When Task 9
/// lands, register the real handler in <see cref="CommandHandlersFactoryTests"/> the way BEAT SYNC's is, and
/// delete this.</summary>
internal sealed class PendingTransitionHandler : ICommandHandler<QueueTransition>
{
    public void Handle(in QueueTransition command)
    {
    }
}
