using Sholto.Data.Messaging;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>See <see cref="ITransitionChipViewModelFactory"/>. <paramref name="setPlay"/> is null while set lists are off.</summary>
public sealed class TransitionChipViewModelFactory(IEventSubscriber subscriber, bool enabled = true, SetPlayViewModel? setPlay = null) : ITransitionChipViewModelFactory
{
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly bool _enabled = enabled;
    private readonly SetPlayViewModel? _setPlay = setPlay;

    /// <summary>Disabled (Features.PhraseTransitions off): a chip on a silent bus, so it never shows.</summary>
    public TransitionChipViewModel Create() => new TransitionChipViewModel(_enabled ? _subscriber : new NoEvents(), _setPlay);

    private sealed class NoEvents : IEventSubscriber
    {
        public IDisposable Subscribe<T>(IEventHandler<T> handler) where T : struct, IEvent => new Nothing();
        private sealed class Nothing : IDisposable { public void Dispose() { } }
    }
}
