using Sholto.App.Browsing;
using Sholto.Data.Logging;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISongOverviewReader"/>
/// <remarks>Not written yet: no song has an overview.</remarks>
public sealed class SongOverviewReader(ILibrarySession library, ISetListStoreHolder stores, ILog log) : ISongOverviewReader
{
    private readonly ILibrarySession _library = library;
    private readonly ISetListStoreHolder _stores = stores;
    private readonly ILog _log = log;

    public Task<SongOverview?> ReadAsync(Guid trackId, int columns) => Task.FromResult<SongOverview?>(null);
}
