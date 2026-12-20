using Microsoft.Extensions.Options;

namespace Sholto.App.Decks;

/// <inheritdoc cref="IAutoGainLevel"/>
public sealed class AutoGainLevel : IAutoGainLevel
{
    private readonly double _targetLufs;
    private readonly double _maxBoostDb;
    private readonly double _maxCutDb;

    public AutoGainLevel(IOptions<AutoGainOptions> options)
    {
        var o = options.Value;
        _targetLufs = o.TargetLufs;
        _maxBoostDb = Math.Max(0.0, o.MaxBoostDb);
        _maxCutDb = Math.Max(0.0, o.MaxCutDb);
    }

    public double GainDbFor(double loudnessLufs) =>
        double.IsFinite(loudnessLufs) ? Math.Clamp(_targetLufs - loudnessLufs, -_maxCutDb, _maxBoostDb) : 0.0;
}
