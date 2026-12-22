using Sholto.Data.Loading;
using Sholto.Data.Messaging;

namespace Sholto.App.Tests.TestDoubles;

/// <summary>Stands in for the <see cref="LoadTrackIntoDeck"/> handler until the MCP adapter plan's Task 1 adds it to the command
/// handlers factory. Drops every command. When Task 1 lands, delete this and its line in
/// <see cref="CommandHandlersFactoryTests"/>, so that the test proves the real handler is registered.</summary>
internal sealed class PendingLoadTrackIntoDeckHandler : ICommandHandler<LoadTrackIntoDeck>
{
    public void Handle(in LoadTrackIntoDeck command)
    {
    }
}
