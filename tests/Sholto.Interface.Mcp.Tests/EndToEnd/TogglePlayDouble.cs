using System.Collections.Concurrent;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;

namespace Sholto.Interface.Mcp.Tests.EndToEnd;

/// <summary>The app's side of <see cref="TogglePlay"/>: keeps each command and publishes that its deck plays.</summary>
public sealed class TogglePlayDouble(IEventPublisher publisher) : ICommandHandler<TogglePlay>
{
    private readonly IEventPublisher _publisher = publisher;

    public ConcurrentQueue<TogglePlay> Received { get; } = new();

    /// <summary>No deck starts until this many commands are in; then all of them do.</summary>
    public int StartTogether { get; set; } = 1;

    public void Handle(in TogglePlay command)
    {
        Received.Enqueue(command);
        if (Received.Count < StartTogether) return;
        foreach (var received in Received)
            _publisher.Publish(new DeckPlayStateChanged(received.Deck, PlayPhase.Playing, false));
    }
}
