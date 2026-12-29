using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <summary>Reads what is known about songs that need not be in a deck.</summary>
public interface ISongProfileReader
{
    /// <summary>One profile per id, in the same order. Call on the app thread; the heavy work runs off it.</summary>
    Task<IReadOnlyList<SongProfile>> ReadAsync(IReadOnlyList<Guid> trackIds);
}
