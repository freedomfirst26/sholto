using SoundFlow.Abstracts;
using SoundFlow.Enums;
using SoundFlow.Structs;

namespace Sholto.App.Audio.Tests.BeatFx;

/// <summary>Stereo test signals and measurements shared by the Beat FX tests. Buffers are interleaved stereo.</summary>
internal sealed class BeatFxSignals
{
    public const int Rate = 48000;
    public const int Block = 512;

    public AudioFormat Format { get; } = new() { SampleRate = Rate, Channels = 2, Format = SampleFormat.F32 };

    public int Frames(double seconds) => (int)Math.Round(seconds * Rate);

    public float[] Silence(double seconds) => new float[Frames(seconds) * 2];

    public float[] Noise(double seconds, int seed, float amplitude = 0.3f)
    {
        var rng = new Random(seed);
        var x = new float[Frames(seconds) * 2];
        for (int i = 0; i < x.Length; i++) x[i] = (float)((rng.NextDouble() * 2 - 1) * amplitude);
        return x;
    }

    public float[] Sine(double seconds, double hz, float amplitude = 0.5f, int startFrame = 0)
    {
        var x = new float[Frames(seconds) * 2];
        for (int i = 0; i < x.Length / 2; i++)
            x[2 * i] = x[2 * i + 1] = (float)(amplitude * Math.Sin(2 * Math.PI * hz * (startFrame + i) / Rate));
        return x;
    }

    /// <summary>Runs a copy of <paramref name="input"/> through the chain in <see cref="Block"/>-frame buffers.</summary>
    public float[] Run(IReadOnlyList<SoundModifier> chain, float[] input, int block = Block)
    {
        var output = (float[])input.Clone();
        for (int start = 0; start < output.Length; start += block * 2)
        {
            var span = output.AsSpan(start, Math.Min(block * 2, output.Length - start));
            foreach (var m in chain) m.Process(span, 2);
        }
        return output;
    }

    public float[] Left(float[] stereo)
    {
        var l = new float[stereo.Length / 2];
        for (int i = 0; i < l.Length; i++) l[i] = stereo[2 * i];
        return l;
    }

    /// <summary>RMS of a mono signal over [from, from + length).</summary>
    public double Rms(float[] mono, int from, int length)
    {
        double sum = 0;
        int end = Math.Min(mono.Length, from + length);
        for (int i = from; i < end; i++) sum += (double)mono[i] * mono[i];
        return Math.Sqrt(sum / Math.Max(1, end - from));
    }

    public double Energy(float[] x)
    {
        double sum = 0;
        foreach (var v in x) sum += (double)v * v;
        return sum;
    }

    /// <summary>Largest |x[i] - x[i-1]| on either channel.</summary>
    public float MaxStep(float[] stereo)
    {
        float m = 0;
        for (int ch = 0; ch < 2; ch++)
            for (int i = 1; i < stereo.Length / 2; i++)
                m = MathF.Max(m, MathF.Abs(stereo[2 * i + ch] - stereo[2 * (i - 1) + ch]));
        return m;
    }

    public float MaxDiff(float[] a, float[] b)
    {
        float m = 0;
        for (int i = 0; i < a.Length; i++) m = MathF.Max(m, MathF.Abs(a[i] - b[i]));
        return m;
    }
}
