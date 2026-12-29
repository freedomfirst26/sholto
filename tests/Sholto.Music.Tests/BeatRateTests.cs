namespace Sholto.Music.Tests;

/// <summary>Exact equality throughout, as in <see cref="BarGridTests"/>.</summary>
public class BeatRateTests
{
    private readonly double[] _tempos = [20, 61.7, 87.35, 120, 124.03, 128, 174.9, 400];

    [Theory]
    [InlineData(1, 0.5)]
    [InlineData(0.25, 0.125)]
    [InlineData(4, 2)]
    [InlineData(32, 16)]
    [InlineData(-4, -2)]
    [InlineData(0, 0)]
    public void Beats_and_seconds_go_both_ways_at_120(double beats, double seconds)
    {
        var rate = new BeatRate(120);

        Assert.Equal(seconds, rate.SecondsFor(beats));
        Assert.Equal(beats, rate.BeatsIn(seconds));
    }

    [Fact]
    public void Without_a_tempo_a_length_in_seconds_is_not_finite_and_no_beats_pass()
    {
        var none = new BeatRate(0);

        Assert.Equal(double.PositiveInfinity, none.SecondsFor(4));
        Assert.True(double.IsNaN(none.SecondsFor(0)));
        Assert.Equal(0, none.BeatsIn(10));
    }

    [Fact]
    public void Seconds_match_the_callers_old_formulas_to_the_bit()
    {
        foreach (var bpm in _tempos)
        {
            var rate = new BeatRate(bpm);
            Assert.Equal(60.0 / bpm, rate.SecondsFor(1));
            // A bar was written two ways. Four is a power of two, so the order does not matter.
            Assert.Equal(60.0 / bpm * 4.0, rate.SecondsFor(CommonTime.BeatsPerBar));
            Assert.Equal(4 * 60.0 / bpm, rate.SecondsFor(CommonTime.BeatsPerBar));
            foreach (var beats in new[] { -7.3, 0.25, 0.77, 3, 5, 16, 32 })
            {
                Assert.Equal(beats * 60.0 / bpm, rate.SecondsFor(beats));
                Assert.Equal(beats * 60 / bpm, rate.SecondsFor(beats));
            }
        }
    }

    [Fact]
    public void Beats_match_the_callers_old_formulas_to_the_bit()
    {
        foreach (var bpm in _tempos)
        {
            var rate = new BeatRate(bpm);
            foreach (var seconds in new[] { 0, 0.0167, 0.1, 1.9355, 73.21 })
            {
                Assert.Equal(seconds * bpm / 60.0, rate.BeatsIn(seconds));
                // The platter turns once per bar, and divided by 60 x 4 in one go.
                Assert.Equal(seconds * bpm / (60 * 4.0), rate.BeatsIn(seconds) / CommonTime.BeatsPerBar);
            }
        }
    }
}
