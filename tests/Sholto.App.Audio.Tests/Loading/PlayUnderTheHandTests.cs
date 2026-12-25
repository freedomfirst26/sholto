using Sholto.Data.Cues;

namespace Sholto.App.Audio.Tests.Loading;

/// <summary>PLAY and the hot-cue pads while the record is not simply playing or standing still: a hand on it, or a brake still
/// turning. On the real deck, so it is the player that has to run or stand.</summary>
public sealed class PlayUnderTheHandTests : IDisposable
{
    private const int SettleFrames = 30;
    private const int BrakeFrames = 90;

    private readonly DeckLoadRig _rig = new();

    public PlayUnderTheHandTests() => _rig.PutOldTrackOn();

    public void Dispose() => _rig.Dispose();

    private void HandOn()
    {
        _rig.Scratch.Touch(0, touching: true, shifted: false);
        _rig.Frames(3);
    }

    private void HandOff()
    {
        _rig.Scratch.Touch(0, touching: false, shifted: false);
        _rig.Frames(SettleFrames);
    }

    [Fact]
    public void Play_with_a_hand_on_a_stopped_record_plays_when_the_hand_lifts()
    {
        HandOn();
        _rig.PressPlay();
        _rig.Frames(10);
        Assert.True(_rig.Session.IsScratching);   // held: the hand has it

        HandOff();

        Assert.False(_rig.Session.IsScratching);
        Assert.True(_rig.Deck.IsPlaying);
        Assert.True(_rig.Session.IsPlaying);
    }

    [Fact]
    public void Play_in_the_very_moment_the_hand_lands_counts_too()
    {
        _rig.Scratch.Touch(0, touching: true, shifted: false);
        _rig.PressPlay();                         // before the next frame
        _rig.Frames(3);

        HandOff();

        Assert.True(_rig.Deck.IsPlaying);
    }

    [Fact]
    public void Play_twice_with_a_hand_on_a_stopped_record_leaves_it_stopped()
    {
        HandOn();
        _rig.PressPlay();
        _rig.PressPlay();

        HandOff();

        Assert.False(_rig.Deck.IsPlaying);
    }

    [Fact]
    public void Without_play_a_stopped_record_stays_stopped_when_the_hand_lifts()
    {
        HandOn();

        HandOff();

        Assert.False(_rig.Deck.IsPlaying);
    }

    [Fact]
    public void Play_with_a_hand_on_a_playing_record_stops_it_when_the_hand_lifts()
    {
        _rig.PlayOldTrack();
        HandOn();
        _rig.PressPlay();

        HandOff();

        Assert.False(_rig.Deck.IsPlaying);
        Assert.False(_rig.Session.IsPlaying);
    }

    [Fact]
    public void Play_twice_with_a_hand_on_a_playing_record_plays_on_when_the_hand_lifts()
    {
        _rig.PlayOldTrack();
        HandOn();
        _rig.PressPlay();
        _rig.PressPlay();
        Assert.True(_rig.Session.IsScratching);   // still held

        HandOff();

        Assert.True(_rig.Deck.IsPlaying);
    }

    [Fact]
    public void The_brake_still_stops_the_deck_and_a_second_press_still_takes_it_back()
    {
        _rig.PlayOldTrack();
        _rig.PressPlay();
        _rig.Frames(BrakeFrames);
        Assert.False(_rig.Deck.IsPlaying);

        _rig.PlayOldTrack();
        _rig.PressPlay();
        _rig.Frames(10);
        _rig.PressPlay();
        _rig.Frames(BrakeFrames);
        Assert.True(_rig.Deck.IsPlaying);
    }

    [Fact]
    public void A_hot_cue_while_the_deck_brakes_jumps_and_plays_on()
    {
        _rig.PlayOldTrack();
        _rig.PressPlay();
        _rig.Frames(10);
        Assert.True(_rig.Session.IsBraking);

        _rig.HotCues.Press(0, 0, true);
        Assert.Equal(OneCueStore.PositionSec, _rig.Session.PlaybackSeconds, 1);
        _rig.HotCues.Press(0, 0, false);
        _rig.Frames(BrakeFrames);

        Assert.True(_rig.Deck.IsPlaying);
        Assert.False(_rig.Session.IsScratching);
    }

    [Fact]
    public void A_held_hot_cue_while_the_deck_brakes_plays_until_it_is_let_go()
    {
        _rig.HotCues.SetMode(0, 0, HotCueTriggerMode.Hold);
        _rig.PlayOldTrack();
        _rig.PressPlay();
        _rig.Frames(10);

        _rig.HotCues.Press(0, 0, true);
        _rig.Frames(BrakeFrames);
        Assert.True(_rig.Deck.IsPlaying);

        _rig.HotCues.Press(0, 0, false);
        Assert.False(_rig.Deck.IsPlaying);
        Assert.Equal(OneCueStore.PositionSec, _rig.Session.PlaybackSeconds, 1);
    }
}
