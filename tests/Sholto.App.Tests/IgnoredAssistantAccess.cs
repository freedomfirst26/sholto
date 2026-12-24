using Sholto.Data.Assistant;
using Sholto.Data.Messaging;

namespace Sholto.App.Tests;

/// <summary>Takes <see cref="SetAssistantAccess"/> and does nothing: stands in for the host's AI assistant switch.</summary>
internal sealed class IgnoredAssistantAccess : ICommandHandler<SetAssistantAccess>
{
    public void Handle(in SetAssistantAccess command)
    {
    }
}
