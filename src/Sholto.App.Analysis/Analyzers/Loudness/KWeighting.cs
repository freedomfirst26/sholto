namespace Sholto.App.Analysis.Analyzers.Loudness;

/// <summary>The BS.1770 K-weighting filter's coefficients for one sample rate: stage 1, a +4 dB high shelf (b0..b2 over
/// a1, a2), then stage 2, the RLB high pass (numerator 1, -2, 1 over a1, a2). Derived from the analogue prototypes as
/// libebur128 does, so they match the standard's 48 kHz table and work at any rate.</summary>
internal readonly struct KWeighting
{
    // The prototypes (BS.1770-4 facts, not tunables).
    private const double ShelfHz = 1681.974450955533;
    private const double ShelfGainDb = 3.999843853973347;
    private const double ShelfQ = 0.7071752369554196;
    private const double ShelfVbExponent = 0.4996667741545416;
    private const double HighPassHz = 38.13547087602444;
    private const double HighPassQ = 0.5003270373238773;

    public KWeighting(int sampleRate)
    {
        double k = Math.Tan(Math.PI * ShelfHz / sampleRate);
        double vh = Math.Pow(10.0, ShelfGainDb / 20.0);
        double vb = Math.Pow(vh, ShelfVbExponent);
        double a0 = 1.0 + k / ShelfQ + k * k;
        Sb0 = (vh + vb * k / ShelfQ + k * k) / a0;
        Sb1 = 2.0 * (k * k - vh) / a0;
        Sb2 = (vh - vb * k / ShelfQ + k * k) / a0;
        Sa1 = 2.0 * (k * k - 1.0) / a0;
        Sa2 = (1.0 - k / ShelfQ + k * k) / a0;

        k = Math.Tan(Math.PI * HighPassHz / sampleRate);
        double h0 = 1.0 + k / HighPassQ + k * k;
        Ha1 = 2.0 * (k * k - 1.0) / h0;
        Ha2 = (1.0 - k / HighPassQ + k * k) / h0;
    }

    public double Sb0 { get; }
    public double Sb1 { get; }
    public double Sb2 { get; }
    public double Sa1 { get; }
    public double Sa2 { get; }
    public double Ha1 { get; }
    public double Ha2 { get; }
}
