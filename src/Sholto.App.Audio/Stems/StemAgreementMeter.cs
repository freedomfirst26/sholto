using System.Buffers;
using System.Numerics;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decoding;

namespace Sholto.App.Audio.Stems;

/// <summary>See <see cref="IStemAgreementMeter"/>. Level: the leftover (track minus all four stems) is projected onto the four stems; what
/// lands there is stems at the wrong gain, and what does not is the model's own error, which is harmless. Timing: the leftover is
/// recomputed with the stem sum slid by every lag up to the limit; that is the slow half, so it is skipped when the whole leftover is
/// already under the level limit, where stems out of time cannot be. Sums run over all stretches together, so a quiet one weighs
/// little. Works in one small rented array, whatever the track's length.</summary>
public sealed class StemAgreementMeter(IOptions<StemBalanceOptions> options) : IStemAgreementMeter
{
    private const int Channels = AudioFileDecoder.TargetChannels;
    private const int StemCount = 4;
    // Mean square below which there is no sound to compare (-100 dBFS).
    private const double SilentPower = 1e-10;
    // Keeps the level fit solvable when a stem is silent or two are alike; far below anything a limit could see.
    private const double Ridge = 1e-9;
    private const double Floor = 1e-15;

    private readonly StemBalanceOptions _options = options.Value;

    /// <inheritdoc/>
    public StemAgreement? Measure(StemSamples stems, ReadOnlySpan<float> mixture)
    {
        int stretch = (int)(_options.StretchLength.TotalSeconds * AudioFileDecoder.TargetSampleRate);
        int slide = (int)(_options.MaxSlide.TotalSeconds * AudioFileDecoder.TargetSampleRate);
        int window = stretch + 2 * slide;
        int spare = Math.Min(stems.Length, mixture.Length) / Channels - window;
        if (spare < 0 || stretch <= 0 || _options.Stretches <= 0) return null;

        var gram = new double[StemCount, StemCount];
        var onStem = new double[StemCount];
        double track = 0, left = 0;
        var rented = ArrayPool<float>.Shared.Rent((window + stretch) * Channels);
        try
        {
            var sum = rented.AsSpan(0, window * Channels);
            var leftover = rented.AsSpan(window * Channels, stretch * Channels);
            for (int k = 0; k < _options.Stretches; k++)
            {
                int inner = StretchStart(k, spare) + slide * Channels;
                var original = mixture.Slice(inner, leftover.Length);
                Sum(stems, inner, leftover);
                for (int i = 0; i < leftover.Length; i++) leftover[i] = original[i] - leftover[i];

                track += Dot(original, original);
                left += Dot(leftover, leftover);
                AddLevels(stems, inner, leftover, gram, onStem);
            }

            double samples = (double)_options.Stretches * stretch * Channels;
            double stemPower = gram[0, 0] + gram[1, 1] + gram[2, 2] + gram[3, 3];
            if (track < SilentPower * samples || stemPower < SilentPower * samples) return null;

            double level = Decibels(Explained(gram, onStem) / track);
            if (Decibels(left / track) <= _options.LevelErrorLimitDb) return new StemAgreement(level, Decibels(left / track), 0, 0);

            var leftoverAtLag = new double[2 * slide + 1];
            for (int k = 0; k < _options.Stretches; k++)
            {
                int at = StretchStart(k, spare);
                Sum(stems, at, sum);
                AddLags(mixture.Slice(at + slide * Channels, leftover.Length), sum, leftoverAtLag);
            }
            int best = slide;
            for (int lag = 0; lag < leftoverAtLag.Length; lag++)
                if (leftoverAtLag[lag] < leftoverAtLag[best]) best = lag;
            double inTime = Decibels(leftoverAtLag[slide] / track);
            return new StemAgreement(level, inTime, best - slide, inTime - Decibels(leftoverAtLag[best] / track));
        }
        finally
        {
            ArrayPool<float>.Shared.Return(rented);
        }
    }

    // The samples before this stretch's slide room; the stretch itself starts one slide later.
    private int StretchStart(int k, int spareFrames) => (int)((k + 0.5) * spareFrames / _options.Stretches) * Channels;

