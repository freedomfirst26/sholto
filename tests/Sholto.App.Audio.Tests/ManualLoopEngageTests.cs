using Microsoft.Extensions.Options;
using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Stems;
using Xunit;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Loading;
using Sholto.App.Audio.Stems;

namespace Sholto.App.Audio.Tests;

/// <summary>A loop between two track times on the real loop logic, as manual LOOP IN / LOOP OUT and called saved
/// loops use it: a 120 BPM, 40 s track, playhead at 1 s.</summary>
public class ManualLoopEngageTests
{
    private const int Rate = 48000;
    private const double TrackSeconds = 40;
    private const double Tolerance = 1e-4;

    private readonly StemMixDataProvider _stems = new(new StemSamples([], [], [], []), Rate, Options.Create(new LoopOptions()));
    private readonly TrackAnalysis _analysis = new();
    private readonly List<LoopRegion?> _changes = [];

    private IDeckLooping Make(bool withStems = true)
    {
        var beats = Enumerable.Range(0, (int)(TrackSeconds * 2)).Select(i => i * 0.5).ToArray();
        _analysis.Set(new BasicAnalysis(null!, 120, beats, beats.Where((_, i) => i % 4 == 0).ToArray()));
        var looping = new DeckLooping(new RecordingDeckPlayback(() => withStems ? _stems : null), () => _analysis, () => Rate,
            () => (long)(TrackSeconds * Rate), Options.Create(new LoopOptions()), new RecordingLogFactory().Create("Deck"));
        looping.LoopChanged += _changes.Add;
        return looping;
    }

    [Fact]
    public void EngageLoop_WithStems_SetsRegionAndBeats()
    {
        var looping = Make();

        looping.EngageLoop(10.0, 12.0, 4);

        Assert.Equal(10.0, looping.ActiveLoopStartSec()!.Value, Tolerance);
        Assert.Equal(12.0, looping.ActiveLoopEndSec()!.Value, Tolerance);
        Assert.Equal(4, looping.ActiveLoopBeats);
        Assert.Equal(looping.ActiveLoop, _stems.ActiveLoop);
        Assert.Equal([looping.ActiveLoop], _changes);
    }

    [Fact]
    public void EngageLoop_WhileLooping_ReplacesNotExits()
    {
        var looping = Make();

        looping.EngageLoop(10.0, 12.0, 4);
        looping.EngageLoop(20.0, 21.0, null);

        Assert.Equal(20.0, looping.ActiveLoopStartSec()!.Value, Tolerance);
        Assert.Equal(21.0, looping.ActiveLoopEndSec()!.Value, Tolerance);
        Assert.Null(looping.ActiveLoopBeats);
        Assert.Equal(looping.ActiveLoop, _stems.ActiveLoop);
        Assert.Equal(2, _changes.Count);
        Assert.All(_changes, change => Assert.NotNull(change));
    }

    [Fact]
    public void EngageLoop_WithoutStems_DoesNothing()
    {
        var looping = Make(withStems: false);

        looping.EngageLoop(10.0, 12.0, 4);

        Assert.Null(looping.ActiveLoop);
        Assert.Null(looping.ActiveLoopStartSec());
        Assert.Empty(_changes);
    }

    [Fact]
    public void EngageLoop_BeforeTheTrackOrTooShort_DoesNothing()
    {
        var looping = Make();

        looping.EngageLoop(-0.5, 2.0, 4);
        looping.EngageLoop(10.0, 10.0, null);
        looping.EngageLoop(12.0, 10.0, null);

        Assert.Null(looping.ActiveLoop);
        Assert.Empty(_changes);
    }

    [Fact]
    public void EngageLoop_PastTheEnd_IsClampedToTheTrack()
    {
        var looping = Make();

        looping.EngageLoop(38.0, 45.0, null);

        Assert.Equal(TrackSeconds, looping.ActiveLoopEndSec()!.Value, Tolerance);
    }

    [Fact]
    public void ResizeLoop_WithoutLoop_DoesNothing()
    {
        var looping = Make();

        looping.ResizeLoop(10.0, 12.0, 4);

        Assert.Null(looping.ActiveLoop);
        Assert.Null(_stems.ActiveLoop);
        Assert.Empty(_changes);
    }

    [Fact]
    public void ResizeLoop_MovesBothEdges()
    {
        var looping = Make();
        looping.EngageLoop(10.0, 12.0, 4);

        looping.ResizeLoop(10.5, 13.5, 6);

        Assert.Equal(10.5, looping.ActiveLoopStartSec()!.Value, Tolerance);
        Assert.Equal(13.5, looping.ActiveLoopEndSec()!.Value, Tolerance);
        Assert.Equal(6, looping.ActiveLoopBeats);
        Assert.Equal(looping.ActiveLoop, _stems.ActiveLoop);
        Assert.Equal(2, _changes.Count);
    }

    [Fact]
    public void ResizeLoop_TooShort_KeepsTheLoop()
    {
        var looping = Make();
        looping.EngageLoop(10.0, 12.0, 4);
        var before = looping.ActiveLoop;

        looping.ResizeLoop(11.0, 11.0, null);

        Assert.Equal(before, looping.ActiveLoop);
        Assert.Single(_changes);
    }

    [Fact]
    public void ResizeLoop_WhileScratching_KeepsTheWrapHeldOff()
    {
        var looping = Make();
        looping.EngageLoop(0.5, 2.0, 3);
        var deck = (DeckLooping)looping;
        deck.SetWrapSuspended(true);

        looping.ResizeLoop(0.5, 3.0, 5);

        Assert.Null(_stems.ActiveLoop);
        deck.SetWrapSuspended(false);   // playhead at 1 s, inside the resized loop
        Assert.Equal(looping.ActiveLoop, _stems.ActiveLoop);
        Assert.Equal(3.0, looping.ActiveLoopEndSec()!.Value, Tolerance);
    }
}
