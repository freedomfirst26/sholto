using Sholto.App.Library.Markers;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.App.Tests.Library;

/// <summary>Memory cues and saved loops held in memory, per track, ids counting up from 1.</summary>
internal sealed class FakeMemoryPointStore : IMemoryPointStore
{
    private readonly Dictionary<Guid, List<MemoryPoint>> _points = [];
    private int _nextId = 1;

    public List<string> Calls { get; } = [];

    public Task<IReadOnlyList<MemoryPoint>> ListAsync(Guid trackId) =>
        Task.FromResult<IReadOnlyList<MemoryPoint>>(
            _points.TryGetValue(trackId, out var list) ? list.OrderBy(p => p.StartSec).ToList() : []);

    public Task<MemoryPoint> AddAsync(Guid trackId, double startSec, double? endSec, CueColour colour)
    {
        Calls.Add($"add {startSec}");
        var point = new MemoryPoint(_nextId++, startSec, endSec, colour, null, false);
        if (!_points.TryGetValue(trackId, out var list)) _points[trackId] = list = [];
        list.Add(point);
        return Task.FromResult(point);
    }

    public Task UpdateAsync(Guid trackId, MemoryPoint point)
    {
        Calls.Add($"update {point.Id}");
        if (!_points.TryGetValue(trackId, out var list)) return Task.CompletedTask;
        var index = list.FindIndex(p => p.Id == point.Id);
        if (index < 0) return Task.CompletedTask;
        if (point.IsActiveLoop)
            for (var i = 0; i < list.Count; i++) list[i] = list[i] with { IsActiveLoop = false };
        list[index] = point;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid trackId, int id)
    {
        Calls.Add($"delete {id}");
        if (_points.TryGetValue(trackId, out var list)) list.RemoveAll(p => p.Id == id);
        return Task.CompletedTask;
    }
}
