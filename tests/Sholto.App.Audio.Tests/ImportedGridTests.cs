using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Xunit;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Loading;

namespace Sholto.App.Audio.Tests;

/// <summary>A grid imported from a library (rekordbox) becomes the track's ordinary saved adjustment the first time its
/// analysis lands, unless the DJ already adjusted the grid in Sholto. A 128 BPM, 60 s track whose first downbeat is at
/// 0.40 s.</summary>
public class ImportedGridTests
{
    private const int Rate = 48000;
    private const double TrackSeconds = 60;
    private const double DetectedBpm = 128;
    private const double DetectedDownbeat = 0.40;
    private const string Path = "/music/made-up/track.flac";

    private readonly TrackAnalysis _analysis = new();
    private readonly List<(Beatgrid Before, Beatgrid After)> _raised = [];
    private string? _currentPath = Path;

    private DeckBeatgrid Make(ImportedGridAdjustmentStore store)
    {
        var grid = new DeckBeatgrid(() => (long)(TrackSeconds * Rate), () => _currentPath, () => _analysis,
            () => { }, _ => { }, store, new BeatgridFactory(), new RecordingLogFactory().Create("Deck"));
        grid.GridAdjusted += (before, after) => _raised.Add((before, after));
        return grid;
    }

    private static BasicAnalysis Detection()
    {
        double period = 60.0 / DetectedBpm;
        var beats = Enumerable.Range(0, (int)((TrackSeconds - DetectedDownbeat) / period))
            .Select(i => DetectedDownbeat + i * period).ToArray();
        return new BasicAnalysis(null!, DetectedBpm, beats, beats.Where((_, i) => i % 4 == 0).ToArray());
    }

    [Fact]
    public void ImportedGrid_DownbeatLandsWhereRekordboxPutIt()
    {
        var store = new ImportedGridAdjustmentStore(new(127.5, 1.0));
        var grid = Make(store);

        grid.SetDetectedBasic(Detection());

        var effective = _analysis.Basic!;
        Assert.Equal(127.5, effective.Bpm, 1e-9);
        Assert.Contains(effective.DownbeatTimes, t => Math.Abs(t - 1.0) < 1e-6);
        Assert.True(grid.IsGridNudged);
        var put = Assert.Single(store.Puts);
        Assert.Equal((Path, (double?)127.5, 1.0 - DetectedDownbeat, BeatgridAnalyzer.GridVersion),
            (put.Path, put.BpmOverride, Math.Round(put.OffsetSec, 9), put.GridVersion));
        Assert.Empty(_raised);
    }

    [Fact]
    public void ImportedGrid_IgnoredWhenTheDjAdjustedTheGrid()
    {
        var store = new ImportedGridAdjustmentStore(new(127.5, 1.0)) { Saved = new(null, 0.02) };
        var grid = Make(store);

        grid.SetDetectedBasic(Detection());

        Assert.Equal(DetectedBpm, _analysis.Basic!.Bpm, 1e-9);
        Assert.Equal(DetectedDownbeat + 0.02, _analysis.Basic.DownbeatTimes[0], 1e-6);
        Assert.Empty(store.Puts);
    }

    [Fact]
    public void ImportedGrid_NotAppliedWhenTheTrackIsSwappedMidRead()
    {
        var store = new ImportedGridAdjustmentStore(new(127.5, 1.0)) { ImportedRead = new TaskCompletionSource() };
        var grid = Make(store);

        grid.SetDetectedBasic(Detection());
        _currentPath = "/music/made-up/other.flac";
        store.ImportedRead.SetResult();

        Assert.False(grid.IsGridNudged);
        Assert.Equal(DetectedBpm, _analysis.Basic!.Bpm, 1e-9);
        Assert.Empty(store.Puts);
    }

    [Fact]
    public void ImportedGrid_SameBpmGivesNoOverride()
    {
        var store = new ImportedGridAdjustmentStore(new(DetectedBpm, 1.0));
        var grid = Make(store);

        grid.SetDetectedBasic(Detection());

        var put = Assert.Single(store.Puts);
        Assert.Null(put.BpmOverride);
        Assert.Equal(1.0 - DetectedDownbeat, put.OffsetSec, 1e-9);
        Assert.Contains(_analysis.Basic!.DownbeatTimes, t => Math.Abs(t - 1.0) < 1e-6);
        Assert.Empty(_raised);
    }
}