    private void Sum(StemSamples stems, int at, Span<float> sum)
    {
        var d = stems.Drums.Span.Slice(at, sum.Length);
        var v = stems.Vocals.Span.Slice(at, sum.Length);
        var b = stems.Bass.Span.Slice(at, sum.Length);
        var o = stems.Other.Span.Slice(at, sum.Length);
        for (int i = 0; i < sum.Length; i++) sum[i] = d[i] + v[i] + b[i] + o[i];
    }

    private void AddLevels(StemSamples stems, int at, ReadOnlySpan<float> leftover, double[,] gram, double[] onStem)
    {
        for (int r = 0; r < StemCount; r++)
        {
            var row = Stem(stems, r).Slice(at, leftover.Length);
            onStem[r] += Dot(row, leftover);
            for (int c = r; c < StemCount; c++)
            {
                gram[r, c] += Dot(row, Stem(stems, c).Slice(at, leftover.Length));
                gram[c, r] = gram[r, c];
            }
        }
    }

    // |track - stems slid by lag|^2 = |track|^2 + |stems|^2 - 2 track.stems; the stems' power is kept up to date as the window slides.
    private void AddLags(ReadOnlySpan<float> original, ReadOnlySpan<float> sum, double[] leftoverAtLag)
    {
        double power = Dot(original, original);
        double sumPower = Dot(sum[..original.Length], sum[..original.Length]);
        for (int lag = 0; lag < leftoverAtLag.Length; lag++)
        {
            int from = lag * Channels;
            leftoverAtLag[lag] += Math.Max(0, power + sumPower - 2 * Dot(original, sum.Slice(from, original.Length)));
            if (lag == leftoverAtLag.Length - 1) break;
            for (int c = 0; c < Channels; c++)
            {
                double leaves = sum[from + c], enters = sum[from + original.Length + c];
                sumPower += enters * enters - leaves * leaves;
            }
        }
    }

    // The power of the leftover's projection onto the stems: b' A^-1 b, by elimination.
    private double Explained(double[,] gram, double[] onStem)
    {
        double ridge = Ridge * (gram[0, 0] + gram[1, 1] + gram[2, 2] + gram[3, 3]);
        for (int i = 0; i < StemCount; i++) gram[i, i] += ridge;
        double explained = 0;
        for (int p = 0; p < StemCount; p++)
        {
            explained += onStem[p] * onStem[p] / gram[p, p];
            for (int r = p + 1; r < StemCount; r++)
            {
                double factor = gram[r, p] / gram[p, p];
                for (int c = p; c < StemCount; c++) gram[r, c] -= factor * gram[p, c];
                onStem[r] -= factor * onStem[p];
            }
        }
        return explained;
    }

    private ReadOnlySpan<float> Stem(StemSamples stems, int index) => index switch
    {
        0 => stems.Drums.Span,
        1 => stems.Vocals.Span,
        2 => stems.Bass.Span,
        _ => stems.Other.Span,
    };

    // Summed in double per block, so a long stretch does not lose the small differences this is about.
    private double Dot(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        const int block = 1 << 12;
        double total = 0;
        for (int at = 0; at < a.Length; at += block)
        {
            int n = Math.Min(block, a.Length - at);
            total += Vector.Dot(Vector<float>.One, DotBlock(a.Slice(at, n), b.Slice(at, n), out float tail)) + tail;
        }
        return total;
    }

    private Vector<float> DotBlock(ReadOnlySpan<float> a, ReadOnlySpan<float> b, out float tail)
    {
        int width = Vector<float>.Count, i = 0;
        Vector<float> s0 = default, s1 = default, s2 = default, s3 = default;
        for (; i <= a.Length - 4 * width; i += 4 * width)
        {
            s0 += new Vector<float>(a[i..]) * new Vector<float>(b[i..]);
            s1 += new Vector<float>(a[(i + width)..]) * new Vector<float>(b[(i + width)..]);
            s2 += new Vector<float>(a[(i + 2 * width)..]) * new Vector<float>(b[(i + 2 * width)..]);
            s3 += new Vector<float>(a[(i + 3 * width)..]) * new Vector<float>(b[(i + 3 * width)..]);
        }
        tail = 0;
        for (; i < a.Length; i++) tail += a[i] * b[i];
        return s0 + s1 + s2 + s3;
    }

    private double Decibels(double ratio) => 10 * Math.Log10(Math.Max(ratio, Floor));
}
