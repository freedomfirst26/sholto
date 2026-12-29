using Sholto.Data.SetLists;
using Sholto.Data.Timing;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetListReader"/>
/// <remarks>May be called on any thread. The stores and the library are read on the app thread, the database off it.</remarks>
public sealed class SetListReader(ISetListStoreHolder stores, ISongProfileReader songs, ISetListDetailFactory details, IAppThread appThread)
    : ISetListReader
{
    private readonly ISetListStoreHolder _stores = stores;
    private readonly ISongProfileReader _songs = songs;
    private readonly ISetListDetailFactory _details = details;
    private readonly IAppThread _appThread = appThread;

    public async Task<SetListDetail?> ReadAsync(Guid setListId)
    {
        var stores = await _appThread.InvokeAsync(() => _stores.Current).ConfigureAwait(false);
        if (stores is null) return null;
        var set = await Task.Run(() => stores.Sets.FindAsync(setListId)).ConfigureAwait(false);
        if (set is null) return null;

        var trackIds = set.Entries.Select(entry => entry.TrackId).Distinct().ToList();
        var profiles = await _appThread.InvokeAsync(() => _songs.ReadAsync(trackIds)).Unwrap().ConfigureAwait(false);
        return _details.Create(set, profiles.ToDictionary(song => song.TrackId));
    }
}
