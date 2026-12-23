using System.Buffers;
using System.Numerics;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.App.Audio.Decoding;

namespace Sholto.App.Audio.Stems;

/// <summary>
/// Subtracting stems from a track only removes them if they are at the track's level and in time with it. This measures that
/// directly: the energy left over after the subtraction, against the track's, summed over a few stretches so a quiet one counts for
/// little. A stem at the wrong level or a shift of a few samples both show up as leftover.
/// <para>Reads about 16 s of the track, a few milliseconds of work; only a mismatch costs more (tens of milliseconds, to find the
/// shift for the log line). Runs on the analysis run's worker thread, never the audio thread.</para>
/// </summary>
public sealed class StemMixtureCheck(IOptions<StemMixtureOptions> options) : IStemMixtureCheck
{
    private const int Channels = AudioFileDecoder.TargetChannels;

    // Mean square below which a stretch is silence (-120 dBFS): silent stems agree with a silent track.
    private const double Silence = 1e-12;

    private readonly StemMixtureOptions _options = options.Value;

    public StemMixtureAgreement Check(StemSamples stems, ReadOnlySpan<float> mixture)
    {
        int frames = Math.Min(stems.Length, mixture.Length) / Channels;
        int stretch = Math.Min(frames, Math.Max(1, FramesIn(_options.StretchLength)));
        // A track shorter than all its stretches is compared whole, once.
        int count = (long)stretch * _options.Stretches >= frames ? 1 : Math.Max(1, _options.Stretches);
        if (count == 1) stretch = frames;

        double track = 0, sum = 0, left = 0, loudest = -1;
        int loudestStart = 0;
        for (int s = 0; s < count; s++)
        {
            // The middle of the s-th of count equal parts.
            int start = count == 1 ? 0 : (int)((2L * s + 1) * frames / (2 * count)) - stretch / 2;
            var (m, t, l) = Energies(stems, mixture, start * Channels, stretch * Channels);
            track += m;
            sum += t;
            left += l;
            if (m <= loudest) continue;
            loudest = m;
            loudestStart = start;
        }

        double floor = Silence * count * stretch * Channels + double.Epsilon;
        double leftoverDb = Db(Math.Max(left, floor) / Math.Max(track, floor));
        double levelDb = Db(Math.Max(track, floor) / Math.Max(sum, floor));
        bool agrees = left <= floor || leftoverDb <= _options.MaxLeftoverDb;
        return new StemMixtureAgreement(agrees, leftoverDb, levelDb, agrees ? 0 : Lag(stems, mixture, loudestStart, Math.Min(stretch, FramesIn(_options.StretchLength)), frames));
    }

    private int FramesIn(TimeSpan time) => (int)(time.TotalSeconds * AudioFileDecoder.TargetSampleRate);

    private double Db(double ratio) => 10 * Math.Log10(ratio);

    /// <summary>Energy of the track, of the stems' sum and of their difference over <paramref name="length"/> samples.</summary>
    private (double Track, double Sum, double Left) Energies(StemSamples stems, ReadOnlySpan<float> mixture, int start, int length)
    {
        var m = mixture.Slice(start, length);
        var d = stems.Drums.Span.Slice(start, length);
        var v = stems.Vocals.Span.Slice(start, length);
        var b = stems.Bass.Span.Slice(start, length);
        var o = stems.Other.Span.Slice(start, length);
        double track = 0, sum = 0, left = 0;
        int width = Vector<float>.Count;
        int i = 0;
        for (; i <= length - width; i += width)
        {
            var mix = new Vector<float>(m.Slice(i, width));
            var all = new Vector<float>(d.Slice(i, width)) + new Vector<float>(v.Slice(i, width))
                + new Vector<float>(b.Slice(i, width)) + new Vector<float>(o.Slice(i, width));
            var rest = mix - all;
            track += Vector.Dot(mix, mix);
            sum += Vector.Dot(all, all);
            left += Vector.Dot(rest, rest);
        }
        for (; i < length; i++)
        {
            float all = d[i] + v[i] + b[i] + o[i];
            float rest = m[i] - all;
            track += (double)m[i] * m[i];
            sum += (double)all * all;
            left += (double)rest * rest;
        }
        return (track, sum, left);
    }

    /// <summary>The shift at which the stems' sum looks most like the track, on the left channel of one stretch.</summary>
    private int Lag(StemSamples stems, ReadOnlySpan<float> mixture, int start, int length, int frames)
    {
        int reach = Math.Min(FramesIn(_options.MaxLag), Math.Max(0, (frames - 1) / 2));
        // Room on both sides of the stretch to slide it.
        start = Math.Clamp(start, reach, Math.Max(reach, frames - reach - length));
        length = Math.Min(length, frames - reach - start);
        if (length <= 0) return 0;

        var track = ArrayPool<float>.Shared.Rent(length);
        var sum = ArrayPool<float>.Shared.Rent(length + 2 * reach);
        try
        {
            for (int i = 0; i < length; i++) track[i] = mixture[(start + i) * Channels];
            for (int i = 0; i < length + 2 * reach; i++)
            {
                int at = (start - reach + i) * Channels;
                sum[i] = stems.Drums.Span[at] + stems.Vocals.Span[at] + stems.Bass.Span[at] + stems.Other.Span[at];
            }
            int best = 0;
            double most = double.NegativeInfinity;
            for (int lag = -reach; lag <= reach; lag++)
            {
                double match = Dot(track.AsSpan(0, length), sum.AsSpan(reach + lag, length));
                if (match <= most) continue;
                most = match;
                best = lag;
            }
            return best;
        }
        finally
        {
            ArrayPool<float>.Shared.Return(track);
            ArrayPool<float>.Shared.Return(sum);
        }
    }

    private double Dot(ReadOnlySpan<float> a, ReadOnlySpan<float> b)
    {
        double total = 0;
        int width = Vector<float>.Count;
        int i = 0;
        for (; i <= a.Length - width; i += width) total += Vector.Dot(new Vector<float>(a.Slice(i, width)), new Vector<float>(b.Slice(i, width)));
        for (; i < a.Length; i++) total += a[i] * b[i];
        return total;
    }
}
