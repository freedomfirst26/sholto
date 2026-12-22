using Sholto.App.Analysis.Stores;
using Sholto.Data.VocalClash;

namespace Sholto.App.Analysis.Analyzers.Vocals;

/// <summary>Lays a track's saved hand edits over its detected vocal bars, in the order the edits were made: an erase
/// cuts its span out of every bar (splitting one if it falls inside), an add joins its span to the bars.</summary>
public sealed class VocalRegionEditApplier : IVocalRegionEditApplier
{
    public IReadOnlyList<VocalRegion> Apply(IReadOnlyList<VocalRegion> detected, IReadOnlyList<VocalRegionChange> edits)
    {
        if (edits.Count == 0) return detected;
        var regions = detected.ToList();
        foreach (var edit in edits)
        {
            if (edit.EndSec <= edit.StartSec) continue;
            regions = edit.Kind == VocalRegionEditKind.Erase ? Erase(regions, edit) : Add(regions, edit);
        }
        return regions;
    }

    private List<VocalRegion> Erase(List<VocalRegion> regions, VocalRegionChange edit)
    {
        var result = new List<VocalRegion>(regions.Count + 1);
        foreach (var r in regions)
        {
            if (r.EndSec <= edit.StartSec || r.StartSec >= edit.EndSec) { result.Add(r); continue; }
            if (r.StartSec < edit.StartSec) result.Add(new VocalRegion(r.StartSec, edit.StartSec));
            if (r.EndSec > edit.EndSec) result.Add(new VocalRegion(edit.EndSec, r.EndSec));
        }
        return result;
    }

    private List<VocalRegion> Add(List<VocalRegion> regions, VocalRegionChange edit)
    {
        double start = edit.StartSec, end = edit.EndSec;
        var result = new List<VocalRegion>(regions.Count + 1);
        foreach (var r in regions)
        {
            if (r.EndSec < start || r.StartSec > end) { result.Add(r); continue; }
            start = Math.Min(start, r.StartSec);
            end = Math.Max(end, r.EndSec);
        }
        result.Add(new VocalRegion(start, end));
        result.Sort((a, b) => a.StartSec.CompareTo(b.StartSec));
        return result;
    }
}
