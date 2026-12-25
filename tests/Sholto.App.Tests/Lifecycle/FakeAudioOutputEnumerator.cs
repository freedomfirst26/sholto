using Sholto.App.Audio.Output;


namespace Sholto.App.Tests.Lifecycle;

/// <summary>Lists the devices it was given and counts how often it was asked.</summary>
internal sealed class FakeAudioOutputEnumerator(params AudioDevice[] devices) : IAudioOutputEnumerator
{
    private readonly AudioDevice[] _devices = devices;
    private int _calls;

    public int Calls => Volatile.Read(ref _calls);

    /// <summary>When set, listing takes until this is set.</summary>
    public ManualResetEventSlim? Listing { get; set; }

    public IReadOnlyList<AudioDevice> EnumerateOutputs()
    {
        Interlocked.Increment(ref _calls);
        Listing?.Wait(TimeSpan.FromSeconds(10));
        return _devices;
    }
}
