using Sholto.App.Audio.Effects;


namespace Sholto.TestSupport.Decks;

/// <summary>Deck effects that remember the echo switch and the automation caps. A real deck's echo does nothing until an audio engine
/// attaches its modifiers, so a test with no audio swaps this in to see the switch take.</summary>
internal sealed class RememberingEffects(IDeckEffects inner) : IDeckEffects
{
    private readonly IDeckEffects _inner = inner;

    public IReadOnlyList<IDeckEffectInfo> Effects => _inner.Effects;

    public bool EchoActive { get; private set; }

    public void SetParam(string effectId, int paramId, double value) => _inner.SetParam(effectId, paramId, value);

    /// <summary>The last automation cap per EQ band (0 low, 1 mid, 2 high); 1 = none.</summary>
    public double[] EqCaps { get; } = [1, 1, 1];

    public void SetEq(int band, double value) => _inner.SetEq(band, value);

    public void SetEqCap(int band, double cap)
    {
        EqCaps[band] = cap;
        _inner.SetEqCap(band, cap);
    }

    public double EqPosition(int band) => _inner.EqPosition(band);

    public void SetFilter(double position) => _inner.SetFilter(position);

    public void SetEcho(bool on) => EchoActive = on;

    public void ResetEcho() => EchoActive = false;
}
