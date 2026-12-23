using Sholto.StemWorker.Separation;

namespace Sholto.StemWorker.Tests.RoundTrip;

/// <summary>A generated loud master at 44.1 kHz stereo: drum hits (noise bursts) peaking at exactly 1.5, a bass line, a chord and
/// a vocal-like tone. The four parts sum to the track exactly, as a perfect separation would.</summary>
internal sealed class LoudSong
{
    public const int Rate = 44100;
    public const float DrumPeak = 1.5f;

    public LoudSong(int seconds)
    {
        int n = Rate * seconds;
        var rng = new Random(5);
        float[][] parts = Enumerable.Range(0, 8).Select(_ => new float[n]).ToArray();
        for (int i = 0; i < n; i++)
        {
            double t = i / (double)Rate;
            double hit = Math.Exp(-(t % 0.5) * 18);
            double tone = Math.Sin(2 * Math.PI * 660 * t) * (0.6 + 0.4 * Math.Sin(2 * Math.PI * 0.7 * t));
            for (int c = 0; c < 2; c++)
            {
                parts[c][i] = (float)((rng.NextDouble() * 2 - 1) * hit * 1.4);
                parts[2 + c][i] = (float)(0.35 * Math.Sin(2 * Math.PI * 55 * t));
                parts[4 + c][i] = (float)(0.12 * Math.Sin(2 * Math.PI * (c == 0 ? 440 : 554.37) * t) + 0.02 * (rng.NextDouble() * 2 - 1));
                parts[6 + c][i] = (float)(0.2 * tone);
            }
        }
        parts[0][Rate] = DrumPeak; // one exact peak, so the level is known
        Stems = new SeparatedStems(parts, n);
        Mixture = Sum(parts, n);
    }

    /// <summary>drums, bass, other, vocals as the separator returns them.</summary>
    public SeparatedStems Stems { get; }

    /// <summary>The track itself, interleaved. It goes well past full scale, like a hot master decoded to float.</summary>
    public float[] Mixture { get; }

    private float[] Sum(float[][] parts, int n)
    {
        var mix = new float[n * 2];
        for (int i = 0; i < n; i++)
            for (int c = 0; c < 2; c++)
                mix[2 * i + c] = parts[c][i] + parts[2 + c][i] + parts[4 + c][i] + parts[6 + c][i];
        return mix;
    }
}
