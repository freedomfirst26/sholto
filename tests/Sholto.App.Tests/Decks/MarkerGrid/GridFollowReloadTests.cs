using Sholto.App.Decks;
using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.App.Tests.Decks.MarkerGrid;

/// <summary>After the grid follower rewrote a track's positions in the store, <see cref="IDeckHotCues.ReloadAsync"/> and
/// <see cref="IDeckCuePoint.ReloadAsync"/> show where they went.</summary>
public class GridFollowReloadTests
{
    private readonly HotCueRig _rig = new();

    [Fact]
    public async Task HotCuesReloadShowsTheMovedCue()
    {
        var published = new RecordingHandler<DeckHotCuesChanged>();
        _rig.Bus.Subscribe(published);
        _rig.HotCues.Attach(_rig.Store);
        await _rig.Store.SetAsync(_rig.IdOf(HotCueRig.Alpha), new HotCue(0, 16.0, CueColour.Red));
        _rig.Load(HotCueRig.Alpha);

        await _rig.Store.SetAsync(_rig.IdOf(HotCueRig.Alpha), new HotCue(0, 16.01, CueColour.Red));
        await _rig.HotCues.ReloadAsync(0);

        Assert.Equal(16.01, Assert.Single(published.Received[^1].Cues).PositionSec, 9);
    }

    [Fact]
    public async Task CuePointReloadShowsTheMovedCuePoint()
    {
        var published = new RecordingHandler<DeckCuePointChanged>();
        _rig.Bus.Subscribe(published);
        _rig.CuePoint.Attach(_rig.CueStore);
        await _rig.CueStore.SetAsync(_rig.IdOf(HotCueRig.Alpha), 16.0);
        _rig.Load(HotCueRig.Alpha);

        await _rig.CueStore.SetAsync(_rig.IdOf(HotCueRig.Alpha), 16.01);
        await _rig.CuePoint.ReloadAsync(0);
        _rig.Clock.Tick();

        Assert.Equal(16.01, published.Received[^1].PositionSec!.Value, 9);
    }

    [Fact]
    public async Task ReloadOfAnUnknownDeckDoesNothing()
    {
        await _rig.HotCues.ReloadAsync(5);
        await _rig.CuePoint.ReloadAsync(-1);
    }
}
