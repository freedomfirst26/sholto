using Sholto.Data;

namespace Sholto.Interface.MainUI.Tests;

/// <summary>The auto gain chip beside the key lock: it shows the levelling the App says its own deck plays at, and
/// hides while none is applied.</summary>
[Collection(DeckViewModelCollection.Name)]
public class DeckViewModelAutoGainTests
{
    private readonly DeckViewModelRig rig = new();

    [Fact]
    public void Hidden_until_the_App_says_a_gain_is_applied()
    {
        Assert.False(rig.Deck.HasAutoGain);
        Assert.Equal("", rig.Deck.AutoGainText);

        rig.Bus.Publish(new DeckAutoGainChanged(0, false, 0.0, null));
        Assert.False(rig.Deck.HasAutoGain);
    }

    [Theory]
    [InlineData(-3.54, "\u22123.5 dB")]
    [InlineData(2.0, "+2.0 dB")]
    [InlineData(-0.04, "0.0 dB")]
    public void Shows_the_gain_with_a_sign(double db, string expected)
    {
        rig.Bus.Publish(new DeckAutoGainChanged(0, true, db, -8.0));

        Assert.True(rig.Deck.HasAutoGain);
        Assert.Equal(expected, rig.Deck.AutoGainText);
        Assert.Contains(nameof(rig.Deck.AutoGainText), rig.Changed);
    }

    [Fact]
    public void The_tip_names_the_tracks_loudness()
    {
        rig.Bus.Publish(new DeckAutoGainChanged(0, true, -4.0, -6.0));

        Assert.StartsWith("Auto gain \u22124.0 dB: this track measures \u22126.0 LUFS", rig.Deck.AutoGainTip);
    }

    [Fact]
    public void The_other_decks_gain_is_ignored()
    {
        rig.Bus.Publish(new DeckAutoGainChanged(1, true, -4.0, -6.0));

        Assert.False(rig.Deck.HasAutoGain);
    }
}
