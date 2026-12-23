using Sholto.Data.Messaging;
using Sholto.Data.Tutorial;

namespace Sholto.App.Tests.TestDoubles;

/// <summary>Stands in for the App's tutorial progress store, which the host registers on the bus itself (beside the
/// hint counter), not <see cref="CommandHandlersFactory"/>. Drops every save.</summary>
internal sealed class NullTutorialProgressSaver : ICommandHandler<SaveTutorialProgress>
{
    public void Handle(in SaveTutorialProgress command)
    {
    }
}
