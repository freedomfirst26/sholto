using Sholto.App.Audio.Native;
using Sholto.App.Audio.Playback;
using Sholto.Data.Timing;
using Sholto.Interface.Bench.Engines;
using Sholto.Interface.Bench.LoadStall;

namespace Sholto.Interface.Bench.Soak;

/// <summary>The Rust engine: the app's native decks, rendered by the library's test loop on a plain Rust thread.</summary>
internal sealed unsafe class NativeSoakEngine(
    NativeEngineSession session,
    IReadOnlyList<IDeckPlayback> decks,
    IFrameTickHandler pump,
    IPacedAudioThread loop,
    NativeTimingReader timing,
    SoakOrderLog orders) : ISoakEngine
{
    private readonly NativeEngineSession _session = session;
    private readonly IReadOnlyList<IDeckPlayback> _decks = decks;
    private readonly IFrameTickHandler _pump = pump;
    private readonly IPacedAudioThread _loop = loop;
    private readonly NativeTimingReader _timing = timing;
    private readonly SoakOrderLog _orders = orders;

    public IDeckPlayback Deck(int index) => _decks[index];

    public void Start() => _loop.Start();

    public void Stop() => _loop.Stop();

    public void Tick() => _pump.OnFrame(DateTime.UtcNow);

    public SoakCounters Read()
    {
        var summary = _timing.Read(_session) ?? throw new InvalidOperationException("the soak needs callback timing");
        long faults, dropped;
        lock (_session.Gate)
        {
            var state = NativeMethods.sh_engine_state_ptr((sh_engine*)_session.Handle);
            faults = (long)Volatile.Read(ref state->faulted);
            dropped = (long)Volatile.Read(ref state->orders_dropped);
        }
        return new SoakCounters(summary.Callbacks, summary.LateCallbacks, summary.MaxGapMs, faults, dropped + _orders.Refused);
    }

    public void Dispose()
    {
        _loop.Stop();
        foreach (var deck in _decks) deck.Dispose();
        _session.Destroy();
    }
}
