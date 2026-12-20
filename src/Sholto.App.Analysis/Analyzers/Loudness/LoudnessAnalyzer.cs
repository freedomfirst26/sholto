namespace Sholto.App.Analysis.Analyzers.Loudness;

/// <summary>
/// Integrated loudness per ITU-R BS.1770-4 (what EBU R128 and every streaming service call LUFS): each channel is
/// K-weighted (a +4 dB high shelf above ~1.7 kHz, then a ~38 Hz high pass), squared, and averaged over 400 ms blocks
/// that overlap by 75 % (a 100 ms step). Blocks quieter than -70 LUFS are dropped (absolute gate), then blocks more
/// than 10 LU under the loudness of what is left (relative gate); the answer is the loudness of the blocks that pass
/// both. Channels are weighted 1 (left/right; Sholto decodes to stereo, so no surround weights are needed).
///
/// The filter coefficients are derived for the track's own sample rate (the BS.1770 analogue prototypes, as
/// libebur128 does), so 44.1 and 48 kHz read alike. One pass over the samples, two biquads per channel, no
/// allocation beyond the per-step sums: about 50 ms of CPU for a six-minute track. Matches ffmpeg's ebur128 filter to
/// within 0.1 LU on music.
/// </summary>
public sealed class LoudnessAnalyzer : ILoudnessAnalyzer
{
    // BS.1770-4 facts, not tunables.
    private const double BlockSeconds = 0.4;
    private const int StepsPerBlock = 4;
    private const double AbsoluteGateLufs = -70.0;
    private const double RelativeGateLu = -10.0;
    private const double LoudnessOffset = -0.691;

    // The K-weighting prototypes (stage 1: high shelf; stage 2: RLB high pass), as derived in libebur128.
    private const double ShelfHz = 1681.974450955533;
    private const double ShelfGainDb = 3.999843853973347;
    private const double ShelfQ = 0.7071752369554196;
    private const double ShelfVbExponent = 0.4996667741545416;
    private const double HighPassHz = 38.13547087602444;
    private const double HighPassQ = 0.5003270373238773;

    public double? Measure(float[] samples, int channels, int sampleRate)
    {
        if (channels <= 0 || sampleRate <= 0) return null;
        int frames = samples.Length / channels;
        int stepFrames = (int)Math.Round(sampleRate * BlockSeconds / StepsPerBlock);
        int steps = frames / stepFrames;
        if (steps < StepsPerBlock) return null;

        // Sum of K-weighted squares per 100 ms step, all channels added (each weighted 1).
        var stepSums = new double[steps];
        for (int ch = 0; ch < channels; ch++)
            AccumulateChannel(samples, channels, ch, sampleRate, stepFrames, stepSums);

        int blocks = steps - StepsPerBlock + 1;
        double blockFrames = stepFrames * StepsPerBlock;
        var blockPower = new double[blocks];
        double window = 0;
        for (int i = 0; i < StepsPerBlock - 1; i++) window += stepSums[i];
        for (int b = 0; b < blocks; b++)
        {
            window += stepSums[b + StepsPerBlock - 1];
            blockPower[b] = window / blockFrames;
            window -= stepSums[b];
        }

        double absoluteGatePower = PowerOf(AbsoluteGateLufs);
        double sum = 0;
        int count = 0;
        foreach (var p in blockPower)
            if (p > absoluteGatePower) { sum += p; count++; }
        if (count == 0) return null;

        double relativeGatePower = PowerOf(LoudnessOf(sum / count) + RelativeGateLu);
        double gatedSum = 0;
        int gatedCount = 0;
        foreach (var p in blockPower)
            if (p > absoluteGatePower && p > relativeGatePower) { gatedSum += p; gatedCount++; }
        return gatedCount == 0 ? null : LoudnessOf(gatedSum / gatedCount);
    }

    private void AccumulateChannel(float[] samples, int channels, int channel, int sampleRate, int stepFrames, double[] stepSums)
    {
        // Stage 1: the high shelf.
        double k = Math.Tan(Math.PI * ShelfHz / sampleRate);
        double vh = Math.Pow(10.0, ShelfGainDb / 20.0);
        double vb = Math.Pow(vh, ShelfVbExponent);
        double a0 = 1.0 + k / ShelfQ + k * k;
        double sb0 = (vh + vb * k / ShelfQ + k * k) / a0;
        double sb1 = 2.0 * (k * k - vh) / a0;
        double sb2 = (vh - vb * k / ShelfQ + k * k) / a0;
        double sa1 = 2.0 * (k * k - 1.0) / a0;
        double sa2 = (1.0 - k / ShelfQ + k * k) / a0;

        // Stage 2: the high pass (numerator 1, -2, 1).
        k = Math.Tan(Math.PI * HighPassHz / sampleRate);
        double h0 = 1.0 + k / HighPassQ + k * k;
        double ha1 = 2.0 * (k * k - 1.0) / h0;
        double ha2 = (1.0 - k / HighPassQ + k * k) / h0;

        // Direct form II transposed state.
        double s1 = 0, s2 = 0, h1 = 0, h2 = 0;
        int steps = stepSums.Length;
        int index = channel;
        for (int step = 0; step < steps; step++)
        {
            double acc = 0;
            for (int f = 0; f < stepFrames; f++, index += channels)
            {
                double x = samples[index];
                double y = sb0 * x + s1;
                s1 = sb1 * x - sa1 * y + s2;
                s2 = sb2 * x - sa2 * y;

                double z = y + h1;
                h1 = -2.0 * y - ha1 * z + h2;
                h2 = y - ha2 * z;
                acc += z * z;
            }
            stepSums[step] += acc;
        }
    }

    private double LoudnessOf(double power) => LoudnessOffset + 10.0 * Math.Log10(power);

    private double PowerOf(double lufs) => Math.Pow(10.0, (lufs - LoudnessOffset) / 10.0);
}
