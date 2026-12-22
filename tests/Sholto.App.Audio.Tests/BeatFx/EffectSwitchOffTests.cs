using Sholto.App.Audio.BeatFx;
using Sholto.App.Audio.Effects;
using Sholto.App.Audio.Tests.Signals;

namespace Sholto.App.Audio.Tests.BeatFx;

/// <summary>The Beat FX with no tail hand back the untouched input soon after they are switched off.</summary>
public sealed class EffectSwitchOffTests
{
    private readonly TestSignals _s = new();

    private DeckEffect NewEffect(string id) => id switch
    {
        "filter" => new FilterSweepEffect(null!, _s.Format, new EffectOutputStage(_s.Format), new BeatFxRackOptions()),
        "flanger" => new FlangerEffect(null!, _s.Format, new EffectOutputStage(_s.Format), new BeatFxRackOptions()),
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null),
    };

    [Theory]
    [InlineData("filter", FilterSweepEffect.EnabledParamId)]
    [InlineData("flanger", FlangerEffect.EnabledParamId)]
    public void Off_returns_exactly_the_input_after_10_ms(string id, int enabledParamId)
    {
        var effect = NewEffect(id);
        effect.SetParam(enabledParamId, 1);
        var noise = _s.Noise(0.2, seed: 21);
        Assert.True(_s.MaxDiff(_s.Run([effect], noise), noise) > 0.01f, $"the {id} should change the sound while on");

        effect.SetParam(enabledParamId, 0);
        _s.Run([effect], _s.Noise(0.01, seed: 22), block: 64);
        var after = _s.Noise(0.3, seed: 23);
        Assert.Equal(after, _s.Run([effect], after));
    }
}
