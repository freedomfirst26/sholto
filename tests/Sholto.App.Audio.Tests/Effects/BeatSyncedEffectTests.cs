using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Tests.Signals;
using Sholto.Data.Effects;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.Effects;

/// <summary>The control side echo, roll, reverb, flanger and filter sweep share: length, tempo and switch.</summary>
public class BeatSyncedEffectTests
{
    private readonly TestSignals _s = new();

    private BeatSyncedEffect New(string id) => new DeckEffectFactoryBuilder().Build().DeckChain
        .Select(f => f(null!, _s.Format)).OfType<BeatSyncedEffect>().Single(e => e.EffectId == id);

    private float[] Render(BeatSyncedEffect effect) => _s.Run([effect], _s.Noise(1.0, seed: 11));

    [Theory]
    [InlineData(DeckEffectIds.Echo)]
    [InlineData(DeckEffectIds.Roll)]
    [InlineData(DeckEffectIds.Reverb)]
    [InlineData(DeckEffectIds.Flanger)]
    [InlineData(DeckEffectIds.FilterSweep)]
    public void Beats_start_at_the_default_and_clamp_to_the_effects_own_row(string id)
    {
        var effect = New(id);
        var row = effect.Params.ToArray().Single(p => p.Id == BeatSyncedEffect.BeatsParamId);
        Assert.Equal(row.Default, effect.Beats);

        effect.SetParam(BeatSyncedEffect.BeatsParamId, row.Max * 2);
        Assert.Equal(row.Max, effect.Beats);
        effect.Beats = row.Min / 2;
        Assert.Equal(row.Min, effect.Beats);
    }

    [Theory]
    [InlineData(DeckEffectIds.Echo)]
    [InlineData(DeckEffectIds.Roll)]
    [InlineData(DeckEffectIds.Reverb)]
    [InlineData(DeckEffectIds.Flanger)]
    [InlineData(DeckEffectIds.FilterSweep)]
    public void An_unknown_tempo_plays_as_128(string id)
    {
        float[] At(double bpm)
        {
            var effect = New(id);
            effect.Beats = 1;
            effect.SetTempo(90);
            effect.SetTempo(bpm);
            effect.SetEnabled(true);
            return Render(effect);
        }

        var at128 = At(128);
        Assert.NotEqual(at128, At(90));
        Assert.Equal(at128, At(0));
        Assert.Equal(at128, At(double.NaN));
    }

    [Theory]
    [InlineData(DeckEffectIds.Echo)]
    [InlineData(DeckEffectIds.Roll)]
    [InlineData(DeckEffectIds.Reverb)]
    [InlineData(DeckEffectIds.Flanger)]
    [InlineData(DeckEffectIds.FilterSweep)]
    public void A_reset_switches_the_effect_off(string id)
    {
        var effect = New(id);
        effect.Beats = 1;
        effect.SetParam(BeatSyncedEffect.EnabledParamId, 1);
        var input = _s.Noise(1.0, seed: 11);
        Assert.NotEqual(input, Render(effect));

        effect.RequestReset();
        _s.Run([effect], _s.Silence(0.1)); // the reset's own fade out and in

        Assert.Equal(input, Render(effect));
    }
}
