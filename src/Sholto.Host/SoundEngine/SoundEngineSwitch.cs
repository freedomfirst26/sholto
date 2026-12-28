using Sholto.App.Lifecycle;
using Sholto.Data.Health;
using Sholto.Data.Messaging;

namespace Sholto.Host.SoundEngine;

/// <summary>Answers <see cref="SetRustSoundEngine"/>: saves the choice for the next start and says, with
/// <see cref="SoundEngineChanged"/>, which engine plays now. While the variable decides, the command changes nothing.</summary>
public sealed class SoundEngineSwitch(SoundEngineStart start, bool rustPlaying, IPersistedSwitch saved, IEventPublisher publisher)
    : ICommandHandler<SetRustSoundEngine>
{
    private readonly SoundEngineStart _start = start;
    private readonly bool _rustPlaying = rustPlaying;
    private readonly IPersistedSwitch _saved = saved;
    private readonly IEventPublisher _publisher = publisher;
    private bool _chosen = start.Chosen;

    /// <summary>Publishes where things stand; call once when the bus is ready.</summary>
    public void Announce() => _publisher.Publish(new SoundEngineChanged(_chosen, _rustPlaying, _start.SetByVariable));

    public void Handle(in SetRustSoundEngine command)
    {
        if (_start.SetByVariable || command.On == _chosen) return;
        _chosen = command.On;
        _saved.Save(command.On);
        Announce();
    }
}
