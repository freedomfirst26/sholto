using Sholto.App.Audio.Timing;
using Sholto.Interface.Bench.LoadStall;

namespace Sholto.Interface.Bench.Engines;

/// <summary>An engine's whole output bus, pulled a block at a time or in real time.</summary>
public interface IBenchOutput
{
    /// <summary>Overwrites <paramref name="interleaved"/> with the next block, on the calling thread.</summary>
    void Render(Span<float> interleaved, int channels);

    /// <summary>A stand-in sound card pulling this output, not yet started. <paramref name="threads"/> builds the C# engine's;
    /// the Rust engine brings its own thread, which .NET cannot stop.</summary>
    IPacedAudioThread CreatePacedThread(IPacedAudioThreadFactory threads, int channels, int framesPerCallback, int sampleRate);

    /// <summary>The control thread's housekeeping (an engine with an event queue polls it here).</summary>
    void Tick();

    /// <summary>The callback timing so far; null when timing is off.</summary>
    AudioTimingSummary? TimingSummary();
}
