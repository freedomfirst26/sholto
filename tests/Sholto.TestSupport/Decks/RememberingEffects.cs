using Sholto.App.Audio.Effects;


namespace Sholto.TestSupport.Decks;

/// <summary>Deck effects that remember the echo switch and count what sets the EQ and the filter. A real deck's echo does nothing until an audio engine
/// attaches its modifiers, so a test with no audio swaps this in to see the switch take.</summary>
internal sealed class RememberingEffects(IDeckEffects inner) : IDeckEffects
{
    private readonly IDeckEffects _inner = inner;

    public IReadOnlyList<IDeckEffectInfo> Effects => _inner.Effects;

    public bool EchoActive { get; private set; }

    public void SetParam(string effectId, int paramId, double value) => _inner.SetParam(effectId, paramId, value);

    /// <summary>How often <see cref="SetEq"/> or <see cref="SetFilter"/> was called.</summary>
    public int EqAndFilterWrites { get; private set; }

    public void SetEq(int band, double value)
    {
        EqAndFilterWrites++;
        _inner.SetEq(band, value);
    }

    public void SetFilter(double position)
    {
        EqAndFilterWrites++;
        _inner.SetFilter(position);
    }

    public void SetEcho(bool on) => EchoActive = on;

    public void ResetEcho() => EchoActive = false;
}
