using Sholto.App.Audio.Loading;
using Sholto.App.Decks;
using Sholto.App.Decks.Readiness;
using Sholto.Data.Stems;

namespace Sholto.App.Audio.Tests.Loading;

/// <summary>A new track is on its way over one that is still in the player: what PLAY means meanwhile, what the old track may leave
/// behind when the new one lands, and what the deck is when it never does.</summary>
public sealed class LoadOverOldTrackTests : IDisposable
{
    // Longer than the vinyl brake takes to stop the deck.
    private const int BrakeFrames = 90;

    private readonly DeckLoadRig _rig = new();

    public void Dispose() => _rig.Dispose();

    // ---- PLAY ------------------------------------------------------------------------------------

    [Fact]
    public void Play_on_a_stopped_deck_waits_for_the_new_track_and_starts_it_when_it_lands()
    {
        _rig.PutOldTrackOn();
        _rig.BeginNewTrack();

        _rig.PressPlay();
        _rig.Frames(5);

        Assert.False(_rig.Deck.IsPlaying);       // never the old track under the new title
        Assert.True(_rig.Session.PlayWaiting);

        _rig.LandNewTrack();

        Assert.True(_rig.Deck.IsPlaying);
        Assert.True(_rig.Session.IsPlaying);
        Assert.False(_rig.Session.PlayWaiting);
        Assert.Equal(DeckLoadRig.New.FilePath, _rig.Deck.CurrentFilePath);
    }

    [Fact]
    public void Play_pressed_again_takes_it_back()
    {
        _rig.PutOldTrackOn();
        _rig.BeginNewTrack();
        _rig.PressPlay();

        _rig.PressPlay();
        _rig.LandNewTrack();

        Assert.False(_rig.Session.PlayWaiting);
        Assert.False(_rig.Deck.IsPlaying);
    }

    [Fact]
    public void Play_while_the_old_track_still_sounds_stops_it_and_does_not_start_the_new_one()
    {
        _rig.PutOldTrackOn();
        _rig.PlayOldTrack();
        _rig.BeginNewTrack();
        _rig.Frames(2);
        Assert.True(_rig.Deck.IsPlaying);        // it stays audible while the new one decodes

        _rig.PressPlay();
        _rig.Frames(BrakeFrames);

        Assert.False(_rig.Deck.IsPlaying);
        Assert.False(_rig.Session.PlayWaiting);

        _rig.LandNewTrack();
        _rig.Frames(5);

        Assert.False(_rig.Deck.IsPlaying);
    }

    [Fact]
    public void Another_load_or_an_empty_deck_forgets_the_play()
    {
        _rig.PutOldTrackOn();
        _rig.BeginNewTrack();
        _rig.PressPlay();

        _rig.BeginNewTrack();
        Assert.False(_rig.Session.PlayWaiting);

        _rig.PressPlay();
        _rig.Session.Unload();
        Assert.False(_rig.Session.PlayWaiting);
    }

    // ---- What the old track leaves behind ---------------------------------------------------------

    [Fact]
    public void A_new_track_that_lands_while_the_old_one_brakes_stays_still()
    {
        _rig.PutOldTrackOn();
        _rig.PlayOldTrack();
        _rig.BeginNewTrack();
        _rig.PressPlay();
        _rig.Frames(5);
        Assert.True(_rig.Session.IsBraking);

        _rig.LandNewTrack();
        for (int frame = 0; frame < BrakeFrames; frame++)
        {
            Assert.False(_rig.Deck.IsPlaying, $"the new track sounds {frame} frames after it landed");
            _rig.Frames(1);
        }
        Assert.Equal(0, _rig.Deck.PositionFrames);
        Assert.False(_rig.Session.IsScratching);
    }

    [Fact]
    public void A_new_track_that_lands_under_a_hand_stays_still_until_the_hand_moves()
    {
        _rig.PutOldTrackOn();
        _rig.PlayOldTrack();
        _rig.Scratch.Touch(0, touching: true, shifted: false);
        _rig.Frames(5);
        _rig.BeginNewTrack();

        _rig.LandNewTrack();
        _rig.Frames(5);
        Assert.False(_rig.Deck.IsPlaying);

        _rig.Scratch.Touch(0, touching: false, shifted: false);
        _rig.Frames(5);
        Assert.False(_rig.Deck.IsPlaying);
    }

    [Fact]
    public void A_loop_on_the_old_track_does_not_survive_as_a_ghost_on_the_new_one()
    {
        _rig.PutOldTrackOn();
        _rig.BeginNewTrack();
        _rig.Deck.EngageLoop(2, 4, 4);            // whatever set it
        Assert.NotNull(_rig.Deck.ActiveLoop);

        _rig.LandNewTrack();

        Assert.Null(_rig.Deck.ActiveLoop);
        _rig.Deck.DoubleLoop();
        Assert.Null(_rig.Deck.ActiveLoop);
    }

