using Sholto.Data.Cues;

namespace Sholto.App.Tests.Decks.Previews;

/// <summary>CUE and a hot-cue pad held at the same time on a stopped deck: the last one pressed owns the playhead, and letting go of the
/// other changes nothing.</summary>
public class CueAndHotCueTogetherTests
{
    private const int Pad = 1;
    private const double CueSec = 10;
    private const double PadSec = 30;

    private readonly HotCueRig _rig = new();

    public CueAndHotCueTogetherTests()
    {
        _rig.HotCues.Attach(_rig.Store);
        _rig.CuePoint.Attach(_rig.CueStore);
        _rig.Load(HotCueRig.Alpha, playheadSec: PadSec);
        PressPad();
        ReleasePad();
        _rig.HotCues.SetMode(0, Pad, HotCueTriggerMode.Hold);
        _rig.Park(CueSec);
        PressCue();   // sets the cue point here
        ReleaseCue();
    }

    [Fact]
    public void A_pad_pressed_under_a_held_CUE_owns_the_deck_until_it_is_let_go()
    {
        PressCue();
        PressPad();
        _rig.Park(PadSec + 1);

        ReleaseCue();
        Assert.True(_rig.Deck1.IsPlaying);
        Assert.Equal(PadSec + 1, _rig.Deck1.PlaybackSeconds, 3);

        ReleasePad();
        Assert.False(_rig.Deck1.IsPlaying);
        Assert.Equal(PadSec, _rig.Deck1.PlaybackSeconds, 3);
    }

    [Fact]
    public void CUE_pressed_under_a_held_pad_stops_at_the_cue_point_and_letting_go_of_the_pad_leaves_it_there()
    {
        PressPad();
        _rig.Park(PadSec + 1);

        PressCue();
        Assert.False(_rig.Deck1.IsPlaying);
        Assert.Equal(CueSec, _rig.Deck1.PlaybackSeconds, 3);

        ReleasePad();
        Assert.False(_rig.Deck1.IsPlaying);
        Assert.Equal(CueSec, _rig.Deck1.PlaybackSeconds, 3);

        ReleaseCue();
        Assert.False(_rig.Deck1.IsPlaying);
        Assert.Equal(CueSec, _rig.Deck1.PlaybackSeconds, 3);
    }

    private void PressPad() => _rig.HotCues.Press(0, Pad, true);
    private void ReleasePad() => _rig.HotCues.Press(0, Pad, false);
    private void PressCue() => _rig.CuePoint.Press(0, true);
    private void ReleaseCue() => _rig.CuePoint.Press(0, false);
}
