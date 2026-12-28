using Sholto.App.Audio.Native;
using Sholto.App.Audio.Timing;
using Sholto.Data.Timing;
using Sholto.Interface.Bench.LoadStall;

namespace Sholto.Interface.Bench.Engines;

/// <summary>The Rust engine's bus: <c>sh_render</c> offline, the library's test loop in real time. It always mixes every
/// deck of its engine.</summary>
internal sealed class NativeBenchOutput(NativeEngineSession session, IFrameTickHandler pump, NativeTimingReader timing)
    : IBenchOutput
{
    private readonly NativeEngineSession _session = session;
    private readonly IFrameTickHandler _pump = pump;
    private readonly NativeTimingReader _timing = timing;

    public void Render(Span<float> interleaved, int channels)
    {
        lock (_session.Gate)
        {
            var status = _session.Api.Render(_session.Handle, interleaved, channels);
            if (status != NativeMethods.SH_OK)
                throw new InvalidOperationException($"the native engine did not render ({status}): {_session.Api.LastError()}");
        }
        Tick();
    }

    public IPacedAudioThread CreatePacedThread(IPacedAudioThreadFactory threads, int channels, int framesPerCallback,
        int sampleRate)
    {
        if (sampleRate != _session.SampleRate)
            throw new InvalidOperationException($"the native engine runs at {_session.SampleRate} Hz, not {sampleRate}");
        return new NativeTestLoopThread(_session, channels, framesPerCallback);
    }

    public void Tick() => _pump.OnFrame(DateTime.UtcNow);

    public AudioTimingSummary? TimingSummary() => _timing.Read(_session);
}