    // ---- The new track never comes -----------------------------------------------------------------

    [Fact]
    public void A_failed_load_gives_the_deck_back_to_the_old_track_in_every_respect()
    {
        _rig.PutOldTrackOn(bpm: 125, bpmMultiplier: 0.5);
        _rig.Deck.AdjustBpm(0.5);
        _rig.PlayOldTrack();
        var analysis = _rig.Deck.Analysis;
        _rig.BeginNewTrack();
        _rig.Frames(2);
        Assert.Equal(0, _rig.Session.SourceBpm);

        _rig.Session.LoadFailed();
        _rig.Frames(2);

        Assert.Equal(DeckContents.Loaded, _rig.Session.Contents);
        Assert.Equal(DeckLoadRig.Old, _rig.Session.LoadedTrack);
        Assert.Equal(DeckLoadRig.Old.FilePath, _rig.Deck.CurrentFilePath);
        Assert.Same(analysis, _rig.Deck.Analysis);
        Assert.Equal(125.5, _rig.Session.SourceBpm, 6);
        Assert.Equal(0.5, _rig.Session.BpmMultiplier);
        Assert.False(_rig.Session.SectionGrid.IsEmpty);
        Assert.True(_rig.Deck.StemsLoaded);
        Assert.True(_rig.Deck.IsPlaying);          // it never stopped sounding
        Assert.True(_rig.Session.IsPlaying);
    }

    [Fact]
    public void After_a_failed_load_the_grid_can_still_be_corrected_and_reset()
    {
        _rig.PutOldTrackOn(bpm: 125);
        _rig.Deck.AdjustBpm(0.5);
        _rig.BeginNewTrack();
        _rig.Session.LoadFailed();
        Assert.True(_rig.Deck.IsGridNudged);

        _rig.Deck.AdjustBpm(0.5);
        Assert.Equal(126, _rig.Session.SourceBpm, 6);
        _rig.Deck.ResetGrid();
        Assert.Equal(125, _rig.Session.SourceBpm, 6);
    }

    [Fact]
    public void Two_loads_in_a_row_that_both_fail_still_give_back_the_track_that_was_there()
    {
        _rig.PutOldTrackOn(bpm: 125);
        _rig.BeginNewTrack();
        _rig.BeginNewTrack();

        _rig.Session.LoadFailed();

        Assert.Equal(DeckLoadRig.Old, _rig.Session.LoadedTrack);
        Assert.Equal(125, _rig.Session.SourceBpm, 6);
    }

    [Fact]
    public void A_waiting_play_is_forgotten_when_the_load_fails()
    {
        _rig.PutOldTrackOn();
        _rig.BeginNewTrack();
        _rig.PressPlay();

        _rig.Session.LoadFailed();
        _rig.Frames(5);

        Assert.False(_rig.Session.PlayWaiting);
        Assert.False(_rig.Deck.IsPlaying);
        _rig.PressPlay();
        Assert.True(_rig.Deck.IsPlaying);          // and now PLAY plays the track whose title is up
    }

    [Fact]
    public void An_old_track_whose_analysis_was_cut_off_is_analysed_again()
    {
        _rig.PutOldTrackOn(stems: false);
        _rig.BeginNewTrack();

        _rig.Session.LoadFailed();

        // The stem run reports in at once (there is no separator here): the analysis was started for this track afresh.
        Assert.Equal(StemsState.NotInstalled, _rig.Deck.Analysis.Get<StemsStatus>()?.State);
        Assert.Equal(DeckLoadRig.Old.FilePath, _rig.Deck.CurrentFilePath);
    }

    [Fact]
    public void A_failed_load_on_an_empty_deck_leaves_nothing_but_the_title_that_failed()
    {
        _rig.BeginNewTrack();

        _rig.Session.LoadFailed();

        Assert.Equal(DeckContents.Failed, _rig.Session.Contents);
        Assert.Equal(DeckLoadRig.New, _rig.Session.LoadedTrack);
        Assert.False(_rig.Deck.IsLoaded);
        Assert.Null(_rig.Deck.CurrentFilePath);
    }

    [Fact]
    public void An_unloaded_deck_has_no_file_left_for_a_grid_edit_to_be_saved_to()
    {
        _rig.PutOldTrackOn();

        _rig.Session.Unload();

        Assert.Equal(DeckContents.Empty, _rig.Session.Contents);
        Assert.Null(_rig.Deck.CurrentFilePath);
    }
}
