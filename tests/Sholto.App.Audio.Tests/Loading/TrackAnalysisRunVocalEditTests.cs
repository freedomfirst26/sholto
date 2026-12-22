using Sholto.App.Analysis.Stores;
using Sholto.Data.VocalClash;

namespace Sholto.App.Audio.Tests.Loading;

public class TrackAnalysisRunVocalEditTests
{
    private const string Track = "/music/a.mp3";
    private static readonly VocalRegion[] Detected = [new(1, 3), new(5, 8)];

    private static IReadOnlyList<VocalRegion>? Regions(TrackAnalysisRunRig rig) => rig.Run.Analysis.Get<IReadOnlyList<VocalRegion>>();

    private static async Task<TrackAnalysisRunRig> LoadedAsync(InMemoryVocalRegionEditStore store)
    {
        var rig = new TrackAnalysisRunRig(vocalEdits: store);
        rig.Load(Track);
        rig.Pipeline.CompleteAll(Track, bpm: 120, vocals: Detected);
        await rig.SettleUntil(() => Regions(rig) is not null);
        return rig;
    }

    [Fact]
    public async Task Not_vocals_removes_the_bar_from_the_deck_and_is_saved()
    {
        var store = new InMemoryVocalRegionEditStore();
        var rig = await LoadedAsync(store);

        rig.Run.EraseVocalRegion(5, 8);
        await rig.SettleUntil(() => Regions(rig)!.Count == 1);

        Assert.Equal([new VocalRegion(1, 3)], Regions(rig));
        Assert.Equal([new VocalRegionChange(5, 8, VocalRegionEditKind.Erase)], await store.GetAsync(Track));
    }

    [Fact]
    public async Task A_saved_erase_is_applied_when_the_track_loads_again()
    {
        var store = new InMemoryVocalRegionEditStore();
        await store.AddAsync(Track, new VocalRegionChange(1, 3, VocalRegionEditKind.Erase));

        var rig = await LoadedAsync(store);

        Assert.Equal([new VocalRegion(5, 8)], Regions(rig));
    }

    [Fact]
    public async Task Restore_brings_back_the_detected_bars_and_forgets_the_edits()
    {
        var store = new InMemoryVocalRegionEditStore();
        var rig = await LoadedAsync(store);
        rig.Run.EraseVocalRegion(1, 3);
        await rig.SettleUntil(() => Regions(rig)!.Count == 1);

        rig.Run.RestoreVocalRegions();
        await rig.SettleUntil(() => Regions(rig)!.Count == 2);

        Assert.Equal(Detected, Regions(rig));
        Assert.Empty(await store.GetAsync(Track));
    }

    /// <summary>A burst, so that many edits are still queued on the thread pool when the next track starts loading.</summary>
    [Fact]
    public async Task Edits_made_just_before_another_track_loads_are_saved_for_the_track_they_were_made_on()
    {
        const int edits = 500;
        var store = new InMemoryVocalRegionEditStore();
        var rig = await LoadedAsync(store);

        for (var i = 0; i < edits; i++) rig.Run.EraseVocalRegion(i, i + 0.5);
        rig.Load("/music/b.mp3");

        int saved = 0, failed = 0;
        await rig.WaitUntil(() =>
        {
            saved = store.GetAsync(Track).GetAwaiter().GetResult().Count;
            failed = rig.Logs.Lines.Count(l => l.Message.StartsWith("vocal bar edit failed"));
            return saved + failed >= edits;
        });
        Assert.Equal((edits, 0), (saved, failed));
    }
}
