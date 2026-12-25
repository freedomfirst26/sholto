using Sholto.App.Audio.Recording;

namespace Sholto.App.Audio.Native;

/// <summary>The engine's recording ring as the writer thread sees it. The engine fills it, so nothing is written
/// from this side.</summary>
internal sealed class NativeTapRing(NativeMixRecorder recorder) : IStereoSampleRing
{
    private readonly NativeMixRecorder _recorder = recorder;

    public bool TryWrite(ReadOnlySpan<float> interleaved, int channels) => false;

    public int Read(Span<float> stereoDest) => _recorder.Read(stereoDest);

    public int AvailableFrames => _recorder.AvailableFrames;
}
