using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>Stands in for the Key lock command handlers until <see cref="CommandHandlersFactory"/> registers the
/// real ones (Key lock plan, Task 5). Drops every command. Delete it, and its two registrations in
/// <see cref="CommandHandlersFactoryTests"/>, once the factory registers <see cref="SetKeyLock"/> and
/// <see cref="ToggleKeyLock"/>.</summary>
internal sealed class PendingKeyLockHandler : ICommandHandler<SetKeyLock>, ICommandHandler<ToggleKeyLock>
{
    public void Handle(in SetKeyLock command)
    {
    }

    public void Handle(in ToggleKeyLock command)
    {
    }
}
