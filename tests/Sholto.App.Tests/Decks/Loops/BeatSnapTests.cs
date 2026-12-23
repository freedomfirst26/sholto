using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Decks;

namespace Sholto.App.Tests.Decks.Loops;

/// <summary>Snapping a position to a 120 BPM grid (a beat every 0.5 s, anchored at 0.2 s).</summary>
public class BeatSnapTests
{
    private static readonly Beatgrid Grid = new(0.2, 0.5, 4, 180);
    private readonly BeatSnap _snap = new();

    [Theory]
    [InlineData(10.1, 10.2)]
    [InlineData(10.44, 10.2)]
    [InlineData(10.46, 10.7)]
    [InlineData(10.2, 10.2)]
    public void Nearest_IsTheNearestBeat(double sec, double expected) => Assert.Equal(expected, _snap.Nearest(Grid, sec), 9);

    [Fact]
    public void Nearest_BeforeTheTrack_IsTheFirstBeat() => Assert.Equal(0.2, _snap.Nearest(Grid, -0.2), 9);

    [Theory]
    [InlineData(10.1, 10.2)]
    [InlineData(10.2, 10.7)]
    [InlineData(10.69, 10.7)]
    [InlineData(0.0, 0.2)]
    public void NextAfter_IsStrictlyAfter(double sec, double expected) => Assert.Equal(expected, _snap.NextAfter(Grid, sec), 9);

    [Fact]
    public void EmptyGrid_LeavesThePositionAlone()
    {
        var empty = new Beatgrid(0, 0, 4, 0);

        Assert.Equal(10.13, _snap.Nearest(empty, 10.13));
        Assert.Equal(10.13, _snap.NextAfter(empty, 10.13));
    }
}
