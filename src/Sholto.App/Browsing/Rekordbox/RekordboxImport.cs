using Microsoft.Extensions.Options;
using Sholto.App.Decks;
using Sholto.App.Decks.MemoryCues;
using Sholto.App.Glance;
using Sholto.App.Library.Import;
using Sholto.Data;
using Sholto.Data.RekordboxImport;
using Sholto.App.Library;
using Sholto.App.Library.Rekordbox;

namespace Sholto.App.Browsing.Rekordbox;

/// <inheritdoc cref="IRekordboxImport"/>
/// <remarks><see cref="Handle"/> runs on the app thread and checks it can start; the import itself runs on the thread
/// pool and hops onto the app thread for the catalog, the ratings, the crate cache and the deck reloads. Every
/// publish is posted to the app thread. One import at a time: a command while one runs is ignored.</remarks>
public sealed class RekordboxImport(
    ILibrarySession library,
    IDecks decks,
    IDeckMemory memory,
    IDeckHotCues hotCues,
    IDeckCuePoint cuePoint,
    ICrateMembershipCache membership,
    IAppThread appThread,
    IEventPublisher publisher,
    IRekordboxCollectionFactory collections,
    IRekordboxTrackMatcher matcher,
    ITrackImportFactory trackImports,
    ICrateImportFactory crateImports,
    IOptions<RekordboxImportOptions> options,
    ILog log) : IRekordboxImport
{
    private const string NoDatabase = "The library database is not open.";
    private const string Scanning = "Wait for the music folder scan to finish, then import again.";
    private const string NoMusicFolder = "Set your music folder first (Settings ▸ Folders…).";
    private const int StarsDivisor = 51;
    private const int MaxStars = 5;
    private const int DeckCount = 2;

    private readonly ILibrarySession _library = library;
    private readonly IDecks _decks = decks;
    private readonly IDeckMemory _memory = memory;
    private readonly IDeckHotCues _hotCues = hotCues;
    private readonly IDeckCuePoint _cuePoint = cuePoint;
    private readonly ICrateMembershipCache _membership = membership;
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly IRekordboxCollectionFactory _collections = collections;
    private readonly IRekordboxTrackMatcher _matcher = matcher;
    private readonly ITrackImportFactory _trackImports = trackImports;
    private readonly ICrateImportFactory _crateImports = crateImports;
    private readonly double _samePointToleranceSec = options.Value.SamePointToleranceSec;
    private readonly int _batchSize = Math.Max(1, options.Value.BatchSize);
    private readonly ILog _log = log;
    private ILibraryImportStore? _store;
    private bool _running;

    public void Attach(ILibraryImportStore store) => _store ??= store;

    public void Handle(in ImportRekordboxLibrary command)
    {
        if (_running)
        {
            _log.Info("an import is already running; ignored");
            return;
        }
        if (_store is not { } store)
        {
            Fail(NoDatabase);
            return;
        }
        if (_library.IsScanning)
        {
            Fail(Scanning);
            return;
        }
        if (_library.Catalog.Count == 0)
        {
            Fail(NoMusicFolder);
            return;
        }

        _running = true;
        var path = command.XmlPath;
        _ = Task.Run(() => RunAsync(path, store));
    }

    private async Task RunAsync(string path, ILibraryImportStore store)
    {
        try
        {
            var report = await ImportAsync(path, store);
            _log.Info($"imported {report.SongsMatched} of {report.SongsInFile} songs from {path}");
            Publish(RekordboxImportPhase.Finished, report: report);
        }
        catch (Exception ex)
        {
            _log.Error($"import of {path} failed: {ex.Message}");
            Fail(ex.Message);
        }
        finally
        {
            _appThread.Post(() => _running = false);
        }
    }

    private async Task<RekordboxImportReport> ImportAsync(string path, ILibraryImportStore store)
    {
        Publish(RekordboxImportPhase.Reading);
        RekordboxCollection collection;
        await using (var stream = File.OpenRead(path))
            collection = _collections.Create(stream);

        Publish(RekordboxImportPhase.Matching);
        var catalog = await _appThread.InvokeAsync(() => (IReadOnlyList<TrackSummary>)_library.Catalog.ToList());
        var matches = _matcher.Match(collection.Tracks, catalog);

        var matched = new List<(RekordboxTrack Track, Guid Id, string FilePath)>();
        var notFound = new List<string>();
        var idOf = new Dictionary<string, Guid>(StringComparer.Ordinal);
        for (var i = 0; i < collection.Tracks.Count; i++)
        {
            var track = collection.Tracks[i];
            if (matches[i] is { TrackId: { } id } match && id != Guid.Empty)
            {
                matched.Add((track, id, match.FilePath));
                idOf.TryAdd(track.TrackId, id);
            }
            else
            {
                notFound.Add(track.Location);
            }
        }

        var total = matched.Count;
        Publish(RekordboxImportPhase.Writing, 0, total);
        int hot = 0, memoryCues = 0, loops = 0, cuePoints = 0, grids = 0, gridsSkipped = 0, done = 0;
        foreach (var batch in matched.Chunk(_batchSize))
        {
            var imports = batch.Select(m => _trackImports.Create(m.Track, m.Id)).ToList();
            gridsSkipped += batch.Zip(imports).Count(p => p.First.Track.Tempos.Count > 0 && p.Second.GridBpm is null);
            var outcome = await store.ApplyTracksAsync(imports, _samePointToleranceSec);
            hot += outcome.HotCuesAdded;
            memoryCues += outcome.MemoryCuesAdded;
            loops += outcome.SavedLoopsAdded;
            cuePoints += outcome.CuePointsSet;
            grids += outcome.GridsStored;
            done += batch.Length;
            Publish(RekordboxImportPhase.Writing, done, total);
        }

        var ratings = await _appThread.InvokeAsync(() => ApplyRatings(matched));

        var crates = _crateImports.Create(collection.Playlists, id => idOf.TryGetValue(id, out var g) ? g : null);
        var crateOutcome = crates.Count > 0 ? await store.ApplyCratesAsync(crates) : new CrateImportOutcome(0, 0, 0);
        await _appThread.InvokeAsync(_membership.Invalidate);

        await ReloadDecksAsync(matched.Select(m => m.FilePath).ToHashSet(StringComparer.Ordinal));

        return new RekordboxImportReport(
            SongsInFile: collection.Tracks.Count,
            SongsMatched: total,
            NotFound: notFound.ToArray(),
            HotCuesAdded: hot,
            MemoryCuesAdded: memoryCues,
            SavedLoopsAdded: loops,
            CuePointsSet: cuePoints,
            GridsImported: grids,
            GridsSkipped: gridsSkipped,
            RatingsSet: ratings,
            CratesCreated: crateOutcome.Created,
            CratesUpdated: crateOutcome.Updated,
            CrateSongsAdded: crateOutcome.SongsAdded);
    }

    // rekordbox rates 0-255 in steps of 51; a song the DJ already rated in Sholto keeps its rating. App thread.
    private int ApplyRatings(IReadOnlyList<(RekordboxTrack Track, Guid Id, string FilePath)> matched)
    {
        var set = 0;
        foreach (var (track, _, filePath) in matched)
        {
            var stars = Math.Clamp((int)Math.Round(track.Rating / (double)StarsDivisor), 0, MaxStars);
            if (stars == 0 || _library.SummaryFor(filePath)?.Rating != 0) continue;
            _library.SetRating(filePath, stars);
            set++;
        }
        return set;
    }

    // A deck holding an imported song shows its new memory points, hot cues and cue point at once (in the order the
    // grid follower reloads them); its grid follows on the next load.
    private async Task ReloadDecksAsync(IReadOnlySet<string> imported)
    {
        for (var deck = 0; deck < DeckCount; deck++)
        {
            var d = deck;
            var path = await _appThread.InvokeAsync(() => LoadedPath(d));
            if (path is null || !imported.Contains(path)) continue;
            await ReloadAsync(d, path, () => _memory.ReloadAsync(d));
            await ReloadAsync(d, path, () => _hotCues.ReloadAsync(d));
            await ReloadAsync(d, path, () => _cuePoint.ReloadAsync(d));
        }
    }

    /// <summary>Starts one reload on the app thread, unless another song was loaded meanwhile (its own load reads its
    /// positions), and waits for it.</summary>
    private async Task ReloadAsync(int deck, string path, Func<Task> reload)
    {
        var running = await _appThread.InvokeAsync(() => LoadedPath(deck) == path ? reload() : Task.CompletedTask);
        await running;
    }

    private string? LoadedPath(int deck) => _decks.DeckFor(deck).LoadedTrack?.FilePath;

    private void Fail(string message) => Publish(RekordboxImportPhase.Failed, error: message);

    private void Publish(RekordboxImportPhase phase, int done = 0, int total = 0, RekordboxImportReport? report = null,
        string? error = null) =>
        _appThread.Post(() => _publisher.Publish(new RekordboxImportChanged(phase, done, total, report, error)));
}
