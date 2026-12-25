using Sholto.Data.Messaging;

namespace Sholto.App.Decks.Readiness;

/// <summary>The readiness gate, installed on the bus path: every handler of a deck command registered through it is wrapped in a
/// <see cref="ReadinessGatedCommandHandler{T}"/> with the command's policy, so "not ready yet" is decided in one place and no
/// handler has to ask. Any other command passes straight through.</summary>
public sealed class ReadinessGatedCommandRegistry(ICommandRegistry inner, IDeckReadiness readiness, DeckCommandPolicies policies) : ICommandRegistry
{
    private readonly ICommandRegistry _inner = inner;
    private readonly IDeckReadiness _readiness = readiness;
    private readonly DeckCommandPolicies _policies = policies;

    public void Register<T>(ICommandHandler<T> handler) where T : struct, ICommand
    {
        if (!typeof(IDeckCommand).IsAssignableFrom(typeof(T)))
        {
            _inner.Register(handler);
            return;
        }
        // Built by type, once at start-up: C# cannot say "this T is a deck command after all", and asking each command
        // through the interface would box it on every jog message.
        var gated = Activator.CreateInstance(typeof(ReadinessGatedCommandHandler<>).MakeGenericType(typeof(T)), handler, _readiness, _policies.Of(typeof(T)));
        _inner.Register((ICommandHandler<T>)gated!);
    }
}
