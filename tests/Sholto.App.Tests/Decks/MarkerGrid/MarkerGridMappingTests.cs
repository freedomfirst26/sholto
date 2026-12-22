using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Decks.MarkerGrid;

namespace Sholto.App.Tests.Decks.MarkerGrid;

/// <summary>Where a saved position goes when the DJ adjusts the grid: with the beat line it sits nearest.</summary>
public class MarkerGridMappingTests
{
    private const double Minutes3 = 180;
    private readonly MarkerGridMapping _mapping = new();

    private static Beatgrid Grid(double anchorSec, double bpm) => new(anchorSec, 60.0 / bpm, 4, Minutes3);

    [Fact]
    public void FineNudgeMovesCueWithIt() =>
        Assert.Equal(16.010, _mapping.Map(16.0, Grid(0, 120), Grid(0.010, 120)), 9);

    [Fact]
    public void WholeBeatNudgeLeavesCueOnTheAudio() =>
        Assert.Equal(16.0, _mapping.Map(16.0, Grid(0, 120), Grid(0.5, 120)), 9);

    [Fact]
    public void BpmEditMovesCueWithItsBeat() =>
        Assert.Equal(15.8678, _mapping.Map(16.0, Grid(0, 120), Grid(0, 121)), 4);

    [Fact]
    public void OffBeatCueKeepsItsFraction() =>
        Assert.Equal(16.26, _mapping.Map(16.25, Grid(0, 120), Grid(0.010, 120)), 9);

    [Fact]
    public void EmptyGridIsIdentity()
    {
        var empty = new Beatgrid(0, 0, 4, 0);
        Assert.Equal(16.0, _mapping.Map(16.0, empty, Grid(0.010, 120)));
        Assert.Equal(16.0, _mapping.Map(16.0, Grid(0, 120), empty));
    }

    [Fact]
    public void NeverNegative() =>
        Assert.Equal(0.0, _mapping.Map(0.0, Grid(0, 120), Grid(-0.010, 120)));
}
