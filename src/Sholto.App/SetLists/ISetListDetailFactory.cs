using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <summary>Builds the set a caller sees from the stored one and its songs' profiles.</summary>
public interface ISetListDetailFactory
{
    /// <param name="songs">The profiles by track id.</param>
    SetListDetail Create(StoredSetList set, IReadOnlyDictionary<Guid, SongProfile> songs);
}
