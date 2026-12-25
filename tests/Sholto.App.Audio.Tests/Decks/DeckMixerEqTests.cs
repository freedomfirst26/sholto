using Sholto.App.Audio.Playback;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Mixing;
using Sholto.App.Audio.Tests.Signals;
using Sholto.TestSupport.Decks;

namespace Sholto.App.Audio.Tests.Decks;

/// <summary>The DJ's EQ knob is the whole of a band's gain.</summary>
public sealed class DeckMixerEqTests
{
    private readonly BiquadEq3Band _eq;
    private readonly SoundFlowDeckPlayback _playback = new ChainPlaybackBuilder().Build();
    private readonly DeckMixer _mixer;
    private readonly Action _attach;

    public DeckMixerEqTests()
    {
        _mixer = new DeckMixer(_playback, () => new TrackAnalysis(), () => 1f);
        var signals = new TestSignals();
        var chain = new DeckEffectFactoryBuilder().Build().DeckChain.Select(f => f(null!, signals.Format)).ToList();
        _eq = chain.OfType<BiquadEq3Band>().Single();
        _attach = () => _playback.AttachModifiers(chain);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.5, 1)]
    [InlineData(0.75, 1.5)]
    [InlineData(1, 2)]
    public void The_knob_sets_its_band_only(double knob, float gain)
    {
        _attach();

        _mixer.SetEq(0, knob);

        Assert.Equal(gain, _eq.TargetGain(0), 5);
        Assert.Equal(1f, _eq.TargetGain(1), 5);
    }

    [Fact]
    public void A_knob_turned_before_the_chain_exists_is_on_it_once_it_does()
    {
        _mixer.SetEq(2, 0.25);

        _attach();

        Assert.Equal(0.5f, _eq.TargetGain(2), 5);
    }
}
