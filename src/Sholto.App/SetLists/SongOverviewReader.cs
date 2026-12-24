using Sholto.App.Analysis.Stores;
using Sholto.App.Browsing;
using Sholto.Data.Logging;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISongOverviewReader"/>
/// <remarks>Call on the app thread; the stored analysis is read off it. A column count outside 1 to 4096 is held to
/// that range.</remarks>
public sealed class SongOverviewReader(ILibrarySession library, ISetListStoreHolder stores, ILog log) : ISongOverviewReader
{
    private const int MaxColumns = 4096;

    private readonly ILibrarySession _library = library;
    private readonly ISetListStoreHolder _stores = stores;
    private readonly ILog _log = log;

    public Task<SongOverview?> ReadAsync(Guid trackId, int columns)
    {
        if (trackId == Guid.Empty || _stores.Current is not { } stores) return Task.FromResult<SongOverview?>(null);
        var song = _library.Catalog.FirstOrDefault(summary => summary.TrackId == trackId);
        if (song is null) return Task.FromResult<SongOverview?>(null);
        int held = Math.Clamp(columns, 1, MaxColumns);
        return Task.Run(() => ReadFileAsync(stores.Analyses, song.FilePath, held));
    }

    private async Task<SongOverview?> ReadFileAsync(IBasicAnalysisStore analyses, string filePath, int columns)
    {
        try
        {
            if (await analyses.TryGetAsync(filePath) is not { } basic) return null;
            var peaks = basic.Peaks;
            if (peaks.Low.Length == 0 || peaks.Mid.Length == 0 || peaks.High.Length == 0) return null;
            return new SongOverview(Largest(peaks.Low, columns), Largest(peaks.Mid, columns), Largest(peaks.High, columns));
        }
        catch (Exception ex)
        {
            _log.Error($"song overview failed for {Path.GetFileName(filePath)}: {ex.Message}");
            return null;
        }
    }

    /// <summary>The largest peak under each column. A song with fewer peaks than columns repeats them.</summary>
    private float[] Largest(float[] band, int columns)
    {
        var result = new float[columns];
        for (int column = 0; column < columns; column++)
        {
            int start = (int)((long)column * band.Length / columns);
            int end = Math.Max(start + 1, (int)((long)(column + 1) * band.Length / columns));
            float largest = band[start];
            for (int i = start + 1; i < end; i++) largest = Math.Max(largest, band[i]);
            result[column] = largest;
        }
        return result;
    }
}
