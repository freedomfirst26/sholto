using Sholto.App.Mixer;
using Sholto.App.Dsp;
using Xunit;

namespace Sholto.App.Tests.Mixer;

/// <summary>The headphones MIX knob's curve: the crossfader's equal-power one, exact at both ends.</summary>
public class MasterCueOutputTests
{
    private readonly ICrossfadeCurve _curve = new EqualPowerCrossfade();

    [Theory]
    [InlineData(0.0, 1f, 0f)]
    [InlineData(1.0, 0f, 1f)]
    [InlineData(-1.0, 1f, 0f)]
    [InlineData(2.0, 0f, 1f)]
    public void The_curve_ends_are_exact(double position, float a, float b)
    {
        _curve.ComputeGains(position, out float gainA, out float gainB);

        Assert.Equal(a, gainA);
        Assert.Equal(b, gainB);
    }

    [Fact]
    public void The_curve_is_unchanged_in_between()
    {
        _curve.ComputeGains(0.5, out float a, out float b);

        Assert.Equal((float)Math.Cos(Math.PI / 4), a);
        Assert.Equal((float)Math.Sin(Math.PI / 4), b);
    }

    [Fact]
    public void A_turn_before_the_engine_exists_is_kept_without_throwing()
    {
        var output = new MasterCueOutput(_curve);

        output.SetHeadphoneMix(1.0);
        output.SetMasterCue(true);

        Assert.Null(output.Engine);
    }
}
