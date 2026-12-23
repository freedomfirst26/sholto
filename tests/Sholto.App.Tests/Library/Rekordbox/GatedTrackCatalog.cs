using Sholto.App.Library;
using Sholto.App.Library.Catalog;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>A track catalog whose upsert waits for <see cref="Release"/>, so a scan stays in progress.</summary>
internal sealed class GatedTrackCatalog(ITrackCatalog inner) : ITrackCatalog
{
    private readonly ITrackCatalog _inner = inner;
    private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Release() => _gate.TrySetResult();

    public async Task<TrackUpsertResult> UpsertAsync(IReadOnlyList<Track> tracks)
    {
        await _gate.Task;
        return await _inner.UpsertAsync(tracks);
    }

    public Task<IReadOnlyList<CatalogTrack>> ListAsync() => _inner.ListAsync();

    public Task SetRatingAsync(Guid trackId, int rating) => _inner.SetRatingAsync(trackId, rating);

    public Task FillRatingsAsync(IReadOnlyList<(Guid TrackId, int Rating)> ratings) => _inner.FillRatingsAsync(ratings);
}
