using Sholto.App.Library.Rekordbox;
using Sholto.Data.Mixer;

namespace Sholto.App.Library.Tests.Rekordbox;

public class RekordboxCueColoursTests
{
    private readonly RekordboxCueColours _colours = new();

    [Theory]
    [InlineData(230, 40, 40, CueColour.Red)]
    [InlineData(255, 140, 0, CueColour.Orange)]
    [InlineData(40, 226, 20, CueColour.Green)]
    [InlineData(48, 90, 255, CueColour.Blue)]
    [InlineData(180, 50, 255, CueColour.Purple)]
    [InlineData(255, 0, 170, CueColour.Pink)]
    [InlineData(16, 177, 118, CueColour.Aqua)]
    [InlineData(195, 175, 4, CueColour.Yellow)]
    public void A_saturated_colour_maps_to_the_cue_colour_nearest_in_hue(byte r, byte g, byte b, CueColour expected) =>
        Assert.Equal(expected, _colours.Nearest(new RekordboxRgb(r, g, b)));

    [Theory]
    [InlineData(128, 128, 128)]
    [InlineData(0, 0, 0)]
    [InlineData(255, 255, 255)]
    [InlineData(30, 5, 5)]
    public void Grey_or_very_dark_gives_no_colour(byte r, byte g, byte b) =>
        Assert.Null(_colours.Nearest(new RekordboxRgb(r, g, b)));
}
