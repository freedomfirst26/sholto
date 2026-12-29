using Sholto.Data.Messaging;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>See <see cref="ITransitionEditorViewModelFactory"/>.</summary>
public sealed class TransitionEditorViewModelFactory(IEventSubscriber subscriber, ICommandSender sender)
    : ITransitionEditorViewModelFactory
{
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly ICommandSender _sender = sender;

    public TransitionEditorViewModel Create() => new(_subscriber, _sender);
}
