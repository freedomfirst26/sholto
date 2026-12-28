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
    private readonly RecordingDeckPlayback _playback = new();
    private readonly DeckMixer _mixer;

    public DeckMixerEqTests()
    {
        _mixer = new DeckMixer(_playback, () => new TrackAnalysis(), () => 1f);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.5, 1)]
    [InlineData(0.75, 1.5)]
    [InlineData(1, 2)]
    public void The_knob_sets_its_band_only(double knob, float gain)
    {
        _playback.AttachEffects();

        _mixer.SetEq(0, knob);

        Assert.Equal(gain, (float)_playback.EqGain(0), 5);
        Assert.Equal(1f, (float)_playback.EqGain(1), 5);
    }

    [Fact]
    public void A_knob_turned_before_the_chain_exists_is_on_it_once_it_does()
    {
        _mixer.SetEq(2, 0.25);

        _playback.AttachEffects();

        Assert.Equal(0.5f, (float)_playback.EqGain(2), 5);
    }
}
