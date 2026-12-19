using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Decks.MemoryCues;

/// <summary>A saved loop's length in beats of the deck's grid, for the loop engine's beat count.</summary>
public interface ISavedLoopBeats
{
    /// <summary>The length from <paramref name="startSec"/> to <paramref name="endSec"/> in grid beats when that is a
    /// whole number within 1 ms; null when it is not, or the grid is empty.</summary>
    double? WholeBeats(Beatgrid grid, double startSec, double endSec);
}
