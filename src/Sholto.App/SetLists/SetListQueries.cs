using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetListQueries"/>
/// <remarks>Not written yet: every answer is empty.</remarks>
public sealed class SetListQueries(ISetListStoreHolder stores, ISetListReader reader, ISongProfileReader songs, ISongOverviewReader overviews)
    : ISetListQueries
{
    private readonly ISetListStoreHolder _stores = stores;
    private readonly ISetListReader _reader = reader;
    private readonly ISongProfileReader _songs = songs;
    private readonly ISongOverviewReader _overviews = overviews;

    public Task<IReadOnlyList<SetListSummary>> Handle(in GetSetLists query) => Task.FromResult<IReadOnlyList<SetListSummary>>([]);

    public Task<SetListDetail?> Handle(in GetSetList query) => Task.FromResult<SetListDetail?>(null);

    public Task<IReadOnlyList<SongProfile>> Handle(in GetSongProfiles query) => Task.FromResult<IReadOnlyList<SongProfile>>([]);

    public Task<SongOverview?> Handle(in GetSongOverview query) => Task.FromResult<SongOverview?>(null);
}
