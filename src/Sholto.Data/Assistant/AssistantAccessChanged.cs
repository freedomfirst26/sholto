using Sholto.Data.Messaging;

namespace Sholto.Data.Assistant;

/// <summary>Whether an AI assistant may connect. State: a late subscriber is told the current one.</summary>
/// <param name="On">The switch is on.</param>
/// <param name="Problem">Why nothing listens although it is on, in a sentence for the DJ; null when all is well or it is off.</param>
public readonly record struct AssistantAccessChanged(bool On, string? Problem) : IStateEvent
{
    public int Slot => 0;
}
