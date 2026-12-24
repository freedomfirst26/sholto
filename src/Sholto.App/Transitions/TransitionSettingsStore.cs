using Sholto.Data.Messaging;
using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <inheritdoc cref="ITransitionSettingsStore"/>
public sealed class TransitionSettingsStore : ITransitionSettingsStore
{
    private readonly IEventPublisher _publisher;
    private readonly TransitionSettings _defaults;

    public TransitionSettingsStore(ITransitionSettingsFactory factory, IEventPublisher publisher)
    {
        _publisher = publisher;
        _defaults = factory.Create();
        Current = _defaults;
        Publish();
    }

    public TransitionSettings Current { get; private set; }

    public bool Editable { get; private set; } = true;

    public void Change(TransitionSettings settings)
    {
        if (!Editable) return;
        // A length that is not one of the choices (a Command can carry any number) is worked out instead.
        Current = Enum.IsDefined(settings.Length) ? settings : settings with { Length = TransitionLength.Auto };
        Publish();
    }

    public void Lock()
    {
        Editable = false;
        Publish();
    }

    public void Reset()
    {
        Current = _defaults;
        Editable = true;
        Publish();
    }

    private void Publish() => _publisher.Publish(new TransitionSettingsChanged(Current, _defaults, Editable));
}
