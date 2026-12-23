using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.Data.Decks;
using Sholto.Data.Messaging;

namespace Sholto.App.Performance;

/// <inheritdoc cref="IMagnalockSwitch"/>
public sealed class MagnalockSwitch(IEventPublisher publisher, IOptions<MagnetismOptions> options) : IMagnalockSwitch
{
    private readonly IEventPublisher _publisher = publisher;

    public bool On { get; private set; } = options.Value.OnByDefault;

    public event Action<bool>? Changed;

    public event Action<bool>? Chosen;

    public void Start() => _publisher.Publish(new MagnalockChanged(On));

    public void Handle(in ToggleMagnalock command)
    {
        Apply(!On);
        Chosen?.Invoke(On);
    }

    public void Restore(bool on)
    {
        if (on != On) Apply(on);
    }

    private void Apply(bool on)
    {
        On = on;
        Changed?.Invoke(on);
        _publisher.Publish(new MagnalockChanged(on));
    }
}
