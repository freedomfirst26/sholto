using Sholto.App.Library.Markers;
using Sholto.App.Tests.Library;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.App.Tests.Decks.MemoryCues;

/// <summary>Memory points in memory whose writes can be held pending and released by the test, so a track change
/// can land while a save is in flight. Completion sources run continuations inline.</summary>
internal sealed class GatedMemoryPointStore : IMemoryPointStore
{
    private readonly FakeMemoryPointStore _inner = new();
    private readonly List<Func<Task>> _pending = [];

    public bool HoldWrites { get; set; }

    public Task<IReadOnlyList<MemoryPoint>> ListAsync(Guid trackId) => _inner.ListAsync(trackId);

    public Task<MemoryPoint> AddAsync(Guid trackId, double startSec, double? endSec, CueColour colour)
    {
        if (!HoldWrites) return _inner.AddAsync(trackId, startSec, endSec, colour);
        var done = new TaskCompletionSource<MemoryPoint>();
        _pending.Add(async () => done.SetResult(await _inner.AddAsync(trackId, startSec, endSec, colour)));
        return done.Task;
    }

    public Task UpdateAsync(Guid trackId, MemoryPoint point) => _inner.UpdateAsync(trackId, point);

    public Task DeleteAsync(Guid trackId, int id) => _inner.DeleteAsync(trackId, id);

    /// <summary>Stops holding and commits the held writes in call order.</summary>
    public void ReleaseWrites()
    {
        HoldWrites = false;
        var pending = _pending.ToArray();
        _pending.Clear();
        foreach (var write in pending) write().GetAwaiter().GetResult();
    }
}
