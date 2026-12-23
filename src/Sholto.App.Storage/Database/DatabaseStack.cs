using Sholto.App.Analysis.Stores;
using Sholto.App.Library.Catalog;
using Sholto.App.Library.Crates;
using Sholto.App.Library.Import;
using Sholto.App.Library.Markers;
using Sholto.App.Library.SetLists;
using Sholto.App.Library.Tags;
using Sholto.App.Settings;

namespace Sholto.App.Storage.Database;

/// <summary>
/// An opened library database, seen only through the consumer-owned ports. Built by
/// <see cref="DatabaseStackFactory"/>; the concrete Sqlite/EF implementations never
/// leave this assembly.
/// </summary>
public sealed class DatabaseStack(
    ITagService tags,
    ICrateService crates,
    IHotCueStore hotCues,
    ICuePointStore cuePoints,
    ITrackCatalog tracks,
    ISettingsStore settings,
    ITempoMultiplierStore tempoMultipliers,
    IBasicAnalysisStore basicAnalyses,
    IKeyAnalysisStore keyAnalyses,
    IGridAdjustmentStore gridAdjustments,
    IVocalRegionEditStore vocalRegionEdits,
    IMemoryPointStore memoryPoints,
    IMarkerGridStore markerGrid,
    ILibraryImportStore libraryImports,
    ISetListStore setLists,
    IVocalDetectionStore vocalDetections)
{
    public ITagService Tags { get; } = tags;
    public ICrateService Crates { get; } = crates;
    public IHotCueStore HotCues { get; } = hotCues;
    public ICuePointStore CuePoints { get; } = cuePoints;
    public ITrackCatalog Tracks { get; } = tracks;
    public ISettingsStore Settings { get; } = settings;
    public ITempoMultiplierStore TempoMultipliers { get; } = tempoMultipliers;
    public IBasicAnalysisStore BasicAnalyses { get; } = basicAnalyses;
    public IKeyAnalysisStore KeyAnalyses { get; } = keyAnalyses;
    public IGridAdjustmentStore GridAdjustments { get; } = gridAdjustments;
    /// <summary>The DJ's hand edits of each track's green vocal bars.</summary>
    public IVocalRegionEditStore VocalRegionEdits { get; } = vocalRegionEdits;
    /// <summary>The memory cues and saved loops per track.</summary>
    public IMemoryPointStore MemoryPoints { get; } = memoryPoints;
    /// <summary>Moves every saved position of a track when the DJ adjusts its beatgrid.</summary>
    public IMarkerGridStore MarkerGrid { get; } = markerGrid;
    /// <summary>Bulk writes of an imported library (rekordbox): cues, points, grids and crates.</summary>
    public ILibraryImportStore LibraryImports { get; } = libraryImports;
    /// <summary>The DJ's set lists with their joins.</summary>
    public ISetListStore SetLists { get; } = setLists;
    /// <summary>The vocal bars the stem step found per track.</summary>
    public IVocalDetectionStore VocalDetections { get; } = vocalDetections;
}
