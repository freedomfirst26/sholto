using Sholto.Data.Messaging;

namespace Sholto.Interface.MainUI.PhraseTransitions;

/// <summary>See <see cref="ITransitionChipViewModelFactory"/>.</summary>
public sealed class TransitionChipViewModelFactory(IEventSubscriber subscriber, bool enabled = true) : ITransitionChipViewModelFactory
{
    private readonly IEventSubscriber _subscriber = subscriber;
    private readonly bool _enabled = enabled;

    /// <summary>Disabled (Features.PhraseTransitions off): a chip on a silent bus, so it never shows.</summary>
    public TransitionChipViewModel Create() => new TransitionChipViewModel(_enabled ? _subscriber : new NoEvents());

    private sealed class NoEvents : IEventSubscriber
    {
        public IDisposable Subscribe<T>(IEventHandler<T> handler) where T : struct, IEvent => new Nothing();
        private sealed class Nothing : IDisposable { public void Dispose() { } }
    }
}
