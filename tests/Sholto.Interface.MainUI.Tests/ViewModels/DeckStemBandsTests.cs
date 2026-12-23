using Sholto.Interface.MainUI.ViewModels;

namespace Sholto.Interface.MainUI.Tests.ViewModels;

/// <summary>Which band greys for which stem: the band SHIFT + that EQ knob rides on the DDJ-FLX4
/// (LOW drums, MID instrumental, HI vocals).</summary>
public class DeckStemBandsTests
{
    [Fact]
    public void Nothing_is_greyed_while_every_stem_is_up()
    {
        var bands = new DeckStemBands(0.05);

        Assert.False(bands.LowDown);
        Assert.False(bands.MidDown);
        Assert.False(bands.HighDown);
        Assert.Null(bands.Tip);
    }

    [Theory]
    [InlineData(0, true, false, false, "Bass band: drums stem down")]
    [InlineData(2, false, true, false, "Mid band: instrumental stem down")]
    [InlineData(1, false, false, true, "High band: vocals stem down")]
    public void A_muted_stem_greys_the_band_its_shift_knob_rides(int stem, bool low, bool mid, bool high, string tip)
    {
        var bands = new DeckStemBands(0.05);

        Assert.True(bands.SetMuted(stem, true));

        Assert.Equal((low, mid, high), (bands.LowDown, bands.MidDown, bands.HighDown));
        Assert.Equal(tip, bands.Tip);
    }

    [Fact]
    public void A_level_at_or_under_the_down_level_greys_the_band_and_coming_back_up_restores_it()
    {
        var bands = new DeckStemBands(0.05);

        Assert.False(bands.SetLevel(0, 0.5));
        Assert.True(bands.SetLevel(0, 0.05));
        Assert.True(bands.LowDown);
        Assert.False(bands.SetLevel(0, 0.0));
        Assert.True(bands.SetLevel(0, 0.06));
        Assert.False(bands.LowDown);
    }

    [Fact]
    public void Unmuting_a_stem_still_turned_down_keeps_its_band_greyed()
    {
        var bands = new DeckStemBands(0.05);
        bands.SetLevel(1, 0.0);
        bands.SetMuted(1, true);

        Assert.False(bands.SetMuted(1, false));
        Assert.True(bands.HighDown);
    }

    [Fact]
    public void Every_greyed_band_gets_a_line_in_the_tip()
    {
        var bands = new DeckStemBands(0.05);
        bands.SetMuted(0, true);
        bands.SetMuted(1, true);

        Assert.Equal($"Bass band: drums stem down{Environment.NewLine}High band: vocals stem down", bands.Tip);
    }

    [Fact]
    public void A_stem_outside_the_three_is_ignored()
    {
        var bands = new DeckStemBands(0.05);

        Assert.False(bands.SetMuted(3, true));
        Assert.False(bands.SetLevel(-1, 0.0));
        Assert.Null(bands.Tip);
    }
}
