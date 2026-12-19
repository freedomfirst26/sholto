using Sholto.App.Analysis.Analyzers.Beats;

namespace Sholto.App.Decks.MarkerGrid;

/// <summary>See <see cref="IMarkerGridMapping"/>. The position's nearest old beat is found, then the new beat nearest
/// that old beat's time: so the grid moving by less than half a beat carries the position along, and a whole-beat move
/// finds the same audio again.</summary>
public sealed class MarkerGridMapping : IMarkerGridMapping
{
    public double Map(double sec, Beatgrid before, Beatgrid after)
    {
        if (before.IsEmpty || after.IsEmpty) return sec;
        var oldBeat = before.BeatAt(before.NearestBeatIndex(sec));
        var fraction = (sec - oldBeat) / before.BeatPeriodSec;
        var newBeat = after.BeatAt(after.NearestBeatIndex(oldBeat));
        return Math.Max(0, newBeat + fraction * after.BeatPeriodSec);
    }
}
