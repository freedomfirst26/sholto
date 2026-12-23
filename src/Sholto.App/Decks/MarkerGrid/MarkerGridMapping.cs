using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Decks.MarkerGrid;

/// <summary>See <see cref="IMarkerGridMapping"/>. Same anchor: the tempo alone changed, so the position keeps its beat
/// number counted from that anchor, which any later tempo change undoes exactly. Otherwise the position's nearest old
/// beat is found, then the new beat nearest that old beat's time: so the grid moving by less than half a beat carries
/// the position along, and a whole-beat move finds the same audio again.</summary>
public sealed class MarkerGridMapping : IMarkerGridMapping
{
    public double Map(double sec, Beatgrid before, Beatgrid after)
    {
        if (before.IsEmpty || after.IsEmpty) return sec;
        if (before.AnchorSec == after.AnchorSec)
            return Math.Max(0, after.AnchorSec + Rescaled(sec - before.AnchorSec, before, after));
        var oldBeat = before.BeatAt(before.NearestBeatIndex(sec));
        var newBeat = after.BeatAt(after.NearestBeatIndex(oldBeat));
        return Math.Max(0, newBeat + Rescaled(sec - oldBeat, before, after));
    }

    public double MapEnd(double startSec, double endSec, Beatgrid before, Beatgrid after) =>
        before.IsEmpty || after.IsEmpty
            ? endSec
            : Map(startSec, before, after) + Rescaled(endSec - startSec, before, after);

    /// <summary>A length in seconds on the old grid as the same number of beats on the new one.</summary>
    private double Rescaled(double lengthSec, Beatgrid before, Beatgrid after) =>
        lengthSec / before.BeatPeriodSec * after.BeatPeriodSec;
}
