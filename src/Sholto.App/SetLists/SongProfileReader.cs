using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Browsing;
using Sholto.Data.Library;
using Sholto.Data.Logging;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISongProfileReader"/>
/// <remarks>It only reads: a song with no stored analysis is reported as such, never analysed, and nothing is saved.</remarks>
public sealed class SongProfileReader(ILibrarySession library, ISetListStoreHolder stores, IAdjustedAnalysisReader analyses,
    ISongProfileFactory profiles, IOptions<SetListOptions> options, ILog log) : ISongProfileReader
{
    private readonly ILibrarySession _library = library;
    private readonly ISetListStoreHolder _stores = stores;
    private readonly IAdjustedAnalysisReader _analyses = analyses;
    private readonly ISongProfileFactory _profiles = profiles;
    private readonly int _parallelism = Math.Max(1, options.Value.ProfileParallelism);
    private readonly SongProfileCache _cache = new(options.Value.ProfileCacheSize);
    private readonly ILog _log = log;

    public async Task<IReadOnlyList<SongProfile>> ReadAsync(IReadOnlyList<Guid> trackIds)
    {
        // The library and the store holder belong to the app thread: take what is needed from both before leaving it.
        var songs = SongsFor(trackIds);
        var stores = _stores.Current;

        var read = new ConcurrentDictionary<Guid, SongProfile>();
        await Parallel.ForEachAsync(songs, new ParallelOptions { MaxDegreeOfParallelism = _parallelism },
            async (song, _) => read[song.TrackId] = await ReadSongAsync(song, stores));

        return trackIds.Select(id => read.TryGetValue(id, out var profile) ? profile : new SongProfile(id, SongProfileState.Unknown)).ToArray();
    }

    /// <summary>The library's rows for the ids, each once. A row with no id (no database) answers to none.</summary>
    private List<TrackSummary> SongsFor(IReadOnlyList<Guid> trackIds)
    {
        var wanted = trackIds.Where(id => id != Guid.Empty).ToHashSet();
        var songs = new List<TrackSummary>(wanted.Count);
        if (wanted.Count == 0) return songs;
        foreach (var song in _library.Catalog)
            if (wanted.Remove(song.TrackId)) songs.Add(song);
        return songs;
    }

    private async Task<SongProfile> ReadSongAsync(TrackSummary song, SetListStores? stores)
    {
        try
        {
            if (!File.Exists(song.FilePath)) return Bare(song, SongProfileState.FileMissing);
            if (stores is null) return Bare(song, StateWithoutAnalysis(song));

            var inputs = await InputsAsync(song, stores);
            if (_cache.Find(inputs) is { } kept) return kept;

            if (await _analyses.ReadAsync(song.FilePath) is not { } adjusted) return Bare(song, StateWithoutAnalysis(song));
            var profile = _profiles.Create(song, adjusted, inputs.DetectedVocals, inputs.VocalEdits);

            // The DJ may have moved the grid in between: keep the profile only if it was made from these very inputs.
            if (inputs.Matches(await InputsAsync(song, stores))) _cache.Keep(inputs, profile);
            return profile;
        }
        catch (Exception ex)
        {
            _log.Error($"song profile failed for {Path.GetFileName(song.FilePath)}: {ex.Message}");
            return Bare(song, SongProfileState.Failed);
        }
    }

    private async Task<SongProfileInputs> InputsAsync(TrackSummary song, SetListStores stores)
    {
        string path = song.FilePath;
        var saved = await stores.Grids.TryGetAsync(path, BeatgridAnalyzer.GridVersion);
        return new SongProfileInputs(
            song,
            File.GetLastWriteTimeUtc(path),
            saved,
            saved is null ? await stores.Grids.TryGetImportedAsync(path) : null,
            await stores.Vocals.TryGetAsync(path),
            await stores.VocalEdits.GetAsync(path));
    }

    // Only asked when no analysis is stored. A song on a deck counts as analysing for as long as its stems take, minutes
    // after its grid is known, so a stored analysis always wins over the flag.
    private SongProfileState StateWithoutAnalysis(TrackSummary song) =>
        song.IsAnalyzing ? SongProfileState.Analyzing
        : song.HasRequiredFailure ? SongProfileState.Failed
        : SongProfileState.NeedsAnalysis;

    private SongProfile Bare(TrackSummary song, SongProfileState state) => new(song.TrackId, state)
    {
        FilePath = song.FilePath,
        Title = song.Title,
        Artist = song.Artist,
        DurationSec = song.Duration.TotalSeconds,
        Key = song.MusicalKey,
    };
}
