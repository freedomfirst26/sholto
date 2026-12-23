using System.Globalization;
using System.Numerics;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Stems;
using Sholto.Data.Logging;

namespace Sholto.App.Audio.Stems;

/// <summary>
/// Makes separated stems mixture-consistent: rewrites the "other" stem as
/// <c>mixture - drums - vocals - bass</c>, so the four stems at unity sum back to the
/// original track (to float rounding, under -120 dB) instead of to the separation
/// model's estimate of it.
///
/// <para>The separation model's error (its HF loss, smearing, bleed it could not place)
/// moves into "other". Muting drums, vocals or bass still removes exactly that stem's
/// estimate; only "other" carries the residual. Without this, stem mode played the
/// model's resynthesis of the whole track the moment stems landed, audibly duller
/// than the original even with every stem up.</para>
///
/// <para>The subtraction uses the same float order as
/// <see cref="StemMixDataProvider"/>'s unity sum, <c>((drums + vocals) + bass) + other</c>,
/// so the round trip error is one rounding of each add. Frames past the end of the
/// mixture count as silence; frames past the shortest stem are not touched (the
/// provider never plays them).</para>
///
/// <para>The subtraction is only right when the stems are at the track's level and in time with it: anything else puts what is
/// missing from a stem into "other", where muting the stem cannot reach it, or an echo of the whole song. So a set whose level is
/// unknown (<see cref="StemSamples.MatchTrack"/> false) is never balanced, and any other set is measured first
/// (<see cref="IStemAgreementMeter"/>); past a limit the model's own "other" stays and a warning says by how much.</para>
///
/// <para>The "other" buffer is rewritten in place: it is a fresh
/// decode owned by this load, and no extra track-length buffer is allocated.</para>
/// </summary>
public sealed class StemMixtureBalancer(IStemAgreementMeter meter, IOptions<StemBalanceOptions> options, ILog log) : IStemMixtureBalancer
{
    private readonly IStemAgreementMeter _meter = meter;
    private readonly StemBalanceOptions _options = options.Value;
    private readonly ILog _log = log;

    /// <summary>Rewrites <paramref name="stems"/>' Other buffer in place and returns the same
    /// <see cref="StemSamples"/>. A null or empty mixture leaves the stems untouched (a load path
    /// that never held the whole track in memory).</summary>
    public StemSamples Balance(StemSamples stems, float[]? mixture) =>
        Balance(stems, mixture is null ? ReadOnlySpan<float>.Empty : mixture.AsSpan());

    /// <summary>As <see cref="Balance(StemSamples, float[])"/>, against the mixture's valid samples only (a pooled track buffer
    /// can be longer than its track). Reads the stems up to <see cref="StemSamples.Length"/>.</summary>
    public StemSamples Balance(StemSamples stems, ReadOnlySpan<float> mixture)
    {
        if (mixture.IsEmpty || !stems.MatchTrack || !Agrees(stems, mixture)) return stems;

        var d = stems.Drums.Span;
        var v = stems.Vocals.Span;
        var b = stems.Bass.Span;
        var o = stems.Other.Span;
        int length = stems.Length;
        int withMixture = Math.Min(length, mixture.Length);

        int width = Vector<float>.Count;
        int vectorEnd = withMixture - withMixture % width;
        int i = 0;
        for (; i < vectorEnd; i += width)
        {
            var sum = new Vector<float>(d.Slice(i, width)) + new Vector<float>(v.Slice(i, width)) + new Vector<float>(b.Slice(i, width));
            (new Vector<float>(mixture.Slice(i, width)) - sum).CopyTo(o.Slice(i, width));
        }
        for (; i < withMixture; i++)
            o[i] = mixture[i] - (d[i] + v[i] + b[i]);
        // Past the mixture's end the original is silent: cancel the other three stems there too.
        for (; i < length; i++)
            o[i] = 0f - (d[i] + v[i] + b[i]);

        return stems;
    }

    private bool Agrees(StemSamples stems, ReadOnlySpan<float> mixture)
    {
        if (_meter.Measure(stems, mixture) is not { } a) return true;
        bool level = a.LevelErrorDb <= _options.LevelErrorLimitDb;
        bool timing = a.TimingGainDb <= _options.TimingGainLimitDb;
        if (level && timing) return true;

        _log.Warn(string.Create(CultureInfo.InvariantCulture,
            $"stems do not match the track, playing them as separated: level error {a.LevelErrorDb:F1} dB (limit {_options.LevelErrorLimitDb:F1}), "
            + $"stems {a.LagFrames} samples late gaining {a.TimingGainDb:F1} dB (limit {_options.TimingGainLimitDb:F1}), leftover {a.LeftoverDb:F1} dB"));
        return false;
    }
}
