using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Tests.Signals;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.Decks;

/// <summary>Automation's EQ cap multiplies the DJ's knob gain and never replaces the knob.</summary>
public sealed class DeckMixerEqCapTests
{
    private readonly BiquadEq3Band _eq;
    private readonly DeckMixer _mixer = new(() => new TrackAnalysis(), () => 1f);

    public DeckMixerEqCapTests()
    {
        var signals = new TestSignals();
        var chain = new DeckEffectFactoryBuilder().Build().DeckChain.Select(f => f(null!, signals.Format)).ToList();
        _eq = chain.OfType<BiquadEq3Band>().Single();
        _mixer.AttachModifiers(chain);
    }

    [Fact]
    public void Cap_multiplies_the_users_band_gain()
    {
        _mixer.SetEq(0, 0.75);
        Assert.Equal(1.5f, _eq.TargetGain(0), 5);

        _mixer.SetEqCap(0, 0.5);

        Assert.Equal(0.75f, _eq.TargetGain(0), 5);
        Assert.Equal(1f, _eq.TargetGain(1), 5);
    }

    [Fact]
    public void Cap_zero_kills_the_band()
    {
        _mixer.SetEq(2, 1.0);

        _mixer.SetEqCap(2, 0);

        Assert.Equal(0f, _eq.TargetGain(2));
    }

    [Fact]
    public void A_knob_move_keeps_the_cap()
    {
        _mixer.SetEqCap(1, 0.5);

        _mixer.SetEq(1, 1.0);

        Assert.Equal(1f, _eq.TargetGain(1), 5);
        _mixer.SetEqCap(1, 1);
        Assert.Equal(2f, _eq.TargetGain(1), 5);
    }

    [Fact]
    public void EqPosition_reports_the_knob_not_the_cap()
    {
        Assert.Equal(0.5, _mixer.EqPosition(0));
        _mixer.SetEq(0, 0.8);

        _mixer.SetEqCap(0, 0);

        Assert.Equal(0.8, _mixer.EqPosition(0));
    }
}
