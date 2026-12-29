using Sholto.App.Audio.Timing;

namespace Sholto.App.Tests.Mixer;

/// <summary>Reports no timing.</summary>
internal sealed class SilentTimingReporter : IAudioTimingReporter
{
    public void Start(Func<AudioTimingSummary?> source)
    {
    }

    public void Stop()
    {
    }
}
