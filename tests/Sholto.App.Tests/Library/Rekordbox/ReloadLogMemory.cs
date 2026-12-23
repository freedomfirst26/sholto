using Sholto.App.Decks.MemoryCues;
using Sholto.App.Library.Markers;
using Sholto.Data.Cues;

namespace Sholto.App.Tests.Library.Rekordbox;

/// <summary>Deck memory that writes each reload to a shared log and does nothing else.</summary>
internal sealed class ReloadLogMemory(List<string> log) : IDeckMemory
{
    private readonly List<string> _log = log;

    public void Attach(IMemoryPointStore store) { }
    public IReadOnlyList<MemoryPoint> PointsOf(int deck) => [];
    public void Save(int deck) { }
    public void Call(int deck, CallDirection direction) { }
    public void CallPoint(int deck, int id) { }
    public void DeleteCalled(int deck) { }
    public void Update(int deck, MemoryPoint point) { }
    public void Delete(int deck, int id) { }

    public Task ReloadAsync(int deck)
    {
        _log.Add($"memory {deck}");
        return Task.CompletedTask;
    }
}
