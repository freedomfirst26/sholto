using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Xunit;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Loading;

namespace Sholto.App.Audio.Tests;

/// <summary><see cref="IDeckBeatgrid.GridAdjusted"/> fires for the DJ's own grid adjustments only, with the effective
/// grid before and after, never for a track loading or its saved adjustment being applied. A 120 BPM, 40 s track whose
/// first downbeat is at 0 s.</summary>
public class GridAdjustedEventTests
{
    private const int Rate = 48000;
    private const double TrackSeconds = 40;
    private const double Tolerance = 1e-9;

    private readonly TrackAnalysis _analysis = new();
    private readonly List<(Beatgrid Before, Beatgrid After)> _raised = [];

    private DeckBeatgrid Make(SavedGridAdjustmentStore store)
    {
        var grid = new DeckBeatgrid(() => (long)(TrackSeconds * Rate), () => "/music/track.mp3", () => _analysis,
            () => { }, _ => { }, store, new BeatgridFactory(), new RecordingLogFactory().Create("Deck"));
        grid.GridAdjusted += (before, after) => _raised.Add((before, after));
        return grid;
    }

    private static BasicAnalysis Detection()
    {
        var beats = Enumerable.Range(0, (int)(TrackSeconds * 2)).Select(i => i * 0.5).ToArray();
        return new BasicAnalysis(null!, 120, beats, beats.Where((_, i) => i % 4 == 0).ToArray());
    }

    private DeckBeatgrid Loaded()
    {
        var grid = Make(new SavedGridAdjustmentStore(null, 0.0));
        grid.SetDetectedBasic(Detection());
        return grid;
    }

    [Fact]
    public void GridAdjusted_RaisedByNudgeWithBeforeAndAfter()
    {
        var grid = Loaded();

        grid.NudgeGridFine(0.01);

        var (before, after) = Assert.Single(_raised);
        Assert.Equal(0.01, after.AnchorSec - before.AnchorSec, Tolerance);
        Assert.Equal(before.BeatPeriodSec, after.BeatPeriodSec, Tolerance);
    }

    [Fact]
    public void GridAdjusted_RaisedByWholeBeatNudgeBpmEditTwoPointAndReset()
    {
        var grid = Loaded();

        grid.NudgeGrid(1);
        grid.AdjustBpm(1);
        grid.SetGridFromTwoPoints(1.0, 9.0);
        grid.ResetGrid();

        Assert.Equal(4, _raised.Count);
        Assert.Equal(0.5, _raised[0].After.AnchorSec - _raised[0].Before.AnchorSec, Tolerance);
        Assert.Equal(121, _raised[1].After.Bpm, 1e-6);
        Assert.Equal(_raised[2].After, _raised[3].Before);
        Assert.Equal(120, _raised[3].After.Bpm, 1e-6);
    }

    [Fact]
    public void GridAdjusted_NotRaisedByLoad()
    {
        var grid = Make(new SavedGridAdjustmentStore(122, 0.02));

        grid.SetDetectedBasic(Detection());

        Assert.True(grid.IsGridNudged);   // the saved adjustment was applied
        Assert.Empty(_raised);
    }

    [Fact]
    public void GridAdjusted_NotRaisedByANewTrackOrALoadedAdjustment()
    {
        var grid = Loaded();

        grid.ApplyGridAdjustment(121, 0.01);
        grid.ResetForNewTrack();
        grid.SetDetectedBasic(Detection());

        Assert.Empty(_raised);
    }

    [Fact]
    public void GridAdjusted_NotRaisedWhenTheGridDidNotChange()
    {
        var grid = Loaded();

        grid.ResetGrid();             // already the detected grid
        grid.NudgeGridFine(0.0);

        Assert.Empty(_raised);
    }

    [Fact]
    public void GridAdjusted_NotRaisedBeforeDetectionLands()
    {
        var grid = Make(new SavedGridAdjustmentStore(null, 0.0));

        grid.NudgeGridFine(0.01);
        grid.NudgeGrid(1);
        grid.AdjustBpm(1);

        Assert.Empty(_raised);
    }
}
