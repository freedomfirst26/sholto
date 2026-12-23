using Sholto.App.Analysis.Stems;
using Sholto.Data.Logging;

namespace Sholto.App.Audio.Stems;

/// <summary>The balancer the decks use: <paramref name="inner"/>, but only for stems that match the track. Subtracting stems that are
/// too quiet leaves part of them in Other, and stems that are late put an echo of the whole song there; such stems keep the model's
/// own Other instead, which plays slightly duller than the original with every stem up but mutes cleanly. Stems not at their true
/// level (<see cref="StemSamples.AtTrueLevel"/>) are never subtracted.</summary>
public sealed class CheckedStemMixtureBalancer(IStemMixtureBalancer inner, IStemMixtureCheck check, ILog log) : IStemMixtureBalancer
{
    private readonly IStemMixtureBalancer _inner = inner;
    private readonly IStemMixtureCheck _check = check;
    private readonly ILog _log = log;

    public StemSamples Balance(StemSamples stems, float[]? mixture) =>
        Balance(stems, mixture is null ? ReadOnlySpan<float>.Empty : mixture.AsSpan());

    public StemSamples Balance(StemSamples stems, ReadOnlySpan<float> mixture)
    {
        if (mixture.IsEmpty || stems.Length == 0) return stems;
        if (!stems.AtTrueLevel)
        {
            _log.Info("stems from an older version: playing the model's own Other");
            return stems;
        }

        var agreement = _check.Check(stems, mixture);
        if (agreement.Agrees) return _inner.Balance(stems, mixture);

        _log.Warn(FormattableString.Invariant(
            $"the stems do not match the track, playing the model's own Other: {agreement.LeftoverDb:F1} dB left over, track {agreement.LevelDb:+0.0;-0.0} dB against the stems' sum, stems {agreement.LagFrames} samples late"));
        return stems;
    }
}
