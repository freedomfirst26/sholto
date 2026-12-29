using Sholto.App.Audio.Recording;

namespace Sholto.TestSupport.Recording;

/// <summary>A ring for the recording writer's tests: one producer and one consumer, keeping channels 1 and 2. The app's
/// own ring is inside the sound engine.</summary>
internal sealed class ArrayStereoRing(int capacityFrames) : IStereoSampleRing
{
    private const int StereoChannels = 2;

    private readonly int _capacityFrames = capacityFrames;
    private readonly float[] _samples = new float[capacityFrames * StereoChannels];
    private long _writtenFrames;
    private long _readFrames;

    public int AvailableFrames => (int)(Volatile.Read(ref _writtenFrames) - Volatile.Read(ref _readFrames));

    public bool TryWrite(ReadOnlySpan<float> interleaved, int channels)
    {
        if (channels < StereoChannels) return false;
        int frames = interleaved.Length / channels;
        long written = _writtenFrames; // only this side writes it
        if (frames > _capacityFrames - (written - Volatile.Read(ref _readFrames))) return false;
        for (int frame = 0; frame < frames; frame++)
        {
            int slot = (int)((written + frame) % _capacityFrames) * StereoChannels;
            _samples[slot] = interleaved[frame * channels];
            _samples[slot + 1] = interleaved[frame * channels + 1];
        }
        Volatile.Write(ref _writtenFrames, written + frames);
        return true;
    }

    public int Read(Span<float> stereoDest)
    {
        long read = _readFrames; // only this side writes it
        int frames = (int)Math.Min(Volatile.Read(ref _writtenFrames) - read, stereoDest.Length / StereoChannels);
        for (int frame = 0; frame < frames; frame++)
        {
            int slot = (int)((read + frame) % _capacityFrames) * StereoChannels;
            stereoDest[frame * StereoChannels] = _samples[slot];
            stereoDest[frame * StereoChannels + 1] = _samples[slot + 1];
        }
        Volatile.Write(ref _readFrames, read + frames);
        return frames * StereoChannels;
    }
}
