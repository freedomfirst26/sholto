using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Loading;
using Sholto.App.Decks.MarkerGrid;
using Xunit;

namespace Sholto.App.Audio.Tests;

/// <summary>Saved positions carried through the real grid edits: a deck beatgrid's <see cref="IDeckBeatgrid.GridAdjusted"/>
/// events fed to the <see cref="MarkerGridMapping"/>, as the grid follower does. A 128 BPM, 6 minute track whose first
/// downbeat is at 0.40 s.</summary>
public class SavedPositionsFollowGridTests
{
    private const int Rate = 48000;
    private const double TrackSeconds = 360;
    private const double DetectedBpm = 128;
    private const double DetectedDownbeat = 0.40;
    private const double Beat = 60.0 / DetectedBpm;
    private const double Tolerance = 1e-6;

    private readonly TrackAnalysis _analysis = new();
    private readonly MarkerGridMapping _mapping = new();
    private double _start;
    private double _end;

    private DeckBeatgrid Load(ImportedGridAdjustmentStore store)
    {
        var grid = new DeckBeatgrid(() => (long)(TrackSeconds * Rate), () => "/music/made-up/track.flac", () => _analysis,
            () => { }, _ => { }, store, new BeatgridFactory(), new RecordingLogFactory().Create("Deck"));
        grid.GridAdjusted += (before, after) => (_start, _end) = (_mapping.Map(_start, before, after), _mapping.MapEnd(_start, _end, before, after));
        double period = Beat;
        var beats = Enumerable.Range(0, (int)((TrackSeconds - DetectedDownbeat) / period))
            .Select(i => DetectedDownbeat + i * period).ToArray();
        grid.SetDetectedBasic(new BasicAnalysis(null!, DetectedBpm, beats, beats.Where((_, i) => i % 4 == 0).ToArray()));
        return grid;
    }

    private DeckBeatgrid Loaded() => Load(new ImportedGridAdjustmentStore(null));

    /// <summary>A 4-beat loop saved from the detected beat nearest <paramref name="sec"/>, plus <paramref name="offBeat"/> of a beat.</summary>
    private void SaveLoopNear(double sec, double offBeat = 0)
    {
        _start = DetectedDownbeat + (Math.Round((sec - DetectedDownbeat) / Beat) + offBeat) * Beat;
        _end = _start + 4 * Beat;
    }

    [Theory]
    [InlineData(60, 0)]
    [InlineData(120, 0)]
    [InlineData(180, 0)]
    [InlineData(240, 0)]
    [InlineData(240, 0.3)]
    [InlineData(300, 0.5)]
    public void BpmClicksThenResetPutsCuesAndLoopsBack(double sec, double offBeat)
    {
        var grid = Loaded();
        SaveLoopNear(sec, offBeat);
        var (start, end) = (_start, _end);

        for (var i = 0; i < 5; i++) grid.AdjustBpm(0.1);
        grid.ResetGrid();

        Assert.Equal(start, _start, Tolerance);
        Assert.Equal(end, _end, Tolerance);
    }

    [Theory]
    [InlineData(-1.0, 12)]
    [InlineData(1.0, 12)]
    [InlineData(0.1, 40)]
    public void ManyBpmEditsWithNudgesThenResetPutsThemBack(double delta, int clicks)
    {
        var grid = Loaded();
        SaveLoopNear(200);
        var (start, end) = (_start, _end);

        grid.NudgeGridFine(0.01);
        for (var i = 0; i < clicks; i++) grid.AdjustBpm(delta);
        grid.NudgeGridFine(0.02);
        grid.NudgeGrid(1);
        grid.ResetGrid();

        Assert.Equal(start, _start, Tolerance);
        Assert.Equal(end, _end, Tolerance);
    }

    [Theory]
    [InlineData(0.1)]
    [InlineData(1.0)]
    [InlineData(-1.0)]
    public void OneBpmEditKeepsEveryLoopFourBeats(double delta)
    {
        for (double sec = 20; sec < 350; sec += Beat)
        {
            var grid = Loaded();
            SaveLoopNear(sec);

            grid.AdjustBpm(delta);

            Assert.Equal(4.0, (_end - _start) * _analysis.Basic!.Bpm / 60.0, Tolerance);
        }
    }

    [Fact]
    public void TwoPointGridKeepsAFarCueOnItsAudioAndResetPutsItBack()
    {
        var grid = Loaded();
        SaveLoopNear(300);
        var (start, end) = (_start, _end);

        // Eight bars from the first downbeat at 128.5 BPM: over a beat of drift by 5:00, but the cue stays by its kick.
        grid.SetGridFromTwoPoints(0.41, 0.41 + 32 * 60.0 / 128.5);
        Assert.InRange(_start, start - Beat / 2, start + Beat / 2);
        for (var i = 0; i < 5; i++) grid.AdjustBpm(0.1);
        grid.NudgeGridFine(0.01);
        grid.ResetGrid();

        Assert.Equal(start, _start, Tolerance);
        Assert.Equal(end, _end, Tolerance);
    }

    [Fact]
    public void BpmClicksFromAnEarlierSessionAreUndoneToo()
    {
        var grid = Load(new ImportedGridAdjustmentStore(null) { Saved = new(128.5, 0.0) });
        _start = DetectedDownbeat + 500 * 60.0 / 128.5;   // where the clicks left beat 500
        _end = _start + 4 * 60.0 / 128.5;

        grid.ResetGrid();

        Assert.Equal(DetectedDownbeat + 500 * Beat, _start, Tolerance);
        Assert.Equal(DetectedDownbeat + 504 * Beat, _end, Tolerance);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ResetOfAnImportedHalfTempoGridLeavesCuesOnTheirAudio(bool importedInAnEarlierSession)
    {
        var store = new ImportedGridAdjustmentStore(new(64, DetectedDownbeat));
        if (importedInAnEarlierSession) store.Saved = new(64, 0.0);
        var grid = Load(store);
        SaveLoopNear(120);
        var start = _start;

        grid.ResetGrid();

        Assert.InRange(_start, start - Beat, start + Beat);
    }
}
