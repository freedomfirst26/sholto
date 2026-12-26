using Sholto.App.Audio.Resampling;

namespace Sholto.App.Audio.TimeStretch;

/// <summary>Key shift: another <see cref="IGrainSource"/> heard <see cref="Ratio"/> times higher, as a record spun that
/// much faster would be. Frame v here is the inner source read at v·<see cref="Ratio"/> through the vinyl-speed
/// <see cref="PolyphaseSincReader"/>, so it is that much shorter too; the <see cref="IKeyLockStretcher"/> that takes its
/// grains from here at speed / <see cref="Ratio"/> puts the length back and leaves the pitch.</summary>
/// <remarks>Audio-thread only: allocates nothing and takes no locks. The reader is the provider's own: it keeps nothing
/// between reads, and a buffer is either stretched or read as vinyl, never both.</remarks>
public sealed class PitchedGrainSource(IGrainSource inner, PolyphaseSincReader reader) : IGrainSource
{
    private const double SemitonesPerOctave = 12.0;

    private readonly IGrainSource _inner = inner;
    private readonly PolyphaseSincReader _reader = reader;
    private float _ratio = 1f;

    /// <summary>How many times higher the inner source sounds (2 = an octave up).</summary>
    public double Ratio => _ratio;

    /// <summary>Shift by this many semitones from the next read on.</summary>
    public void SetSemitones(int semitones) => _ratio = (float)Math.Pow(2.0, semitones / SemitonesPerOctave);

    public int FrameCount => (int)(_inner.FrameCount / (double)_ratio);

    public void ReadFrames(long startFrame, Span<float> dst)
    {
        // Before the start of the track is silence; the reader itself pins a read there to frame 0.
        int frames = dst.Length / 2;
        int lead = (int)Math.Clamp(-startFrame, 0, frames);
        dst[..(lead * 2)].Clear();
        if (lead == frames) return;

        double position = (startFrame + lead) * (double)_ratio;
        // No end to stop at: past its last frame the inner source is silence, or, in a loop, the loop again.
        int read = _reader.Read(_inner, dst[(lead * 2)..], frames - lead, _ratio, _ratio, 0, frames - lead,
            ref position, double.PositiveInfinity, int.MaxValue);
        dst[((lead + read) * 2)..].Clear();
    }
}
