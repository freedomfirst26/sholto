using Sholto.Data;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>See <see cref="ITransitionChipViewModelFactory"/>.</summary>
public sealed class TransitionChipViewModelFactory(IEventSubscriber subscriber) : ITransitionChipViewModelFactory
{
    private readonly IEventSubscriber _subscriber = subscriber;

    public ITransitionChipViewModel Create() => new TransitionChipViewModel(_subscriber);
}
