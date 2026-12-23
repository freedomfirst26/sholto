using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.Data.VocalClash;

namespace Sholto.App.Analysis.Analyzers.Vocals;

/// <summary>Default <see cref="IVocalRegionMeter"/>. The stems are averaged down (mono, about 16 kHz); the
/// vocal-to-mix figure is the median per-frame RMS ratio of the vocal stem to drums + vocals + bass + other, and the
/// voiced fraction is the share of frames whose normalised autocorrelation peaks above the pitched threshold between
/// the pitch limits. Pure computation.</summary>
public sealed class VocalRegionMeter(IOptions<VocalRegionOptions> options) : IVocalRegionMeter
{
    private readonly VocalRegionOptions _options = options.Value;

    public VocalRegionMeasure Measure(StemSamples stems, int channels, int sampleRate, VocalRegion region)
    {
        int ch = Math.Max(1, channels);
        int totalFrames = stems.Length / ch;
        int first = Math.Clamp((int)(region.StartSec * sampleRate), 0, totalFrames);
        int last = Math.Clamp((int)(region.EndSec * sampleRate), first, totalFrames);
        int factor = Math.Max(1, sampleRate / _options.MeterRateHz);
        int n = (last - first) / factor;
        if (n <= 0) return new VocalRegionMeasure(double.NegativeInfinity, 0);
        double rate = sampleRate / (double)factor;

        ReadOnlySpan<float> drums = stems.Drums.Span, vocals = stems.Vocals.Span, bass = stems.Bass.Span, other = stems.Other.Span;
        var vocal = new float[n];
        var mix = new float[n];
        for (int i = 0; i < n; i++)
        {
            double v = 0, m = 0;
            for (int k = 0; k < factor; k++)
            {
                int frame = first + i * factor + k;
                for (int c = 0; c < ch; c++)
                {
                    int s = frame * ch + c;
                    float x = vocals[s];
                    v += x;
                    m += x + drums[s] + bass[s] + other[s];
                }
            }
            double div = factor * ch;
            vocal[i] = (float)(v / div);
            mix[i] = (float)(m / div);
        }

        return new VocalRegionMeasure(MedianRatioDb(vocal, mix), VoicedFraction(vocal, rate));
    }

    private double MedianRatioDb(float[] vocal, float[] mix)
    {
        int len = _options.MeterFrameSamples;
        var ratios = new List<double>();
        for (int start = 0; start < vocal.Length; start += len)
        {
            int count = Math.Min(len, vocal.Length - start);
            double v = 0, m = 0;
            for (int i = start; i < start + count; i++) { v += (double)vocal[i] * vocal[i]; m += (double)mix[i] * mix[i]; }
            if (m <= 0) continue;
            ratios.Add(10 * Math.Log10(Math.Max(v, 1e-20) / m));
        }
        if (ratios.Count == 0) return double.NegativeInfinity;
        ratios.Sort();
        int mid = ratios.Count / 2;
        return ratios.Count % 2 == 1 ? ratios[mid] : (ratios[mid - 1] + ratios[mid]) / 2;
    }

    private double VoicedFraction(float[] x, double rate)
    {
        int len = _options.MeterFrameSamples;
        int minLag = Math.Max(1, (int)(rate / _options.PitchMaxHz));
        int maxLag = Math.Min(len - 1, (int)(rate / _options.PitchMinHz));
        int frames = 0, voiced = 0;
        for (int start = 0; start + len <= x.Length; start += _options.PitchHopSamples)
        {
            frames++;
            if (PeakCorrelation(x, start, len, minLag, maxLag) > _options.VoicedCorrelation) voiced++;
        }
        return frames == 0 ? 0 : voiced / (double)frames;
    }

    private double PeakCorrelation(float[] x, int start, int len, int minLag, int maxLag)
    {
        double best = 0;
        for (int lag = minLag; lag <= maxLag; lag++)
        {
            double xy = 0, xx = 0, yy = 0;
            int end = start + len - lag;
            for (int i = start; i < end; i++)
            {
                double a = x[i], b = x[i + lag];
                xy += a * b; xx += a * a; yy += b * b;
            }
            double den = Math.Sqrt(xx * yy);
            if (den < 1e-12) continue;
            double r = xy / den;
            if (r > best) best = r;
        }
        return best;
    }
}
