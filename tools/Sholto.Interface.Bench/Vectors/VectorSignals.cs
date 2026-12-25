using Sholto.App.Audio.Decoding;

namespace Sholto.Interface.Bench.Vectors;

/// <summary>The seeded input signals: three tones and a little noise, the two channels not alike.</summary>
internal sealed class VectorSignals
{
    public float[] Stereo(int frames, int seed, float amplitude = 0.5f)
    {
        var samples = new float[frames * 2];
        uint state = unchecked((uint)seed * 2654435761u + 1u);
        double low = 70 + 37 * (seed % 7), mid = 900 + 210 * (seed % 5), high = 5200 + 730 * (seed % 3);
        for (int i = 0; i < frames; i++)
        {
            double t = i / (double)AudioFileDecoder.TargetSampleRate;
            for (int ch = 0; ch < 2; ch++)
            {
                state = unchecked(state * 1664525u + 1013904223u);
                double noise = (state >> 8) / (double)(1u << 24) - 0.5;
                double tone = 0.5 * Math.Sin(2 * Math.PI * low * t)
                            + 0.3 * Math.Sin(2 * Math.PI * mid * t + 0.35 * ch)
                            + 0.15 * Math.Sin(2 * Math.PI * high * t);
                samples[i * 2 + ch] = (float)(amplitude * (tone + 0.1 * noise));
            }
        }
        return samples;
    }

    /// <summary>As <see cref="Stereo"/>, with the frames in [<paramref name="from"/>, <paramref name="to"/>) silent.</summary>
    public float[] WithSilence(int frames, int seed, int from, int to)
    {
        var samples = Stereo(frames, seed);
        samples.AsSpan(from * 2, (to - from) * 2).Clear();
        return samples;
    }
}
