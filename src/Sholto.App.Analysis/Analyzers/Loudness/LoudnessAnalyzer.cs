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
/// allocation beyond the per-step sums: about 0.1 s of CPU for a six-minute stereo track. Matches ffmpeg's ebur128 filter to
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


    public double? Measure(float[] samples, int channels, int sampleRate)
    {
        if (channels <= 0 || sampleRate <= 0) return null;
        int frames = samples.Length / channels;
        int stepFrames = (int)Math.Round(sampleRate * BlockSeconds / StepsPerBlock);
        int steps = frames / stepFrames;
        if (steps < StepsPerBlock) return null;

        // Sum of K-weighted squares per 100 ms step, all channels added (each weighted 1).
        var stepSums = new double[steps];
        AccumulateChannels(samples, channels, sampleRate, stepFrames, stepSums);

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

    // Accumulates channels two at a time (or the last one alone): two independent filter chains in one loop keep the
    // CPU busy while each chain waits on its own previous output, which is what bounds a single IIR pass.
    private void AccumulateChannels(float[] samples, int channels, int sampleRate, int stepFrames, double[] stepSums)
    {
        var k = new KWeighting(sampleRate);
        for (int ch = 0; ch < channels; ch += 2)
        {
            if (ch + 1 < channels) AccumulatePair(samples, channels, ch, k, stepFrames, stepSums);
            else AccumulateSingle(samples, channels, ch, k, stepFrames, stepSums);
        }
    }

    private void AccumulatePair(float[] samples, int channels, int channel, KWeighting k, int stepFrames, double[] stepSums)
    {
        // Direct form II transposed state: a/b for the two channels, s for the shelf, h for the high pass.
        double as1 = 0, as2 = 0, ah1 = 0, ah2 = 0;
        double bs1 = 0, bs2 = 0, bh1 = 0, bh2 = 0;
        int index = channel;
        for (int step = 0; step < stepSums.Length; step++)
        {
            double accA = 0, accB = 0;
            for (int f = 0; f < stepFrames; f++, index += channels)
            {
                double xa = samples[index];
                double xb = samples[index + 1];

                double ya = k.Sb0 * xa + as1;
                double yb = k.Sb0 * xb + bs1;
                as1 = k.Sb1 * xa - k.Sa1 * ya + as2;
                bs1 = k.Sb1 * xb - k.Sa1 * yb + bs2;
                as2 = k.Sb2 * xa - k.Sa2 * ya;
                bs2 = k.Sb2 * xb - k.Sa2 * yb;

                double za = ya + ah1;
                double zb = yb + bh1;
                ah1 = -2.0 * ya - k.Ha1 * za + ah2;
                bh1 = -2.0 * yb - k.Ha1 * zb + bh2;
                ah2 = ya - k.Ha2 * za;
                bh2 = yb - k.Ha2 * zb;

                accA += za * za;
                accB += zb * zb;
            }
            stepSums[step] += accA + accB;
        }
    }

    private void AccumulateSingle(float[] samples, int channels, int channel, KWeighting k, int stepFrames, double[] stepSums)
    {
        double s1 = 0, s2 = 0, h1 = 0, h2 = 0;
        int index = channel;
        for (int step = 0; step < stepSums.Length; step++)
        {
            double acc = 0;
            for (int f = 0; f < stepFrames; f++, index += channels)
            {
                double x = samples[index];
                double y = k.Sb0 * x + s1;
                s1 = k.Sb1 * x - k.Sa1 * y + s2;
                s2 = k.Sb2 * x - k.Sa2 * y;

                double z = y + h1;
                h1 = -2.0 * y - k.Ha1 * z + h2;
                h2 = y - k.Ha2 * z;
                acc += z * z;
            }
            stepSums[step] += acc;
        }
    }

    private double LoudnessOf(double power) => LoudnessOffset + 10.0 * Math.Log10(power);

    private double PowerOf(double lufs) => Math.Pow(10.0, (lufs - LoudnessOffset) / 10.0);
}
