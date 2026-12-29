using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <summary>Works out what a write makes of a set list. Pure: it neither reads nor saves.</summary>
public interface ISetListEditor
{
    /// <param name="current">The stored set; null when the command creates one.</param>
    SetEditOutcome Save(StoredSetList? current, SaveSetList command, DateTime now);

    /// <param name="songs">The profiles of the set's songs by track id.</param>
    SetEditOutcome Join(StoredSetList current, SetJoins command, IReadOnlyDictionary<Guid, SongProfile> songs, DateTime now);
}
