using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Decks;

/// <summary>See <see cref="IBeatSnap"/>.</summary>
public sealed class BeatSnap : IBeatSnap
{
    public double Nearest(Beatgrid grid, double sec)
    {
        if (grid.IsEmpty) return sec;
        var beat = grid.BeatAt(grid.NearestBeatIndex(sec));
        return beat < 0 ? NextAfter(grid, beat) : beat;
    }

    public double NextAfter(Beatgrid grid, double sec)
    {
        if (grid.IsEmpty) return sec;
        var index = (int)Math.Floor((sec - grid.FirstDownbeatSec) / grid.BeatPeriodSec);
        // The division can land a hair either side of a beat: step until the beat is strictly after sec.
        while (grid.BeatAt(index) <= sec) index++;
        while (grid.BeatAt(index - 1) > sec) index--;
        return grid.BeatAt(index);
    }
}
