using Sholto.App.Analysis.Stores;
using Sholto.Data.VocalClash;

namespace Sholto.App.Analysis.Analyzers.Vocals;

public interface IVocalRegionEditApplier
{
    IReadOnlyList<VocalRegion> Apply(IReadOnlyList<VocalRegion> detected, IReadOnlyList<VocalRegionChange> edits);
}
