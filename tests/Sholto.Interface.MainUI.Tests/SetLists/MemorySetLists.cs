using Sholto.Data.Messaging;
using Sholto.Data.SetLists;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>The App's side of set lists over the bus, in memory: it answers the queries and keeps every save. A save is
/// answered only when the test calls <see cref="Answer"/> or has set <see cref="AnswersAtOnce"/>.</summary>
internal sealed class MemorySetLists : IQueryHandler<GetSetLists, Task<IReadOnlyList<SetListSummary>>>,
    IQueryHandler<GetSetList, Task<SetListDetail?>>, IQueryHandler<GetSongOverview, Task<SongOverview?>>, ICommandHandler<SaveSetList>
{
    private readonly DataBus _bus;
    private readonly List<SetListDetail> _sets = [];

    public MemorySetLists(DataBus bus)
    {
        _bus = bus;
        bus.Register<GetSetLists, Task<IReadOnlyList<SetListSummary>>>(this);
        bus.Register<GetSetList, Task<SetListDetail?>>(this);
        bus.Register<GetSongOverview, Task<SongOverview?>>(this);
        bus.Register<SaveSetList>(this);
    }

    public List<SaveSetList> Saves { get; } = [];

    public List<Guid> OverviewsAsked { get; } = [];

    public bool AnswersAtOnce { get; set; }

    /// <summary>Stored, newest first, and announced: what the App does when Claude saves a set.</summary>
    public void Put(SetListDetail set)
    {
        _sets.RemoveAll(other => other.Id == set.Id);
        _sets.Insert(0, set);
        _bus.Publish(new SetListsChanged(set.Id, set.Revision, Deleted: false));
    }

    /// <summary>Stored, but nothing says so.</summary>
    public void PutSilently(SetListDetail set)
    {
        _sets.RemoveAll(other => other.Id == set.Id);
        _sets.Insert(0, set);
    }

    public void Delete(SetListDetail set)
    {
        _sets.RemoveAll(other => other.Id == set.Id);
        _bus.Publish(new SetListsChanged(set.Id, set.Revision, Deleted: true));
    }

    public void Answer(SetListWriteResult result, string problem = "", SetListDetail? detail = null) =>
        _bus.Publish(new SetListWriteFinished(Saves[^1].RequestId, result, problem, detail));

    public Task<IReadOnlyList<SetListSummary>> Handle(in GetSetLists query) =>
        Task.FromResult<IReadOnlyList<SetListSummary>>(_sets.Select(set => new SetListSummary(set.Id, set.Name, set.Revision,
            set.Songs.Count, set.Songs.Count(place => place.ToNext is { LengthBars: > 0 }), set.UpdatedAt)).ToArray());

    public Task<SetListDetail?> Handle(in GetSetList query)
    {
        var id = query.SetListId;
        return Task.FromResult(_sets.Find(set => set.Id == id));
    }

    public Task<SongOverview?> Handle(in GetSongOverview query)
    {
        OverviewsAsked.Add(query.TrackId);
        return Task.FromResult<SongOverview?>(null);
    }

    public void Handle(in SaveSetList command)
    {
        Saves.Add(command);
        if (!AnswersAtOnce) return;
        var save = command;
        var old = _sets.Single(set => set.Id == save.SetListId);
        var order = save.Songs!.Select(draft => old.Songs.Single(place => place.EntryId == draft.EntryId)).ToArray();
        var songs = order.Select((place, i) => place with
        {
            ToNext = i + 1 < order.Length ? new SetJoin(place.EntryId, order[i + 1].EntryId, JoinState.Unplanned) : null,
        }).ToArray();
        var saved = old with { Revision = old.Revision + 1, Songs = songs };
        PutSilently(saved);
        Answer(SetListWriteResult.Saved, detail: saved);
        _bus.Publish(new SetListsChanged(saved.Id, saved.Revision, Deleted: false));
    }
}
