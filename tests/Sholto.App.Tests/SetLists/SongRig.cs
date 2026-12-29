using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Segments;
using Sholto.App.Analysis.Analyzers.Vocals;
using Sholto.App.Decks;
using Sholto.App.Library;
using Sholto.App.SetLists;
using Sholto.Data.Library;

namespace Sholto.App.Tests.SetLists;

/// <summary>A scanned library of real (tiny) files over settable stores, with the readers set lists read songs through.</summary>
internal sealed class SongRig : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("sholto-songs-");
    private readonly LibrarySessionRig _library;

    public SongRig(int songs = 1, SetListOptions? options = null, bool databaseOpen = true)
    {
        var tracks = Enumerable.Range(1, songs).Select(n =>
        {
            var path = Path.Combine(_folder.FullName, $"song{n}.wav");
            File.WriteAllText(path, "not audio");
            return new Track(path, $"Song {n}", $"Artist {n}", TimeSpan.FromSeconds(200 + n));
        }).ToArray();
        _library = new LibrarySessionRig(tracks);
        _library.Scan();

        var holder = new SetListStoreHolder();
        if (databaseOpen) holder.Attach(new SetListStores(new EmptySetListStore(), Vocals, Vocals, Grids, Analyses));
        var sections = new PhraseSectionOptions();
        var bars = new BarFeatureExtractor(sections);
        var log = Logs.Create("Songs");
        Profiles = new SongProfileReader(_library.Library, holder, new AdjustedAnalysisReader(holder),
            new SongProfileFactory(
                new SectionLayoutFactory(new PhraseSectionAnalyzer(bars, new PhraseSectionLabeler(sections), sections), log),
                bars, new VocalRegionsFactory()),
            Options.Create(options ?? new SetListOptions()), log);
        Overviews = new SongOverviewReader(_library.Library, holder, log);
    }

    public StoredAnalyses Analyses { get; } = new();
    public StoredGrids Grids { get; } = new();
    public StoredVocals Vocals { get; } = new();
    public RecordingLogFactory Logs { get; } = new();
    public SongProfileReader Profiles { get; }
    public SongOverviewReader Overviews { get; }

    public TrackSummary Song(int number = 1) => _library.Library.Catalog[number - 1];

    /// <summary>Replaces the song's library row, as a landed fact about it does.</summary>
    public void Change(Func<TrackSummary, TrackSummary> change, int number = 1) =>
        _library.LibraryCatalog.Replace(number - 1, change(Song(number)));

    public void Dispose() => _folder.Delete(recursive: true);
}
