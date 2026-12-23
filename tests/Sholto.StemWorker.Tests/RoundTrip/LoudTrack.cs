using Sholto.StemWorker.Dsp;
using Sholto.StemWorker.Separation;

namespace Sholto.StemWorker.Tests.RoundTrip;

/// <summary>A made-up loud track and the four parts it is the exact sum of: drum hits peaking at <see cref="DrumPeak"/> (past full
/// scale, as a model's drums do on a loud master), a voice, a bass and a chord with some noise. 44.1 kHz stereo.</summary>
internal sealed class LoudTrack
{
    public const float DrumPeak = 1.5f;
    private const int Rate = HtdemucsShape.SampleRate;

    public LoudTrack(double seconds)
    {
        int n = (int)(seconds * Rate);
        var channels = new float[8][];
        for (int i = 0; i < 8; i++) channels[i] = new float[n];
        var random = new Random(5);
        double Noise() => random.NextDouble() * 2 - 1;
        float drumMax = 0;
        for (int i = 0; i < n; i++)
        {
            double t = (double)i / Rate, sinceHit = t % 0.5;
            for (int c = 0; c < 2; c++)
            {
                double drums = Noise() * Math.Exp(-sinceHit * 14);
                double bass = 0.25 * Math.Sin(2 * Math.PI * 55 * t);
                double other = 0.08 * Math.Sin(2 * Math.PI * (660 + 220 * c) * t) + 0.04 * Noise();
                double vocals = 0.15 * Math.Sin(2 * Math.PI * 440 * t + 3 * Math.Sin(2 * Math.PI * 5 * t));
                channels[c][i] = (float)drums;
                channels[2 + c][i] = (float)bass;
                channels[4 + c][i] = (float)other;
                channels[6 + c][i] = (float)vocals;
                drumMax = Math.Max(drumMax, Math.Abs((float)drums));
            }
        }
        for (int c = 0; c < 2; c++)
            for (int i = 0; i < n; i++) channels[c][i] *= DrumPeak / drumMax;
        Stems = new SeparatedStems(channels, n);
    }

    /// <summary>What a perfect model would return: drums, bass, other, vocals.</summary>
    public SeparatedStems Stems { get; }

    /// <summary>One part (0 drums, 1 bass, 2 other, 3 vocals) as interleaved stereo.</summary>
    public float[] Part(int source)
    {
        var part = new float[Stems.Length * 2];
        for (int i = 0; i < Stems.Length; i++)
        {
            part[2 * i] = Stems.Channels[source * 2][i];
            part[2 * i + 1] = Stems.Channels[source * 2 + 1][i];
        }
        return part;
    }

    /// <summary>The track: the sum of the four parts, interleaved.</summary>
    public float[] Mixture()
    {
        var sum = Part(0);
        for (int s = 1; s < 4; s++)
        {
            var part = Part(s);
            for (int i = 0; i < sum.Length; i++) sum[i] += part[i];
        }
        return sum;
    }
}
