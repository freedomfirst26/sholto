namespace Sholto.Music.Tests;

/// <summary>Exact equality throughout: these are the formulas the callers used to spell out, and moving them must not
/// change a bit of any answer.</summary>
public class BarGridTests
{
    // 120 BPM, first downbeat at half a second.
    private readonly BarGrid _grid = new(0.5, 2.0);

    [Theory]
    [InlineData(0, 0.5)]
    [InlineData(1, 2.5)]
    [InlineData(16, 32.5)]
    [InlineData(0.25, 1.0)]
    [InlineData(-1, -1.5)]
    public void A_bar_and_its_seconds_go_both_ways(double bar, double seconds)
    {
        Assert.Equal(seconds, _grid.SecondsAt(bar));
        Assert.Equal(bar, _grid.BarAt(seconds));
    }

    [Fact]
    public void Before_the_first_downbeat_the_bar_is_negative()
    {
        Assert.Equal(-0.25, _grid.BarAt(0));
        Assert.Equal(-1, Math.Floor(_grid.BarAt(0)));
    }

    [Fact]
    public void A_first_downbeat_more_than_a_bar_in_or_before_the_file_is_still_bar_0()
    {
        Assert.Equal(0, new BarGrid(7.3, 2.0).BarAt(7.3));
        Assert.Equal(0, new BarGrid(-0.7, 2.0).BarAt(-0.7));
        Assert.Equal(-3.65, new BarGrid(7.3, 2.0).BarAt(0), 9);
    }

    [Fact]
    public void Without_a_grid_there_is_no_finite_bar_and_every_bar_is_at_the_first_downbeat()
    {
        var none = default(BarGrid);

        Assert.False(none.HasGrid);
        Assert.Equal(double.PositiveInfinity, none.BarAt(10));
        Assert.True(double.IsNaN(none.BarAt(0)));
        Assert.Equal(0, none.SecondsAt(12));
    }

    [Theory]
    [InlineData(2.0, true)]
    [InlineData(0.0, false)]
    [InlineData(-1.0, false)]
    [InlineData(double.NaN, false)]
    public void There_is_a_grid_only_with_a_bar_longer_than_nothing(double barPeriodSec, bool expected) =>
        Assert.Equal(expected, new BarGrid(0, barPeriodSec).HasGrid);

    [Fact]
    public void Both_ways_match_the_callers_old_formulas_to_the_bit()
    {
        foreach (var bpm in new[] { 61.7, 87.35, 120, 124.03, 174.9 })
            foreach (var beatsPerBar in new[] { 3, 4 })
                foreach (var first in new[] { -0.31, 0, 0.0371, 1.913, 7.77 })
                {
                    double period = 60.0 / bpm * beatsPerBar;
                    var grid = new BarGrid(first, period);
                    for (int bar = -3; bar < 200; bar++)
                    {
                        Assert.Equal(first + bar * period, grid.SecondsAt(bar));
                        double seconds = bar * 1.37;
                        Assert.Equal((seconds - first) / period, grid.BarAt(seconds));
                    }
                }
    }
}
