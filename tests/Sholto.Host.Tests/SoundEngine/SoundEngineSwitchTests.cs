using Sholto.Data.Health;
using Sholto.Data.Messaging;
using Sholto.Host.SoundEngine;
using Sholto.TestSupport.Diagnostics;

namespace Sholto.Host.Tests.SoundEngine;

/// <summary>The switch saves the choice for the next start and keeps saying what plays now.</summary>
public sealed class SoundEngineSwitchTests
{
    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly FakeSwitch _saved = new();
    private readonly Listener _heard = new();

    public SoundEngineSwitchTests() => _bus.Subscribe(_heard);

    private void Build(SoundEngineStart start)
    {
        var engine = new SoundEngineSwitch(start, start.UseRust, _saved, _bus);
        _bus.Register(engine);
        engine.Announce();
    }

    private void Turn(bool on) => _bus.Send(new SetRustSoundEngine(on, new Origin("test", "settings", "flick")));

    [Fact]
    public void A_choice_is_saved_and_what_plays_stays()
    {
        Build(new SoundEngineStart(false, false, false, false));

        Turn(true);
        Turn(true);

        Assert.Equal([true], _saved.Saved);
        Assert.Equal(new SoundEngineChanged(true, false, false), _heard.Last);
    }

    [Fact]
    public void While_the_variable_decides_nothing_is_saved()
    {
        Build(new SoundEngineStart(false, true, true, false));

        Turn(true);

        Assert.Empty(_saved.Saved);
        Assert.Equal(new SoundEngineChanged(false, true, true), _heard.Last);
    }

    private sealed class Listener : IEventHandler<SoundEngineChanged>
    {
        public SoundEngineChanged Last { get; private set; }

        public void Handle(in SoundEngineChanged e) => Last = e;
    }
}
