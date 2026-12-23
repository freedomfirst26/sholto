using Sholto.Data.Decks;
using Sholto.Data.Messaging;

namespace Sholto.Host.Tests.AssistantAccess;

/// <summary>Takes the play command and never reports that the deck plays, so the assistant's call goes on waiting.</summary>
internal sealed class SilentPlay : ICommandHandler<TogglePlay>
{
    public TaskCompletionSource Received { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Handle(in TogglePlay command) => Received.TrySetResult();
}
