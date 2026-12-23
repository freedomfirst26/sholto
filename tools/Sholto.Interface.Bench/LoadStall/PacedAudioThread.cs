using System.Diagnostics;
using SoundComponent = SoundFlow.Abstracts.SoundComponent;

namespace Sholto.Interface.Bench.LoadStall;

/// <summary>A stand-in sound card: a dedicated thread that pulls one buffer from the router every period, in real time, the
/// way the device's callback does. A GC that suspends the process delays the next pull, which the router's own timing
/// recorder sees as a late callback, exactly as on a real device. Allocates nothing per callback.</summary>
public sealed class PacedAudioThread : IPacedAudioThread
{
    private readonly SoundComponent _router;
    private readonly int _channels;
    private readonly int _frames;
    private readonly long _periodTicks;
    private readonly float[] _buffer;
    private readonly Thread _thread;
    private volatile bool _stop;
    private long _callbacks;
    private long _allocated;

    public PacedAudioThread(SoundComponent router, int channels, int framesPerCallback, int sampleRate)
    {
        _router = router;
        _channels = channels;
        _frames = framesPerCallback;
        _periodTicks = (long)((double)framesPerCallback / sampleRate * Stopwatch.Frequency);
        _buffer = new float[framesPerCallback * channels];
        _thread = new Thread(Run) { IsBackground = true, Name = "bench-paced-audio", Priority = ThreadPriority.Highest };
    }

    /// <summary>Buffers pulled so far.</summary>
    public long Callbacks => Interlocked.Read(ref _callbacks);

    /// <summary>Bytes the pulling thread has allocated so far (as of its last callback).</summary>
    public long AllocatedBytes => Interlocked.Read(ref _allocated);

    /// <summary>Starts pulling.</summary>
    public void Start() => _thread.Start();

    /// <summary>Stops pulling and waits for the thread to finish its current buffer.</summary>
    public void Stop()
    {
        _stop = true;
        if (_thread.IsAlive) _thread.Join();
    }

    private void Run()
    {
        long next = Stopwatch.GetTimestamp();
        long twoMs = Stopwatch.Frequency / 500;
        while (!_stop)
        {
            long now;
            while ((now = Stopwatch.GetTimestamp()) < next)
            {
                if (next - now > twoMs) Thread.Sleep(1);
                else Thread.SpinWait(50);
            }
            var span = _buffer.AsSpan(0, _frames * _channels);
            span.Clear();
            _router.Process(span, _channels);
            Interlocked.Increment(ref _callbacks);
            Interlocked.Exchange(ref _allocated, GC.GetAllocatedBytesForCurrentThread());
            // A device that fell behind asks again at once, but never bursts to catch up a whole stall.
            next += _periodTicks;
            if (Stopwatch.GetTimestamp() - next > _periodTicks) next = Stopwatch.GetTimestamp();
        }
    }

    public void Dispose() => Stop();
}
