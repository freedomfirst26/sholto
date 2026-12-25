using Sholto.App.Audio.Recording;

namespace Sholto.App.Audio.Native;

/// <summary>See <see cref="NativeTapRing"/>.</summary>
internal sealed class NativeTapRingFactory(NativeMixRecorder recorder) : IStereoSampleRingFactory
{
    private readonly NativeMixRecorder _recorder = recorder;

    public IStereoSampleRing Create() => new NativeTapRing(_recorder);
}
