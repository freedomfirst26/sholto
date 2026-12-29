using Sholto.Data.Messaging;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <inheritdoc cref="ITransitionSettingsStore"/>
public sealed class TransitionSettingsStore : ITransitionSettingsStore
{
    private readonly IEventPublisher _publisher;
    private readonly TransitionSettings _defaults;

    // What the transition started from: the defaults, or the join the DJ queued.
    private TransitionSettings _start;

    public TransitionSettingsStore(ITransitionSettingsFactory factory, IEventPublisher publisher)
    {
        _publisher = publisher;
        _defaults = factory.Create();
        Current = _start = _defaults;
        Publish();
    }

    public TransitionSettings Current { get; private set; }

    public bool Editable { get; private set; } = true;

    public void Change(TransitionSettings settings)
    {
        if (!Editable) return;
        Current = Known(settings);
        Publish();
    }

    public void Plan(TransitionSettings settings)
    {
        if (!Editable || Current != _start) return;
        Current = _start = Known(settings);
        Publish();
    }

    public void Lock()
    {
        Editable = false;
        Publish();
    }

    public void Reset()
    {
        Current = _start = _defaults;
        Editable = true;
        Publish();
    }

    /// <summary>A length that is not one of the choices (a Command can carry any number) is worked out instead.</summary>
    private TransitionSettings Known(TransitionSettings settings) =>
        Enum.IsDefined(settings.Length) ? settings : settings with { Length = TransitionLength.Auto };

    private void Publish() => _publisher.Publish(new TransitionSettingsChanged(Current, _start, Editable));
}
