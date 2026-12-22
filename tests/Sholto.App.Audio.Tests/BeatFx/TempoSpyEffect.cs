using Sholto.App.Audio.Effects;

namespace Sholto.App.Audio.Tests.BeatFx;

/// <summary>A chain effect that records every tempo pushed to it and leaves the sound alone.</summary>
internal sealed class TempoSpyEffect : DeckEffect, ITempoSyncedEffect
{
    private readonly EffectParam[] _params;

    public TempoSpyEffect(IEffectOutputStage stage) : base(stage)
    {
        _params = [MixParam];
    }

    public List<double> Tempos { get; } = [];

    public override string EffectId => "tempospy";

    public override ReadOnlySpan<EffectParam> Params => _params;

    public void SetTempo(double bpm) => Tempos.Add(bpm);

    protected override void SetEffectParam(int paramId, double value) { }

    protected override void ResetState() { }

    protected override void ProcessBuffer(Span<float> buffer, int channels) { }

    public override float ProcessSample(float sample, int channel) => sample;
}
