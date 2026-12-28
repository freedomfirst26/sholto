using System.Diagnostics;
using Sholto.App.Audio.Output;

namespace Sholto.Interface.Bench.Soak;

/// <summary>The C# engine's stand-in for a sound card: one managed thread at normal priority that renders one block per block
/// time. A loop that falls behind renders again at once but does not burst to make up a whole stall. Allocates nothing per
/// block while nothing throws.</summary>
internal sealed class PacedRenderThread
{
    private readonly CueOutputRouter _router;
    private readonly IMonotonicSleeper _sleeper;
    private readonly int _channels;
    private readonly long _periodTicks;
    private readonly float[] _buffer;
    private readonly Thread _thread;
    private volatile bool _stop;
    private long _faults;

    public PacedRenderThread(CueOutputRouter router, IMonotonicSleeper sleeper, SoakShape shape, int sampleRate)
    {
        _router = router;
        _sleeper = sleeper;
        _channels = shape.Channels;
        _periodTicks = (long)((double)shape.FramesPerBlock / sampleRate * Stopwatch.Frequency);
        _buffer = new float[shape.FramesPerBlock * shape.Channels];
        _thread = new Thread(Run) { IsBackground = true, Name = "bench-soak-render" };
    }

    /// <summary>Renders that threw.</summary>
    public long Faults => Interlocked.Read(ref _faults);

    public void Start() => _thread.Start();

    public void Stop()
    {
        _stop = true;
        if (_thread.IsAlive) _thread.Join();
    }

    private void Run()
    {
        long next = Stopwatch.GetTimestamp();
        while (!_stop)
        {
            _sleeper.SleepUntil(next);
            try
            {
                _router.Render(_buffer, _channels);
            }
            catch (Exception)
            {
                // Counted, and the loop goes on: a soak reports every fault, not only the first.
                Interlocked.Increment(ref _faults);
            }
            next += _periodTicks;
            long now = Stopwatch.GetTimestamp();
            if (now - next > _periodTicks) next = now;
        }
    }
}
