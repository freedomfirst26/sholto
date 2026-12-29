using Sholto.Data.Messaging;

namespace Sholto.App.Decks.Readiness;

/// <summary>Wraps one deck command's handler: the handler runs only when the deck is ready for the command. A release always
/// runs, so a control pressed while the deck was ready is never left held by what happened since. A jog message allocates
/// nothing on its way through; the press of a held control is boxed once to ask it.</summary>
public sealed class ReadinessGatedCommandHandler<T>(ICommandHandler<T> inner, IDeckReadiness readiness, DeckCommandPolicy policy)
    : ICommandHandler<T> where T : struct, IDeckCommand
{
    private readonly ICommandHandler<T> _inner = inner;
    private readonly IDeckReadiness _readiness = readiness;
    private readonly DeckCommandPolicy _policy = policy;

    public void Handle(in T command)
    {
        if (command is IHoldCommand { IsRelease: true } || _readiness.Admit(command.Deck, _policy)) _inner.Handle(in command);
    }
}
