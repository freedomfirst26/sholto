using Sholto.App.Audio.Output;


namespace Sholto.App.Tests.Lifecycle;

/// <summary>Lists the devices it was given and counts how often it was asked. <see cref="Devices"/> is
/// replaceable so a test can unplug and replug a device mid-run.</summary>
internal sealed class FakeAudioOutputEnumerator(params AudioDevice[] devices) : IAudioOutputEnumerator
{
    private AudioDevice[] _devices = devices;
    private int _calls;

    public AudioDevice[] Devices { get => _devices; set => _devices = value; }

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
