using Microsoft.Extensions.Options;
using Sholto.App.Audio.Resampling;
using Sholto.App.Audio.Tempo;
using Sholto.App.Audio.TimeStretch;

namespace Sholto.App.Audio.Tests.Signals;

/// <summary>One second of the varispeed read over a sine. Everything is built inside, so it can run in a
/// <see cref="FreshCodeContext"/>, where only framework types cross over.</summary>
public sealed class VarispeedRead
{
    private const int Frames = 48000;
    private const int TrackFrames = 200_000;
    private const double RadiansPerFrame = 2 * Math.PI * 440 / 48000;

    public float[] Render(float from, float to)
    {
        var track = new float[TrackFrames * 2];
        for (int i = 0; i < TrackFrames; i++) track[i * 2] = track[i * 2 + 1] = (float)Math.Sin(i * RadiansPerFrame);
        var options = Options.Create(new VarispeedOptions());
        var output = new float[Frames * 2];
        double at = 5000;
        new PolyphaseSincReader(new SincKernel(options), options).Read(new StereoBufferGrainSource(track), output, Frames,
            from, to, 0, Frames, ref at, TrackFrames - 2, TrackFrames - 2);
        return output;
    }
}
