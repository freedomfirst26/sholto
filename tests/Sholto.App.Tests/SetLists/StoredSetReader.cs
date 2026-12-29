using Sholto.App.Library.SetLists;
using Sholto.App.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.Tests.SetLists;

/// <summary>Reads a set back with just its songs' ids, and fails when told to.</summary>
internal sealed class StoredSetReader(ISetListStore store) : ISetListReader
{
    private readonly ISetListStore _store = store;

    public Exception? Failure { get; set; }

    public async Task<SetListDetail?> ReadAsync(Guid setListId)
    {
        if (Failure is not null) throw Failure;
        return await _store.FindAsync(setListId) is not { } set
            ? null
            : new SetListDetail(set.Id, set.Name, set.Revision, set.UpdatedAt,
                set.Entries.Select(entry => new SetSong(entry.Id, new SongProfile(entry.TrackId, SongProfileState.Ready), null)).ToArray(), 0, 0);
    }
}
