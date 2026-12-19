using Sholto.Data;

namespace Sholto.App.Tests;

/// <summary>Stands in for the saved-loops command handlers until <see cref="CommandHandlersFactory"/> registers the
/// real ones (saved-loops plan, Tasks B4 and C1). Drops every command. Delete it, and its registrations in
/// <see cref="CommandHandlersFactoryTests"/>, once the factory registers the manual-loop and memory commands.</summary>
internal sealed class PendingSavedLoopsHandler : ICommandHandler<PressLoopIn>, ICommandHandler<PressLoopOut>, ICommandHandler<Reloop>, ICommandHandler<ToggleLoopAdjust>, ICommandHandler<MoveLoopEdge>, ICommandHandler<PressCueLoopCall>, ICommandHandler<DeleteCalledMemory>, ICommandHandler<CallMemoryPoint>, ICommandHandler<UpdateMemoryPoint>, ICommandHandler<DeleteMemoryPoint>
{
    public void Handle(in PressLoopIn command)
    {
    }

    public void Handle(in PressLoopOut command)
    {
    }

    public void Handle(in Reloop command)
    {
    }

    public void Handle(in ToggleLoopAdjust command)
    {
    }

    public void Handle(in MoveLoopEdge command)
    {
    }

    public void Handle(in PressCueLoopCall command)
    {
    }

    public void Handle(in DeleteCalledMemory command)
    {
    }

    public void Handle(in CallMemoryPoint command)
    {
    }

    public void Handle(in UpdateMemoryPoint command)
    {
    }

    public void Handle(in DeleteMemoryPoint command)
    {
    }
}
