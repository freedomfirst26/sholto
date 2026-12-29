using Microsoft.EntityFrameworkCore;
using Sholto.App.Analysis.Harmony;
using Sholto.App.Library.Tags;
using Sholto.App.Storage.Analysis;
using Sholto.App.Storage.Library;
using Sholto.App.Storage.Markers;
using Sholto.App.Storage.SetLists;
using Sholto.Data.Logging;

namespace Sholto.App.Storage.Database;

/// <summary>
/// Builds the serializers and the Sqlite/EF-backed ports of a <see cref="DatabaseStack"/>
/// from a context factory. The concrete implementations never leave this assembly.
/// </summary>
public sealed class DatabaseStackFactory(IKeyFactory keyFactory, ILogFactory logs) : IDatabaseStackFactory
{
    private readonly IKeyFactory _keyFactory = keyFactory;
    private readonly ILogFactory _logs = logs;

    DatabaseStack IDatabaseStackFactory.Create(IDbContextFactory<SholtoDbContext> contexts)
    {
        var basicAnalysisSerializer = new BasicAnalysisSerializer();
        var keySerializer = new KeyAnalysisSerializer(_keyFactory);
        var dbLog = _logs.Create("DB");
        return new DatabaseStack(
            tags: new TagService(contexts, new TagNameNormalizer()),
            crates: new CrateService(contexts),
            hotCues: new HotCueService(contexts),
            cuePoints: new CuePointService(contexts),
            tracks: new SqliteTrackCatalog(contexts),
            settings: new SqliteSettingsStore(contexts),
            tempoMultipliers: new SqliteTempoMultiplierStore(contexts),
            basicAnalyses: new BasicAnalysisStore(contexts, basicAnalysisSerializer, dbLog),
            keyAnalyses: new SqliteKeyAnalysisStore(contexts, keySerializer, dbLog),
            gridAdjustments: new SqliteGridAdjustmentStore(contexts),
            vocalRegionEdits: new SqliteVocalRegionEditStore(contexts),
            memoryPoints: new SqliteMemoryPointStore(contexts),
            markerGrid: new SqliteMarkerGridStore(contexts),
            libraryImports: new SqliteLibraryImportStore(contexts),
            setLists: new SqliteSetListStore(contexts),
            vocalDetections: new SqliteVocalDetectionStore(contexts));
    }
}
