using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetListQueries"/>
/// <remarks>Asked on the app thread. Until the library database has opened there are no sets.</remarks>
public sealed class SetListQueries(ISetListStoreHolder stores, ISetListReader reader, ISongProfileReader songs, ISongOverviewReader overviews)
    : ISetListQueries
{
    private readonly ISetListStoreHolder _stores = stores;
    private readonly ISetListReader _reader = reader;
    private readonly ISongProfileReader _songs = songs;
    private readonly ISongOverviewReader _overviews = overviews;

    public Task<IReadOnlyList<SetListSummary>> Handle(in GetSetLists query) =>
        _stores.Current is { } stores ? Task.Run(stores.Sets.ListAsync) : Task.FromResult<IReadOnlyList<SetListSummary>>([]);

    public Task<SetListDetail?> Handle(in GetSetList query) => _reader.ReadAsync(query.SetListId);

    public Task<IReadOnlyList<SongProfile>> Handle(in GetSongProfiles query) => _songs.ReadAsync(query.TrackIds);

    public Task<SongOverview?> Handle(in GetSongOverview query) => _overviews.ReadAsync(query.TrackId, query.Columns);
}
