using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <summary>Reads one set list with its songs and joins judged against today's grids.</summary>
public interface ISetListReader
{
    /// <summary>Null when there is no such set, or no database.</summary>
    Task<SetListDetail?> ReadAsync(Guid setListId);
}
