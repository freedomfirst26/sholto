namespace Sholto.TestSupport.Decks;

/// <summary>Finds the strongest frequency in a mono signal: a Hann-windowed Goertzel magnitude scan in 1 Hz
/// steps across [minHz, maxHz], then in 0.01 Hz steps ±1 Hz around the peak. For pitch checks on rendered
/// tones (Key lock); slow, test-only.</summary>
public sealed class PitchMeter
{
    private const double CoarseStepHz = 1.0;
    private const double FineStepHz = 0.01;
    private const double FineSpanHz = 1.0;

    public double DominantHz(ReadOnlySpan<float> mono, int sampleRate, double minHz, double maxHz)
    {
        var windowed = new double[mono.Length];
        for (int n = 0; n < mono.Length; n++)
            windowed[n] = mono[n] * (0.5 - 0.5 * Math.Cos(2 * Math.PI * n / mono.Length));

        double coarse = Scan(windowed, sampleRate, minHz, maxHz, CoarseStepHz);
        return Scan(windowed, sampleRate, Math.Max(minHz, coarse - FineSpanHz),
            Math.Min(maxHz, coarse + FineSpanHz), FineStepHz);
    }

    /// <summary>Goertzel power at one frequency.</summary>
    public double Power(ReadOnlySpan<float> mono, int sampleRate, double hz)
    {
        var samples = new double[mono.Length];
        for (int n = 0; n < mono.Length; n++) samples[n] = mono[n];
        return Goertzel(samples, sampleRate, hz);
    }

    private double Scan(double[] samples, int sampleRate, double fromHz, double toHz, double stepHz)
    {
        double bestHz = fromHz, bestPower = double.NegativeInfinity;
        int steps = (int)Math.Round((toHz - fromHz) / stepHz);
        for (int s = 0; s <= steps; s++)
        {
            double hz = fromHz + s * stepHz;
            double power = Goertzel(samples, sampleRate, hz);
            if (power > bestPower)
            {
                bestPower = power;
                bestHz = hz;
            }
        }
        return bestHz;
    }

    private double Goertzel(double[] samples, int sampleRate, double hz)
    {
        double coeff = 2 * Math.Cos(2 * Math.PI * hz / sampleRate);
        double s1 = 0, s2 = 0;
        foreach (double x in samples)
        {
            double s0 = x + coeff * s1 - s2;
            s2 = s1;
            s1 = s0;
        }
        return s1 * s1 + s2 * s2 - coeff * s1 * s2;
    }
}
