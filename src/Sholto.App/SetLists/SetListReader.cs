using Sholto.Data.SetLists;
using Sholto.Data.Timing;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetListReader"/>
/// <remarks>Not written yet: there is no set to read.</remarks>
public sealed class SetListReader(ISetListStoreHolder stores, ISongProfileReader songs, ISetListDetailFactory details, IAppThread appThread)
    : ISetListReader
{
    private readonly ISetListStoreHolder _stores = stores;
    private readonly ISongProfileReader _songs = songs;
    private readonly ISetListDetailFactory _details = details;
    private readonly IAppThread _appThread = appThread;

    public Task<SetListDetail?> ReadAsync(Guid setListId) => Task.FromResult<SetListDetail?>(null);
}
