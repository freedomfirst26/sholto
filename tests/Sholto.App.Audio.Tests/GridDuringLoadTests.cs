using Sholto.App.Analysis.Analyzers;
using Sholto.App.Analysis.Analyzers.Beats;
using Sholto.App.Audio.Decks;
using Sholto.App.Audio.Loading;

namespace Sholto.App.Audio.Tests;

/// <summary>While a new track loads the deck still has the old one's file path. Nothing done or answered in that time may touch the
/// old track's saved grid, or put the old track's correction on the new one.</summary>
public class GridDuringLoadTests
{
    private const int Rate = 48000;
    private const string OldPath = "/music/made-up/old.flac";

    private readonly TrackAnalysis _analysis = new();
    private readonly GatedGridAdjustmentStore _store = new();
    private readonly DeckBeatgrid _grid;

    public GridDuringLoadTests() =>
        _grid = new DeckBeatgrid(() => 60L * Rate, () => OldPath, () => _analysis, () => { }, _ => { }, _store, new BeatgridFactory(),
            new RecordingLogFactory().Create("Deck"));

    private static BasicAnalysis Detection()
    {
        var beats = Enumerable.Range(0, 100).Select(i => i * 0.5).ToArray();
        return new BasicAnalysis(null!, 120, beats, beats.Where((_, i) => i % 4 == 0).ToArray());
    }

    [Fact]
    public void Reset_pressed_while_the_next_track_loads_leaves_the_old_tracks_saved_grid_alone()
    {
        _grid.SetDetectedBasic(Detection());
        _store.Answer(new(123, 0.25));
        Assert.True(_grid.IsGridNudged);

        _grid.ResetForNewTrack();
        _grid.ResetGrid();

        Assert.Empty(_store.Puts);
    }

    [Fact]
    public void Reset_on_the_track_that_is_there_still_saves_the_reset()
    {
        _grid.SetDetectedBasic(Detection());
        _store.Answer(new(123, 0.25));

        _grid.ResetGrid();

        Assert.Equal((OldPath, null, 0.0), Assert.Single(_store.Puts));
        Assert.False(_grid.IsGridNudged);
    }

    [Fact]
    public void A_correction_read_for_the_old_track_does_not_land_on_the_next_one()
    {
        _grid.SetDetectedBasic(Detection());   // its saved correction is being read...

        _grid.ResetForNewTrack();              // ...when the next load begins; the path is still the old one's
        _store.Answer(new(123, 0.25));

        Assert.False(_grid.IsGridNudged);
    }
}
