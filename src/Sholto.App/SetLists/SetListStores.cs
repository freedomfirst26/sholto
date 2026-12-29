using Sholto.App.Analysis.Stores;
using Sholto.App.Library.SetLists;

namespace Sholto.App.SetLists;

/// <summary>The opened database's stores that set lists read and write.</summary>
public sealed class SetListStores(ISetListStore sets, IVocalDetectionStore vocals, IVocalRegionEditStore vocalEdits,
    IGridAdjustmentStore grids, IBasicAnalysisStore analyses)
{
    public ISetListStore Sets { get; } = sets;
    public IVocalDetectionStore Vocals { get; } = vocals;
    public IVocalRegionEditStore VocalEdits { get; } = vocalEdits;
    public IGridAdjustmentStore Grids { get; } = grids;
    public IBasicAnalysisStore Analyses { get; } = analyses;
}
