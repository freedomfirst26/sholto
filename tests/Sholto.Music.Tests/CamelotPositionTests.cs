namespace Sholto.Music.Tests;

public class CamelotPositionTests
{
    [Theory]
    [InlineData(8, 8, 0)]
    [InlineData(8, 9, 1)]
    [InlineData(12, 1, 1)]
    [InlineData(1, 11, 2)]
    [InlineData(3, 9, 6)]
    [InlineData(2, 9, 5)]
    public void Steps_go_the_short_way_round_either_way(int from, int to, int steps)
    {
        Assert.Equal(steps, new CamelotPosition(from).StepsTo(new CamelotPosition(to)));
        Assert.Equal(steps, new CamelotPosition(to).StepsTo(new CamelotPosition(from)));
    }

    /// <summary>The two ways the callers used to work it out, over every pair of positions.</summary>
    [Fact]
    public void Every_pair_matches_both_old_formulas()
    {
        for (int a = 1; a <= 12; a++)
            for (int b = 1; b <= 12; b++)
            {
                int folded = Math.Abs(a - b);           // Key.Compatibility
                if (folded > 6) folded = 12 - folded;
                int shorter = Math.Min((a - b + 12) % 12, (b - a + 12) % 12);   // FitScorer.KeyScore

                int steps = new CamelotPosition(a).StepsTo(new CamelotPosition(b));

                Assert.Equal(folded, steps);
                Assert.Equal(shorter, steps);
            }
    }
}
