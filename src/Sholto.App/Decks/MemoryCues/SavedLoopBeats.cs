using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Decks.MemoryCues;

/// <summary>See <see cref="ISavedLoopBeats"/>.</summary>
public sealed class SavedLoopBeats : ISavedLoopBeats
{
    // A loop length within this of a whole number of beats counts as whole beats.
    private const double WholeBeatToleranceSec = 1e-3;

    public double? WholeBeats(Beatgrid grid, double startSec, double endSec)
    {
        if (grid.IsEmpty || grid.BeatPeriodSec <= 0) return null;
        var length = endSec - startSec;
        var beats = Math.Round(length / grid.BeatPeriodSec);
        if (beats < 1) return null;
        return Math.Abs(length - beats * grid.BeatPeriodSec) <= WholeBeatToleranceSec ? beats : null;
    }
}
