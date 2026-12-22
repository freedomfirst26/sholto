using Sholto.App.Audio.Effects;


namespace Sholto.App.Tests.BeatFx;

/// <summary>Deck effects that remember the last value set on each (effect, parameter), and every echo-pad Beats write, so a
/// test sees what the Beat FX unit and the pad echo told the rack.</summary>
internal sealed class RecordingDeckEffects : IDeckEffects
{
    public Dictionary<(string Effect, int Param), double> Last { get; } = [];

    public List<(string Effect, int Param, double Value)> Writes { get; } = [];

    public IReadOnlyList<IDeckEffectInfo> Effects { get; } = [new EchoInfo()];

    public bool EchoActive => false;

    public double this[string effect, int param] => Last[(effect, param)];

    public void SetParam(string effectId, int paramId, double value)
    {
        Last[(effectId, paramId)] = value;
        Writes.Add((effectId, paramId, value));
    }

    public void SetEq(int band, double value) { }

    public void SetFilter(double position) { }

    public void SetEcho(bool on) { }

    public void ResetEcho() { }

    /// <summary>The pad echo, with the Beats parameter the BEAT arrows walk today.</summary>
    private sealed class EchoInfo : IDeckEffectInfo
    {
        private readonly EffectParam[] _params = [new(1, "Beats", 0.125, 4.0, 0.5, EffectParamCurve.Linear)];

        public string EffectId => "echo";

        public ReadOnlySpan<EffectParam> Params => _params;
    }
}
