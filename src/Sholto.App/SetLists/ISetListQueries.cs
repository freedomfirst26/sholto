using Sholto.Data.Messaging;
using Sholto.Data.SetLists;

namespace Sholto.App.SetLists;

/// <summary>Answers the set list and song profile queries.</summary>
public interface ISetListQueries : IQueryHandler<GetSetLists, Task<IReadOnlyList<SetListSummary>>>, IQueryHandler<GetSetList, Task<SetListDetail?>>,
    IQueryHandler<GetSongProfiles, Task<IReadOnlyList<SongProfile>>>, IQueryHandler<GetSongOverview, Task<SongOverview?>>;
