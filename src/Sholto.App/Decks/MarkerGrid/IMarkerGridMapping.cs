using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Decks.MarkerGrid;

/// <summary>Where a saved position goes when the DJ adjusts the beatgrid, keeping its fraction of a beat. A fine nudge
/// moves it by the nudge; a whole-beat nudge (a downbeat relabel) leaves it on the same audio; a BPM edit (same anchor,
/// new tempo) moves it with its beat, however far; a two-point grid (new anchor and tempo) moves it to the new beat
/// nearest the one it sat on. A loop keeps its length in beats.</summary>
public interface IMarkerGridMapping
{
    /// <summary>The new position of <paramref name="sec"/> after the grid went from <paramref name="before"/> to
    /// <paramref name="after"/>; never negative. Either grid empty: unchanged.</summary>
    double Map(double sec, Beatgrid before, Beatgrid after);

    /// <summary>The new end of a saved loop that ran from <paramref name="startSec"/> to <paramref name="endSec"/>: as
    /// many beats after the loop's new start (<see cref="Map"/>) as before. Either grid empty: unchanged.</summary>
    double MapEnd(double startSec, double endSec, Beatgrid before, Beatgrid after);
}
