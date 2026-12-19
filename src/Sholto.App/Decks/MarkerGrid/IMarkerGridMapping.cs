using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Decks.MarkerGrid;

/// <summary>Where a saved position goes when the DJ adjusts the beatgrid: it moves with the beat line it sits nearest,
/// keeping its fraction of a beat. A fine nudge moves it by the nudge; a whole-beat nudge (a downbeat relabel) leaves it
/// on the same audio; a BPM edit moves it with its beat.</summary>
public interface IMarkerGridMapping
{
    /// <summary>The new position of <paramref name="sec"/> after the grid went from <paramref name="before"/> to
    /// <paramref name="after"/>; never negative. Either grid empty: unchanged.</summary>
    double Map(double sec, Beatgrid before, Beatgrid after);
}
