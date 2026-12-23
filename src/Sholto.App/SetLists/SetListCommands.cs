using Sholto.App.Library.SetLists;
using Sholto.Data.Logging;
using Sholto.Data.Messaging;
using Sholto.Data.SetLists;
using Sholto.Data.Timing;

namespace Sholto.App.SetLists;

/// <inheritdoc cref="ISetListCommands"/>
/// <remarks>Commands arrive on the app thread and wait in one line, so each write sees what the one before it saved. The
/// work runs off the app thread; the answer is posted back onto it.</remarks>
public sealed class SetListCommands(ISetListStoreHolder stores, ISetListEditor editor, ISongProfileReader songs, ISetListReader reader,
    IAppThread appThread, IEventPublisher publisher, TimeProvider time, ILog log) : ISetListCommands
{
    private const string NoSuchSet = "there is no such set list";

    private readonly ISetListStoreHolder _stores = stores;
    private readonly ISetListEditor _editor = editor;
    private readonly ISongProfileReader _songs = songs;
    private readonly ISetListReader _reader = reader;
    private readonly IAppThread _appThread = appThread;
    private readonly IEventPublisher _publisher = publisher;
    private readonly TimeProvider _time = time;
    private readonly ILog _log = log;

    // The last write in the line. Never faults: RunAsync answers every failure itself.
    private Task _pending = Task.CompletedTask;

    public void Handle(in SaveSetList command)
    {
        var save = command;
        Enqueue(save.RequestId, sets => SaveAsync(sets, save));
    }

    public void Handle(in SetJoins command)
    {
        var join = command;
        Enqueue(join.RequestId, sets => JoinAsync(sets, join));
    }

    public void Handle(in DeleteSetList command)
    {
        var delete = command;
        Enqueue(delete.RequestId, sets => DeleteAsync(sets, delete));
    }

    private void Enqueue(Guid requestId, Func<ISetListStore, Task<(SetListWriteFinished Answer, SetListsChanged? Change)>> write)
    {
        if (_stores.Current is not { } current)
        {
            _publisher.Publish(Refuse(requestId, SetListWriteResult.NotReady, "set lists are not ready").Answer);
            return;
        }

        var previous = _pending;
        _pending = Task.Run(() => RunAsync(previous, requestId, () => write(current.Sets)));
    }

    private async Task RunAsync(Task previous, Guid requestId, Func<Task<(SetListWriteFinished Answer, SetListsChanged? Change)>> write)
    {
        await previous;
        (SetListWriteFinished Answer, SetListsChanged? Change) outcome;
        try
        {
            outcome = await write();
        }
        catch (Exception ex)
        {
            _log.Error($"a write to a set list failed: {ex}");
            outcome = Refuse(requestId, SetListWriteResult.Failed, "the set list could not be saved; nothing is known to have changed");
        }

        _appThread.Post(() =>
        {
            _publisher.Publish(outcome.Answer);
            if (outcome.Change is { } change) _publisher.Publish(change);
        });
    }

    private async Task<(SetListWriteFinished Answer, SetListsChanged? Change)> SaveAsync(ISetListStore sets, SaveSetList command)
    {
        if (command.SetListId == Guid.Empty)
            return await StoreAsync(sets, command.RequestId, _editor.Save(null, command, Now()), expectedRevision: 0);

        var current = await sets.FindAsync(command.SetListId);
        if (Unusable(command.RequestId, current, command.Revision) is { } refusal) return refusal;
        return await StoreAsync(sets, command.RequestId, _editor.Save(current, command, Now()), command.Revision);
    }

    private async Task<(SetListWriteFinished Answer, SetListsChanged? Change)> JoinAsync(ISetListStore sets, SetJoins command)
    {
        var current = await sets.FindAsync(command.SetListId);
        if (Unusable(command.RequestId, current, command.Revision) is { } refusal) return refusal;

        var trackIds = current!.Entries.Select(entry => entry.TrackId).Distinct().ToArray();
        var profiles = await await _appThread.InvokeAsync(() => _songs.ReadAsync(trackIds));
        var outcome = _editor.Join(current, command, profiles.ToDictionary(profile => profile.TrackId), Now());
        return await StoreAsync(sets, command.RequestId, outcome, command.Revision);
    }

    private async Task<(SetListWriteFinished Answer, SetListsChanged? Change)> DeleteAsync(ISetListStore sets, DeleteSetList command)
    {
        var outcome = await sets.DeleteAsync(command.SetListId, command.Revision);
        return outcome == SetListSaveOutcome.Saved
            ? (new SetListWriteFinished(command.RequestId, SetListWriteResult.Deleted, "", null),
                new SetListsChanged(command.SetListId, command.Revision, Deleted: true))
            : await RefusedByStoreAsync(sets, command.RequestId, command.SetListId, "", command.Revision, outcome);
    }

    private async Task<(SetListWriteFinished Answer, SetListsChanged? Change)> StoreAsync(ISetListStore sets, Guid requestId,
        SetEditOutcome edit, int expectedRevision)
    {
        if (edit.Next is not { } next) return Refuse(requestId, SetListWriteResult.Invalid, edit.Problem);

        var outcome = await sets.SaveAsync(next, expectedRevision);
        return outcome == SetListSaveOutcome.Saved
            ? await ReadBackAsync(requestId, next.Id, expectedRevision + 1)
            : await RefusedByStoreAsync(sets, requestId, next.Id, next.Name, expectedRevision, outcome);
    }

    /// <summary>The save is done by now, so the change is announced even when the set cannot be read back.</summary>
    private async Task<(SetListWriteFinished Answer, SetListsChanged? Change)> ReadBackAsync(Guid requestId, Guid setListId, int revision)
    {
        SetListDetail? detail = null;
        try
        {
            detail = await _reader.ReadAsync(setListId);
            if (detail is null) _log.Error($"set list {setListId} was saved but is not there to read back");
        }
        catch (Exception ex)
        {
            _log.Error($"set list {setListId} was saved but reading it back failed: {ex}");
        }

        var answer = detail is null
            ? new SetListWriteFinished(requestId, SetListWriteResult.Failed,
                $"the set list was saved as revision {revision} but could not be read back; its id is {setListId}", null)
            : new SetListWriteFinished(requestId, SetListWriteResult.Saved, "", detail);
        return (answer, new SetListsChanged(setListId, revision, Deleted: false));
    }

    private (SetListWriteFinished Answer, SetListsChanged? Change)? Unusable(Guid requestId, StoredSetList? current, int revision)
    {
        if (current is null) return Refuse(requestId, SetListWriteResult.NotFound, NoSuchSet);
        return current.Revision == revision ? null : Stale(requestId, revision, current.Revision);
    }

    private async Task<(SetListWriteFinished Answer, SetListsChanged? Change)> RefusedByStoreAsync(ISetListStore sets, Guid requestId,
        Guid setListId, string name, int revision, SetListSaveOutcome outcome)
    {
        switch (outcome)
        {
            case SetListSaveOutcome.NameTaken:
                return Refuse(requestId, SetListWriteResult.NameTaken, $"there is already a set list called \"{name}\"");
            case SetListSaveOutcome.NotFound:
                return Refuse(requestId, SetListWriteResult.NotFound, NoSuchSet);
            case SetListSaveOutcome.UnknownSong:
                return Refuse(requestId, SetListWriteResult.Invalid, "one of the songs is not in the library");
            case SetListSaveOutcome.Stale:
                var now = await sets.FindAsync(setListId);
                return now is null
                    ? Refuse(requestId, SetListWriteResult.NotFound, NoSuchSet)
                    : Stale(requestId, revision, now.Revision);
            default:
                throw new InvalidOperationException($"unexpected answer from the set list store: {outcome}");
        }
    }

    private (SetListWriteFinished Answer, SetListsChanged? Change) Stale(Guid requestId, int revision, int current) =>
        Refuse(requestId, SetListWriteResult.Stale,
            $"the set list changed since revision {revision}; read it again with get_set_list (now revision {current})");

    private (SetListWriteFinished Answer, SetListsChanged? Change) Refuse(Guid requestId, SetListWriteResult result, string problem) =>
        (new SetListWriteFinished(requestId, result, problem, null), null);

    private DateTime Now() => _time.GetUtcNow().UtcDateTime;
}
