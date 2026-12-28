using Sholto.App.Audio.Native;
using Sholto.Interface.Bench.LoadStall;

namespace Sholto.Interface.Bench.Engines;

/// <summary>The Rust engine's stand-in for a sound card: the library's test loop, a plain Rust thread at the block's pace. A
/// thread started by .NET would wait for the garbage collector after every call into the library, and so measure the very
/// pause the engine is there to be free of.</summary>
internal sealed unsafe class NativeTestLoopThread(NativeEngineSession session, int channels, int framesPerCallback)
    : IPacedAudioThread
{
    private readonly NativeEngineSession _session = session;
    private readonly int _channels = channels;
    private readonly int _frames = framesPerCallback;
    private bool _running;

    /// <summary>Always 0: no .NET code runs on the thread.</summary>
    public long AllocatedBytes => 0;

    public void Start()
    {
        lock (_session.Gate)
        {
            var status = NativeMethods.sh_test_loop_start((sh_engine*)_session.Handle, (uint)_frames, (uint)_channels);
            if (status != NativeMethods.SH_OK)
                throw new InvalidOperationException($"the test loop did not start ({status}): {_session.Api.LastError()}");
            _running = true;
        }
    }

    public void Stop()
    {
        lock (_session.Gate)
        {
            if (!_running) return;
            _running = false;
            var status = NativeMethods.sh_test_loop_stop((sh_engine*)_session.Handle);
            if (status != NativeMethods.SH_OK)
                throw new InvalidOperationException($"the test loop did not stop ({status}): {_session.Api.LastError()}");
        }
    }

    public void Dispose() => Stop();
}
