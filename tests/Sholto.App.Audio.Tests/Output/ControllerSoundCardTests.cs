using Sholto.App.Audio.Output;
using Xunit;

namespace Sholto.App.Audio.Tests.Output;

public class ControllerSoundCardTests
{
    private readonly ControllerSoundCard _card = new([["DDJ-FLX4", "AlphaTheta"], ["DDJ-400"]]);

    [Theory]
    [InlineData("alsa_output.usb-AlphaTheta_Corporation_DDJ-FLX4-00.analog-surround-40", 0)]
    [InlineData("ddj-flx4 Analog Surround 4.0", 0)]
    [InlineData("DDJ-400 Analog Surround 4.0", 1)]
    public void A_controllers_card_matches_and_ranks_by_its_controller(string name, int rank)
    {
        Assert.True(_card.Matches(name));
        Assert.Equal(rank, _card.Rank(name));
    }

    [Theory]
    [InlineData("Built-in Audio Analog Stereo")]
    [InlineData("")]
    [InlineData(null)]
    public void Any_other_name_does_not_match(string? name)
    {
        Assert.False(_card.Matches(name));
        Assert.Equal(int.MaxValue, _card.Rank(name));
    }

    [Fact]
    public void An_empty_fragment_or_no_controller_matches_nothing()
    {
        Assert.False(new ControllerSoundCard([[""]]).Matches("Built-in Audio"));
        Assert.False(new ControllerSoundCard([]).Matches("DDJ-FLX4"));
    }
}
