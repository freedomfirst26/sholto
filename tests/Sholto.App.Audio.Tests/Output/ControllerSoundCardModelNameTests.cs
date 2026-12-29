using Sholto.App.Audio.Output;
using Xunit;

namespace Sholto.App.Audio.Tests.Output;

/// <summary>The DDJ-FLX4's card is found by its maker's name too, which other models of that maker carry.</summary>
public class ControllerSoundCardModelNameTests
{
    private readonly ControllerSoundCard _card = new([["DDJ-FLX4", "AlphaTheta"], ["DDJ-400"], []], ["DDJ-FLX4", "DDJ-400", "DDJ-FLX10"]);

    [Theory]
    [InlineData("alsa_output.usb-AlphaTheta_Corporation_DDJ-FLX4-00.analog-surround-40", 0)]
    [InlineData("AlphaTheta Corporation Analog Surround 4.0", 0)]
    [InlineData("DDJ-400 Analog Surround 4.0", 1)]
    public void A_controllers_own_card_still_matches(string name, int rank) => Assert.Equal(rank, _card.Rank(name));

    [Fact]
    public void A_card_that_names_another_controller_is_not_taken_by_the_makers_name()
    {
        const string flx10 = "alsa_output.usb-AlphaTheta_Corporation_DDJ-FLX10-00.analog-stereo";

        Assert.False(_card.Matches(flx10));
        Assert.Equal(int.MaxValue, _card.Rank(flx10));
    }
}
