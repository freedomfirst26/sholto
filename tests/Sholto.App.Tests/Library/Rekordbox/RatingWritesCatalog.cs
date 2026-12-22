using Sholto.App.Library;
using Sholto.App.Library.Catalog;
using Sholto.Data.Timing;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>A track catalog that counts its rating writes, and how many of them ran on the app thread.</summary>
internal sealed class RatingWritesCatalog(ITrackCatalog inner, IAppThread appThread) : ITrackCatalog
{
    private readonly ITrackCatalog _inner = inner;
    private readonly IAppThread _appThread = appThread;

    public int Writes { get; private set; }
    public int WritesOnAppThread { get; private set; }

    /// <summary>Every rating written, in order.</summary>
    public List<(Guid TrackId, int Rating)> Ratings { get; } = [];

    public Task<TrackUpsertResult> UpsertAsync(IReadOnlyList<Track> tracks) => _inner.UpsertAsync(tracks);

    public Task<IReadOnlyList<CatalogTrack>> ListAsync() => _inner.ListAsync();

    public Task SetRatingAsync(Guid trackId, int rating)
    {
        Count([(trackId, rating)]);
        return Task.CompletedTask;
    }

    public Task FillRatingsAsync(IReadOnlyList<(Guid TrackId, int Rating)> ratings)
    {
        Count(ratings);
        return Task.CompletedTask;
    }

    private void Count(IReadOnlyList<(Guid TrackId, int Rating)> ratings)
    {
        Writes++;
        if (_appThread.IsCurrent) WritesOnAppThread++;
        Ratings.AddRange(ratings);
    }
}
