using Sholto.App.Library.SetLists;
using Sholto.Data.SetLists;

namespace Sholto.App.Tests.SetLists;

/// <summary>A set list store that keeps the port's promises in memory, and can be told to fail.</summary>
internal sealed class InMemorySetListStore : ISetListStore
{
    private readonly Dictionary<Guid, StoredSetList> _sets = [];

    /// <summary>Thrown by the next save, once.</summary>
    public Exception? NextSaveFailure { get; set; }

    /// <summary>Given instead of saving, when set.</summary>
    public SetListSaveOutcome? SaveOutcome { get; set; }

    /// <summary>Runs just before a save is judged: a way to slip another edit in between.</summary>
    public Action? BeforeSave { get; set; }

    public void Put(StoredSetList set) => _sets[set.Id] = set;

    public Task<IReadOnlyList<SetListSummary>> ListAsync() => throw new NotSupportedException();

    public async Task<StoredSetList?> FindAsync(Guid id)
    {
        await Task.Yield();
        return _sets.GetValueOrDefault(id);
    }

    public async Task<SetListSaveOutcome> SaveAsync(StoredSetList set, int expectedRevision)
    {
        await Task.Yield();
        BeforeSave?.Invoke();
        if (NextSaveFailure is { } failure)
        {
            NextSaveFailure = null;
            throw failure;
        }
        if (SaveOutcome is { } outcome) return outcome;
        if (_sets.Values.Any(other => other.Id != set.Id && string.Equals(other.Name, set.Name, StringComparison.OrdinalIgnoreCase)))
            return SetListSaveOutcome.NameTaken;
        if (expectedRevision != 0 && Judge(set.Id, expectedRevision) is var judged and not SetListSaveOutcome.Saved) return judged;
        Put(set with { Revision = expectedRevision + 1 });
        return SetListSaveOutcome.Saved;
    }

    public async Task<SetListSaveOutcome> DeleteAsync(Guid id, int expectedRevision)
    {
        await Task.Yield();
        var judged = Judge(id, expectedRevision);
        if (judged == SetListSaveOutcome.Saved) _sets.Remove(id);
        return judged;
    }

    private SetListSaveOutcome Judge(Guid id, int expectedRevision)
    {
        if (!_sets.TryGetValue(id, out var stored)) return SetListSaveOutcome.NotFound;
        return stored.Revision == expectedRevision ? SetListSaveOutcome.Saved : SetListSaveOutcome.Stale;
    }
}
