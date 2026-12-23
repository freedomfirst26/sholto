using Microsoft.Extensions.Options;
using Sholto.App.Decks;

namespace Sholto.App.Tests.Decks;

public class AutoGainOptionsTests
{
    [Fact]
    public void Defaults_are_on_minus_10_LUFS_plus_9_minus_12_dB()
    {
        var o = new AutoGainOptions();
        Assert.True(o.OnByDefault);
        Assert.False(o.ShowChipByDefault);
        Assert.Equal(-10.0, o.TargetLufs);
        Assert.Equal(9.0, o.MaxBoostDb);
        Assert.Equal(12.0, o.MaxCutDb);
        Assert.Equal(2.0, o.RampDbPerSec);
    }

    [Theory]
    [InlineData(-10.0, 0.0)]
    [InlineData(-6.0, -4.0)]
    [InlineData(-16.0, 6.0)]
    [InlineData(-30.0, 9.0)]     // capped boost
    [InlineData(5.0, -12.0)]     // capped cut
    [InlineData(double.NaN, 0.0)]
    [InlineData(double.NegativeInfinity, 0.0)]
    public void The_level_is_target_minus_loudness_within_the_limits(double lufs, double expectedDb) =>
        Assert.Equal(expectedDb, new AutoGainLevel(Options.Create(new AutoGainOptions())).GainDbFor(lufs), 9);
}
