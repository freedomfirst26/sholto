namespace Sholto.Interface.Bench.Scratch;

/// <summary>The scratch probe's track: both channels a straight line from <see cref="Low"/> to <see cref="High"/>
/// over the whole track, so a linearly interpolated read at any fractional source frame plays exactly that frame's
/// height, and the output can be read back as the position the needle was on.</summary>
public sealed class PositionRamp : IPositionRamp
{
    private const float Low = -0.5f;
    private const float High = 0.5f;

    /// <summary>Interleaved stereo ramp of <paramref name="frames"/> frames.</summary>
    public float[] Build(int frames)
    {
        var samples = new float[frames * 2];
        for (int f = 0; f < frames; f++)
        {
            float v = (float)(Low + (High - Low) * (double)f / (frames - 1));
            samples[f * 2] = v;
            samples[f * 2 + 1] = v;
        }
        return samples;
    }

    /// <summary>The source frame each output sample of a ramp track of <paramref name="frames"/> frames played, up to a
    /// constant: a master path of gain g reads as positions scaled by g, which the caller calibrates out.</summary>
    public double[] Decode(IReadOnlyList<float> output, int frames)
    {
        var position = new double[output.Count];
        double scale = (frames - 1) / (double)(High - Low);
        for (int n = 0; n < output.Count; n++) position[n] = output[n] * scale;
        return position;
    }
}
