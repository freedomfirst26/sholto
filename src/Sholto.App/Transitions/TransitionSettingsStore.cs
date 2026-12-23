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
        Current = settings with { Out = Clamped(settings.Out), In = Clamped(settings.In) };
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

    private TransitionDeckSettings Clamped(TransitionDeckSettings d) =>
        d with { Low = Math.Clamp(d.Low, 0, 1), Mid = Math.Clamp(d.Mid, 0, 1), High = Math.Clamp(d.High, 0, 1) };

    private void Publish() => _publisher.Publish(new TransitionSettingsChanged(Current, _defaults, Editable));
}
