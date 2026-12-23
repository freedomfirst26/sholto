using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <summary>Judges joins: a saved one against today's grids, and a new one before it is saved.</summary>
public interface IJoinCheck
{
    /// <summary>Where the join is on today's grids.</summary>
    JoinReading Read(StoredSetJoin join, SongProfile from, SongProfile to);

    /// <summary>What is wrong with the draft, in words; null when it may be saved.</summary>
    string? Problem(SetJoinDraft draft, SongProfile from, SongProfile to);
}
