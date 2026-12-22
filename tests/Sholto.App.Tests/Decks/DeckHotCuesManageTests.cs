using Sholto.Data.Cues;
using Sholto.Data.Mixer;

namespace Sholto.App.Tests.Decks;

/// <summary>Managing hot cues from the cue pane: set at the playhead, rename and recolour, and both decks on one track.</summary>
public class DeckHotCuesManageTests
{
    private readonly HotCueRig _rig = new();
    private readonly RecordingHandler<DeckHotCuesChanged> _published = new();

    public DeckHotCuesManageTests()
    {
        _rig.Bus.Subscribe(_published);
        _rig.HotCues.Attach(_rig.Store);
    }

    private HotCue[] Latest(int deck) => _published.Received.Last(e => e.Deck == deck).Cues;

    [Fact]
    public void SetAtPlayhead_saves_a_green_cue_on_an_empty_pad_only()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 10.1);
        _rig.HotCues.SetAtPlayhead(0, 3);
        Assert.Equal(new HotCue(3, 10.0, CueColour.Green), Assert.Single(Latest(0)));

        _rig.Park(20);
        _rig.HotCues.SetAtPlayhead(0, 3);   // set already: nothing moves
        Assert.Equal(10.0, Assert.Single(Latest(0)).PositionSec, 6);
    }

    [Fact]
    public async Task Update_renames_and_recolours_and_the_store_keeps_the_name()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 10);
        _rig.HotCues.SetAtPlayhead(0, 1);

        _rig.HotCues.Update(0, 1, CueColour.Purple, "  Drop  ");

        var cue = Assert.Single(Latest(0));
        Assert.Equal(new HotCue(1, 10.0, CueColour.Purple, "Drop"), cue);
        await _rig.HotCues.ReloadAsync(0);
        Assert.Equal(cue, Assert.Single(await _rig.Store.ListAsync(_rig.IdOf(HotCueRig.Alpha))));
    }

    [Fact]
    public void Update_with_a_blank_name_clears_it_and_an_empty_pad_is_left_alone()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 10);
        _rig.HotCues.SetAtPlayhead(0, 1);
        _rig.HotCues.Update(0, 1, CueColour.Red, "x");
        _rig.HotCues.Update(0, 1, CueColour.Red, " ");
        Assert.Null(Assert.Single(Latest(0)).Name);

        _rig.HotCues.Update(0, 5, CueColour.Red, "ghost");
        Assert.Single(Latest(0));
    }

    [Fact]
    public void A_change_on_one_deck_reaches_the_other_deck_holding_the_same_track()
    {
        _rig.Load(HotCueRig.Alpha, playheadSec: 10);
        _rig.LoadDeck2(HotCueRig.Alpha);
        _rig.HotCues.ReloadAsync(1).GetAwaiter().GetResult();

        _rig.HotCues.SetAtPlayhead(0, 2);
        Assert.Equal(2, Assert.Single(Latest(1)).Pad);

        _rig.HotCues.Update(0, 2, CueColour.Blue, "Hook");
        Assert.Equal(new HotCue(2, 10.0, CueColour.Blue, "Hook"), Assert.Single(Latest(1)));

        _rig.HotCues.Delete(0, 2);
        Assert.Empty(Latest(1));
    }
}
