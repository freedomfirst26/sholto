using Sholto.App.Audio.Output;
using Xunit;

namespace Sholto.App.Audio.Tests.Output;

/// <summary>The sound card names of the Hercules and Numark units, as their options give them, beside the DDJ-FLX4's.</summary>
public class HerculesNumarkSoundCardTests
{
    private readonly ControllerSoundCard _card = new(
        [
            ["DDJ-FLX4", "AlphaTheta"],
            ["DJControl Inpulse 200 Analog", "DJControl Inpulse 200 Multichannel", "DJControl_Inpulse_200-"],
            [],
        ],
        ["DDJ-FLX4", "DJControl Inpulse 200", "Party Mix"]);

    [Theory]
    [InlineData("alsa_output.usb-AlphaTheta_Corporation_DDJ-FLX4-00.analog-surround-40", 0)]
    [InlineData("DDJ-FLX4 Analog Surround 4.0", 0)]
    [InlineData("alsa_output.usb-Hercules_DJControl_Inpulse_200-00.analog-surround-40", 1)]
    [InlineData("DJControl Inpulse 200 Analog Surround 4.0", 1)]
    public void Each_card_is_its_own_controllers(string name, int rank) => Assert.Equal(rank, _card.Rank(name));

    [Theory]
    [InlineData("alsa_output.usb-Hercules_DJControl_Inpulse_200_MK2-00.analog-surround-40")]
    [InlineData("DJControl Inpulse 200 MK2 Analog Surround 4.0")]
    [InlineData("Party Mix Analog Surround 4.0")]
    [InlineData("Built-in Audio Analog Stereo")]
    public void An_mk2_and_a_unit_with_no_known_layout_are_ordinary_outputs(string name) => Assert.False(_card.Matches(name));
}
