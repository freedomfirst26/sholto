using Microsoft.Extensions.Options;
using Sholto.App.Audio.Tempo;

namespace Sholto.App.Audio.Resampling;

/// <summary>
/// The Kaiser-windowed sinc low-pass the varispeed reader (<see cref="PolyphaseSincReader"/>) resamples with,
/// tabulated once (on track load, never on the audio thread) and shared read-only by every reader built from it.
/// <para>Two views of the same kernel <c>h(d) = c·sinc(c·d)·kaiser(d)</c>, d in source frames from the read
/// position and c = <see cref="VarispeedOptions.SincCutoff"/>:</para>
/// <list type="bullet">
/// <item><see cref="Rows"/> / <see cref="RowDeltas"/>: the polyphase table for reads at up to 1x. Row p
/// (0..<see cref="Phases"/>) holds the <see cref="Taps"/> weights for a read p/Phases of a frame past source
/// frame i, applied to frames i - Taps/2 + 1 .. i + Taps/2; each row is normalised to sum to 1, so DC passes
/// exactly. RowDeltas[p] = Rows[p+1] - Rows[p], for blending between neighbouring phases.</item>
/// <item><see cref="Fine"/>: h itself sampled every 1/Phases frame from -Taps/2 to +Taps/2, for reads faster
/// than 1x, where the kernel is stretched by the speed (its cutoff divided by it).</item>
/// </list>
/// Explicit constructor: it computes the tables.
/// </summary>
public sealed class SincKernel
{
    /// <summary>Weights per output frame at up to 1x; a multiple of 8.</summary>
    public int Taps { get; }

    /// <summary>Tabulated fractional positions per source frame.</summary>
    public int Phases { get; }

    /// <summary>(Phases + 1) rows of <see cref="Taps"/> weights, row-major.</summary>
    public float[] Rows { get; }

    /// <summary>Phases rows of <see cref="Taps"/> differences to the next row, row-major.</summary>
    public float[] RowDeltas { get; }

    /// <summary>Taps·Phases + 2 samples of h from d = -Taps/2 (the last one a zero guard).</summary>
    public float[] Fine { get; }

    public SincKernel(IOptions<VarispeedOptions> options)
    {
        var o = options.Value;
        Taps = Math.Max(8, (o.SincTaps + 7) / 8 * 8);
        Phases = Math.Max(16, o.SincPhases);
        double cutoff = Math.Clamp(o.SincCutoff, 0.1, 1.0);
        double beta = Math.Max(0.0, o.SincKaiserBeta);
        int half = Taps / 2;

        Fine = new float[Taps * Phases + 2];
        for (int j = 0; j <= Taps * Phases; j++)
            Fine[j] = (float)H((double)j / Phases - half, cutoff, beta, half);

        Rows = new float[(Phases + 1) * Taps];
        var row = new double[Taps];
        for (int p = 0; p <= Phases; p++)
        {
            double sum = 0;
            for (int k = 0; k < Taps; k++)
            {
                row[k] = H(k - half + 1 - (double)p / Phases, cutoff, beta, half);
                sum += row[k];
            }
            for (int k = 0; k < Taps; k++) Rows[p * Taps + k] = (float)(row[k] / sum);
        }

        RowDeltas = new float[Phases * Taps];
        for (int i = 0; i < RowDeltas.Length; i++) RowDeltas[i] = Rows[i + Taps] - Rows[i];
    }

    /// <summary>The windowed sinc at <paramref name="d"/> source frames from the read position.</summary>
    private double H(double d, double cutoff, double beta, int half)
    {
        double r = d / half;
        if (r <= -1.0 || r >= 1.0) return 0.0;
        double x = Math.PI * cutoff * d;
        double sinc = Math.Abs(x) < 1e-12 ? 1.0 : Math.Sin(x) / x;
        double window = BesselI0(beta * Math.Sqrt(1.0 - r * r)) / BesselI0(beta);
        return cutoff * sinc * window;
    }

    /// <summary>Zeroth-order modified Bessel function of the first kind (power series).</summary>
    private double BesselI0(double x)
    {
        double sum = 1.0, term = 1.0, quarter = x * x / 4.0;
        for (int k = 1; k < 64; k++)
        {
            term *= quarter / (k * (double)k);
            sum += term;
            if (term < sum * 1e-17) break;
        }
        return sum;
    }
}
