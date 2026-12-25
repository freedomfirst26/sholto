using Sholto.App.Audio.Timing;

namespace Sholto.App.Audio.Native.Tests;

internal sealed class SilentTimingReporter : IAudioTimingReporter
{
    public void Start(Func<AudioTimingSummary?> source)
    {
    }

    public void Stop()
    {
    }
}
