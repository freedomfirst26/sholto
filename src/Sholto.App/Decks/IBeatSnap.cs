using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Decks;

/// <summary>Snaps a track position to a deck's beatgrid: the quantize every App area that places a position on
/// the grid shares. Positions are track seconds.</summary>
public interface IBeatSnap
{
    /// <summary>The beat nearest <paramref name="sec"/>; <paramref name="sec"/> unchanged when the grid is empty.
    /// Never before the start of the track: a nearest beat before 0 s gives the first beat at or after 0 s.</summary>
    double Nearest(Beatgrid grid, double sec);

    /// <summary>The first beat strictly after <paramref name="sec"/>; <paramref name="sec"/> unchanged when the grid
    /// is empty.</summary>
    double NextAfter(Beatgrid grid, double sec);
}
