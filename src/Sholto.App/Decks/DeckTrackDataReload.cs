using Sholto.App.Decks.MemoryCues;
using Sholto.Data.Timing;

namespace Sholto.App.Decks;

public sealed class DeckTrackDataReload(IDeckMemory memory, IDeckHotCues hotCues, IDeckCuePoint cuePoint, IAppThread appThread)
    : IDeckTrackDataReload
{
    private readonly IDeckMemory _memory = memory;
    private readonly IDeckHotCues _hotCues = hotCues;
    private readonly IDeckCuePoint _cuePoint = cuePoint;
    private readonly IAppThread _appThread = appThread;

    public async Task ReloadAsync(int deck, Func<bool> sameTrackLoaded)
    {
        await ReloadOneAsync(sameTrackLoaded, () => _memory.ReloadAsync(deck));
        await ReloadOneAsync(sameTrackLoaded, () => _hotCues.ReloadAsync(deck));
        await ReloadOneAsync(sameTrackLoaded, () => _cuePoint.ReloadAsync(deck));
    }

    private async Task ReloadOneAsync(Func<bool> sameTrackLoaded, Func<Task> reload)
    {
        var running = await _appThread.InvokeAsync(() => sameTrackLoaded() ? reload() : Task.CompletedTask);
        await running;
    }
}
