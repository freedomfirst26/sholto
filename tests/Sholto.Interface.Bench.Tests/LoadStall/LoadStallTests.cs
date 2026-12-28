using Sholto.Interface.Bench.LoadStall;

namespace Sholto.Interface.Bench.Tests.LoadStall;

/// <summary>Deck 1 plays while deck 2 loads a 5-minute track and switches to its stems, again and again: the playing deck's
/// audio must never stall, and a load must not make the GC pause the process. Real time, so it owns its collection.</summary>
[Collection(LoadStallCollection.Name)]
public class LoadStallTests(LoadStallRig rig) : IClassFixture<LoadStallRig>
{
    private readonly LoadStallRig _rig = rig;

    private LoadStallProbe Probe
    {
        get
        {
            new NativeLibraryGate().SkipWithoutIt();
            return _rig.Probe;
        }
    }

    [Fact]
    [Trait("Category", "Timing")]
    public void Loading_a_track_and_its_stems_never_stalls_the_playing_deck()
    {
        var report = Probe.Run(_rig.Fixture, gcPolicyOff: false);
        string detail = string.Join(Environment.NewLine, report.Lines());

        Assert.True(report.Timing.Callbacks > 100, detail);
        Assert.True(report.Timing.LateCallbacks == 0, detail);
        Assert.True(report.AudioThreadAllocatedBytes == 0, detail);
        Assert.Equal(_rig.Settings.Loads, report.Measured.Count());
        foreach (var load in report.Measured)
        {
            Assert.True(load.GcPauseMs < 20, detail);
            Assert.True(load.Gen2 == 0, detail);
        }
    }

    [Fact]
    public void The_playing_deck_sounds_the_same_with_and_without_the_loads()
    {
        var quiet = Probe.RenderPlayingDeck(_rig.Fixture, withLoads: false);
        var busy = Probe.RenderPlayingDeck(_rig.Fixture, withLoads: true);

        Assert.Equal(quiet.Length, busy.Length);
        Assert.True(quiet.AsSpan().SequenceEqual(busy), "deck 1's output changed while deck 2 loaded");
        Assert.Contains(quiet, s => Math.Abs(s) > 0.01f);
    }

    [Fact]
    public void Switching_to_stems_mid_play_has_no_gap_seek_or_fade()
    {
        var mix = Probe.RenderLoadedDeck(_rig.Fixture, switchToStems: false);
        var stems = Probe.RenderLoadedDeck(_rig.Fixture, switchToStems: true);

        Assert.Equal(mix.Length, stems.Length);
        float worst = 0;
        for (int i = 0; i < mix.Length; i++) worst = Math.Max(worst, Math.Abs(mix[i] - stems[i]));
        // The balanced stems sum back to the track to float rounding; a buffer of silence or a fade would be ~0.2.
        Assert.True(worst < 1e-4f, $"largest difference {worst}");
        Assert.Contains(mix, s => Math.Abs(s) > 0.01f);
    }
}
