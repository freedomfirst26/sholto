namespace Sholto.App.Audio.TimeStretch;

/// <summary>Random-access interleaved stereo audio a <see cref="IKeyLockStretcher"/> reads its grains from:
/// one track buffer (<see cref="StereoBufferGrainSource"/>) or a mix built on the fly. Read on the audio
/// thread: implementations allocate nothing and take no locks.</summary>
public interface IGrainSource
{
    /// <summary>Length of the source in stereo frames.</summary>
    int FrameCount { get; }

    /// <summary>Fills <paramref name="dst"/> with the interleaved stereo frames
    /// [<paramref name="startFrame"/>, <paramref name="startFrame"/> + <c>dst.Length / 2</c>).
    /// Frames outside [0, <see cref="FrameCount"/>) are silence.</summary>
    void ReadFrames(long startFrame, Span<float> dst);
}
