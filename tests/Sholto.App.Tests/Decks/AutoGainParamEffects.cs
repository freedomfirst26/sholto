using Sholto.App.Audio.Effects;


namespace Sholto.App.Tests.Decks;

/// <summary>Deck effects that remember the last auto gain sent to TRIM (a real deck with no audio engine drops it).</summary>
internal sealed class AutoGainParamEffects(IDeckEffects inner) : IDeckEffects
{
    private readonly IDeckEffects _inner = inner;

    /// <summary>The last auto gain, in dB, or null if none was sent.</summary>
    public double? AutoGainDb { get; private set; }

    public IReadOnlyList<IDeckEffectInfo> Effects => _inner.Effects;

    public bool EchoActive => _inner.EchoActive;

    public void SetParam(string effectId, int paramId, double value)
    {
        if (effectId == TrimEffect.EffectKey && paramId == TrimEffect.AutoGainParamId) AutoGainDb = value;
        _inner.SetParam(effectId, paramId, value);
    }

    public void SetEq(int band, double value) => _inner.SetEq(band, value);

    public void SetEqCap(int band, double cap) => _inner.SetEqCap(band, cap);

    public double EqPosition(int band) => _inner.EqPosition(band);

    public void SetFilter(double position) => _inner.SetFilter(position);

    public void SetEcho(bool on) => _inner.SetEcho(on);

    public void ResetEcho() => _inner.ResetEcho();
}
