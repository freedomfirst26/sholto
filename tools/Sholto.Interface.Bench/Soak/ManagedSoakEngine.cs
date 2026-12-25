using Sholto.App.Audio.Output;
using Sholto.App.Audio.Playback;
using SfEngine = SoundFlow.Abstracts.AudioEngine;

namespace Sholto.Interface.Bench.Soak;

/// <summary>The C# engine: SoundFlow-backed playbacks pulled by the real <see cref="CueOutputRouter"/>, which times its own
/// callbacks. It has no order queue, so it drops no order.</summary>
internal sealed class ManagedSoakEngine(SfEngine engine, IReadOnlyList<IDeckPlayback> decks, CueOutputRouter router,
    PacedRenderThread thread) : ISoakEngine
{
    private readonly SfEngine _engine = engine;
    private readonly IReadOnlyList<IDeckPlayback> _decks = decks;
    private readonly CueOutputRouter _router = router;
    private readonly PacedRenderThread _thread = thread;

    public IDeckPlayback Deck(int index) => _decks[index];

    public void Start() => _thread.Start();

    public void Stop() => _thread.Stop();

    public void Tick() { }

    public SoakCounters Read()
    {
        var timing = _router.GetTimingSummary() ?? throw new InvalidOperationException("the soak needs callback timing");
        return new SoakCounters(timing.Callbacks, timing.LateCallbacks, timing.MaxGapMs, _thread.Faults, DroppedOrders: 0);
    }

    public void Dispose()
    {
        _thread.Stop();
        foreach (var deck in _decks) deck.Dispose();
        _engine.Dispose();
    }
}
