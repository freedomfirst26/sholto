using Sholto.App.Audio.Native;
using Sholto.App.Audio.Timing;

namespace Sholto.Interface.Bench.Engines;

/// <summary>The Rust engine's callback timing since it was created, as the app words it.</summary>
internal sealed class NativeTimingReader(NativeBenchLibrary library)
{
    private const double MicrosPerMs = 1000;

    private readonly NativeBenchLibrary _library = library;

    public AudioTimingSummary? Read(NativeEngineSession session)
    {
        var options = _library.Timing;
        if (!options.Enabled) return null;
        lock (session.Gate)
        {
            if (session.Handle == 0) return null;
            var duration = new ulong[options.CallbackBucketCount + 1];
            var gaps = new ulong[options.GapBucketCount + 1];
            Span<double> max = stackalloc double[2];
            if (_library.Api.ReadTiming(session.Handle, duration, gaps, max) != NativeMethods.SH_OK) return null;
            var state = _library.Api.ReadEngine(session.Handle);
            return new AudioTimingSummary(
                new CallbackTimingSnapshot(options.BucketWidthMs, [.. duration.Select(c => (long)c)], state.OverDeadline, max[0]),
                new CallbackTimingSnapshot(options.BucketWidthMs, [.. gaps.Select(c => (long)c)], state.Late, max[1]),
                state.DeadlineMicros / MicrosPerMs);
        }
    }
}
