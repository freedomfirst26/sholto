using Sholto.App.Audio.Effects;

namespace Sholto.App.Audio.Tests.Effects;

/// <summary>A chain effect that records every tempo pushed to it and leaves the sound alone.</summary>
internal sealed class TempoSpyEffect : DeckEffect, ITempoSyncedEffect
{
    public TempoSpyEffect(IEffectOutputStage stage) : base(stage) { }

    public List<double> Tempos { get; } = [];

    public override string EffectId => "tempospy";

    public void SetTempo(double bpm) => Tempos.Add(bpm);

    protected override void SetEffectParam(int paramId, double value) { }

    protected override void ResetState() { }

    protected override void ProcessBuffer(Span<float> buffer, int channels) { }
}
