using Sholto.App.Audio.Output;
using Sholto.App.Audio.Timing;
using Sholto.Interface.Bench.LoadStall;

namespace Sholto.Interface.Bench.Engines;

internal sealed class ManagedBenchOutput(CueOutputRouter router) : IBenchOutput
{
    private readonly CueOutputRouter _router = router;

    public void Render(Span<float> interleaved, int channels)
    {
        // The router ADDS its mix into the span, so a reused buffer must be zeroed first or every buffer is a running sum
        // of all before it.
        interleaved.Clear();
        _router.Process(interleaved, channels);
    }

    public IPacedAudioThread CreatePacedThread(IPacedAudioThreadFactory threads, int channels, int framesPerCallback,
        int sampleRate) => threads.Create(_router, channels, framesPerCallback, sampleRate);

    public void Tick()
    {
    }

    public AudioTimingSummary? TimingSummary() => _router.GetTimingSummary();
}
