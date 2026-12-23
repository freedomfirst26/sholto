using Sholto.Data.Cues;
using Sholto.Data.Decks;
using Sholto.Data.Library;
using Sholto.Data.SetLists;
using Sholto.Interface.MainUI.SetLists;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>An open join, through the set list it belongs to: every edit is a <see cref="SetJoins"/> on the bus.</summary>
public class JoinPanelTests
{
    private readonly SetListRig _rig = new();
    private readonly JoinSet _songs = new();

    [Fact]
    public void Dragging_the_left_handle_moves_both_songs_and_keeps_the_length()
    {
        var panel = Open(_songs.Ready());

        panel.BeginDrag(JoinHandle.Start);
        panel.DragTo(AxisOf(panel, 143.2), free: false);

        Assert.Equal(new JoinWindow(144, 8, 16), panel.Window);
        Assert.Empty(_rig.Sets.Joins);   // not while dragging
        panel.CompleteDrag();
        Assert.Equal(new SetJoinDraft(_rig.Vm.Rows[0].EntryId, false, 144, 8, 16, JoinStyle.Blend, "keep"), LastDraft);
        Assert.Equal(1, _rig.Sets.Joins[^1].Revision);
    }

    [Fact]
    public void Dragging_the_right_handle_changes_only_the_length()
    {
        var panel = Open(_songs.Ready());

        panel.BeginDrag(JoinHandle.End);
        panel.DragTo(AxisOf(panel, 161), free: false);
        panel.CompleteDrag();

        Assert.Equal(new JoinWindow(152, 16, 8), panel.Window);
        Assert.Equal(8, LastDraft.LengthBars);
    }

    [Theory]
    [InlineData(JoinHandle.Start, 149.4, 149, 13, 16)]
    [InlineData(JoinHandle.End, 163.4, 152, 16, 11)]
    public void Alt_frees_a_handle_from_the_phrase_lines(JoinHandle handle, double bar, int from, int to, int length)
    {
        var panel = Open(_songs.Ready());

        panel.BeginDrag(handle);
        panel.DragTo(AxisOf(panel, bar), free: true);

        Assert.Equal(new JoinWindow(from, to, length), panel.Window);
    }

    [Fact]
    public void A_handle_snaps_to_the_songs_own_phrase_lines()
    {
        var panel = Open(_songs.With(ReadyJoin(148, 12), _songs.From with { PhraseGrid = new DeckPhraseGrid(4, 8) }));

        panel.BeginDrag(JoinHandle.Start);
        panel.DragTo(AxisOf(panel, 157), free: false);

        Assert.Equal(156, panel.Window.FromBar);
    }

    [Fact]
    public void A_window_never_leaves_either_song()
    {
        var panel = Open(_songs.Ready());

        panel.BeginDrag(JoinHandle.Start);
        panel.DragTo(panel.Picture.AxisBars, free: true);
        Assert.Equal(new JoinWindow(168, 32, 16), panel.Window);
        panel.DragTo(-50, free: true);
        Assert.Equal(new JoinWindow(136, 0, 16), panel.Window);
        panel.CancelDrag();

        panel.BeginDrag(JoinHandle.End);
        panel.DragTo(-50, free: false);
        Assert.Equal(8, panel.Window.LengthBars);
        panel.DragTo(-50, free: true);
        Assert.Equal(1, panel.Window.LengthBars);
        panel.CancelDrag();

        Assert.Equal(new JoinWindow(152, 16, 16), panel.Window);
        Assert.Empty(_rig.Sets.Joins);
    }

    [Fact]
    public void The_songs_stand_still_during_a_drag_and_after_a_small_one()
    {
        var panel = Open(_songs.Ready());
        var before = (panel.Picture.AxisFromBar, panel.Picture.AxisToBar);

        panel.BeginDrag(JoinHandle.Start);
        panel.DragTo(AxisOf(panel, 144), free: false);
        Assert.Equal(before, (panel.Picture.AxisFromBar, panel.Picture.AxisToBar));
        panel.CompleteDrag();
        Assert.Equal(before, (panel.Picture.AxisFromBar, panel.Picture.AxisToBar));

        // Too near the edge: back in the middle.
        panel.BeginDrag(JoinHandle.Start);
        panel.DragTo(0, free: false);
        panel.CompleteDrag();
        Assert.Equal(panel.Window.FromBar - 16, panel.Picture.AxisFromBar);
    }

    [Fact]
    public void An_unplanned_join_opens_with_a_suggestion_that_is_saved_only_when_touched()
    {
        var panel = Open(_songs.Unplanned());

        Assert.Equal(new JoinWindow(152, 16, 16), panel.Window);
        _rig.Vm.ToggleJoin(_rig.Vm.Rows[0].Join!);
        Assert.Empty(_rig.Sets.Joins);

        _rig.Vm.ToggleJoin(_rig.Vm.Rows[0].Join!);
        _rig.Vm.Rows[0].Join!.Panel!.Choose(JoinStyle.Blend);
        Assert.Equal((152, 16, 16, JoinStyle.Blend), (LastDraft.FromBar, LastDraft.ToBar, LastDraft.LengthBars, LastDraft.Style));
    }

    [Fact]
    public void A_short_outro_and_a_missing_intro_still_give_a_suggestion_inside_both_songs()
    {
        var shortOutro = _songs.From with { Sections = [new SongProfileSection(DeckSectionKind.Outro, 176, 8, 5)] };
        var noIntro = _songs.To with { Sections = [] };

        Assert.Equal(new JoinWindow(176, 0, 8), new JoinWindowRules(shortOutro, noIntro).Suggest());
        Assert.Equal(new JoinWindow(168, 16, 16), new JoinWindowRules(_songs.From with { Sections = [] }, _songs.To).Suggest());
    }

    [Fact]
    public void The_length_steps_through_the_usual_lengths()
    {
        var panel = Open(_songs.With(ReadyJoin(100, 16)));
        var seen = new List<int>();

        while (panel.CanLengthen) { panel.Lengthen(); seen.Add(panel.Window.LengthBars); }
        while (panel.CanShorten) { panel.Shorten(); seen.Add(panel.Window.LengthBars); }

        Assert.Equal([32, 64, 32, 16, 8, 4, 2, 1], seen);
    }

    [Fact]
    public void A_length_with_no_room_is_not_offered()
    {
        var panel = Open(_songs.With(ReadyJoin(160, 16)));

        Assert.False(panel.CanLengthen);
        Assert.True(panel.CanShorten);
    }

    [Fact]
    public void Choosing_what_is_saved_already_sends_nothing_but_confirms_a_join_that_needs_a_check()
    {
        Open(_songs.Ready()).Choose(JoinStyle.Blend);
        Assert.Empty(_rig.Sets.Joins);

        var check = _songs.With(ReadyJoin(152, 16) with { State = JoinState.NeedsCheck });
        _rig.Sets.PutSilently(check);
        _rig.Vm.Open(check.Id);
        _rig.Vm.ToggleJoin(_rig.Vm.Rows[0].Join!);
        _rig.Vm.Rows[0].Join!.Panel!.Choose(JoinStyle.Blend);
        Assert.Single(_rig.Sets.Joins);
    }

    [Fact]
    public void Edits_made_while_one_is_being_saved_go_out_as_one_with_the_new_revision()
    {
        var panel = Open(_songs.Ready());

        panel.Shorten();
        panel.Shorten();
        panel.Choose(JoinStyle.Cut);
        Assert.Single(_rig.Sets.Joins);

        _rig.Sets.SaveJoins();
        Assert.Equal(4, panel.Window.LengthBars);   // the older answer does not pull it back
        Assert.Equal(2, _rig.Sets.Joins.Count);
        Assert.Equal((2, 4, JoinStyle.Cut), (_rig.Sets.Joins[1].Revision, LastDraft.LengthBars, LastDraft.Style));

        _rig.Sets.SaveJoins();
        Assert.Equal(2, _rig.Sets.Joins.Count);
        Assert.Equal(4, _rig.Vm.Rows[0].Join!.Join.LengthBars);
    }

    [Fact]
    public void An_edit_waiting_for_an_answer_goes_out_even_when_the_join_was_closed()
    {
        var panel = Open(_songs.Ready());
        panel.Shorten();
        panel.Shorten();
        _rig.Vm.ToggleJoin(_rig.Vm.Rows[0].Join!);

        _rig.Sets.SaveJoins();

        Assert.Equal(4, LastDraft.LengthBars);
    }

    [Fact]
    public void A_refused_edit_goes_back_to_what_is_saved_and_says_why()
    {
        var panel = Open(_songs.Ready());
        panel.Shorten();

        _rig.Sets.AnswerJoins(SetListWriteResult.Invalid, "too short");

        Assert.Equal(16, panel.Window.LengthBars);
        Assert.Contains("too short", Assert.Single(_rig.Notices));
    }

    [Theory]
    [InlineData(125, 126, "−0.8%", false, true)]
    [InlineData(126, 125, "+0.8%", true, false)]
    [InlineData(125, 125, "0.0%", false, false)]
    public void The_tempo_change_is_up_or_down(double from, double to, string text, bool faster, bool slower)
    {
        var panel = Open(_songs.With(ReadyJoin(152, 16), _songs.From with { Bpm = from }, _songs.To with { Bpm = to }));

        Assert.Equal((text, faster, slower), (panel.TempoText, panel.IsFaster, panel.IsSlower));
    }

    [Fact]
    public void A_song_without_analysis_shows_why_and_nothing_can_be_changed()
    {
        var panel = Open(_songs.With(new SetJoin(Guid.Empty, Guid.Empty, JoinState.NeedsAnalysis), to: _songs.To with { State = SongProfileState.NeedsAnalysis }));

        panel.Choose(JoinStyle.Cut);
        panel.BeginDrag(JoinHandle.Start);
        panel.DragTo(3, false);
        panel.CompleteDrag();

        Assert.Empty(_rig.Sets.Joins);
        Assert.False(panel.CanEdit || panel.CanLengthen || panel.ShowFromIcon || panel.Picture.HasWindow);
        Assert.True(panel.ShowToIcon);
        Assert.Equal(SetJoinIcon.Analyse, panel.ToIcon);
    }

    [Fact]
    public void Keys_mix_by_the_apps_own_rule()
    {
        var keys = Enumerable.Range(0, 24).Select(i => (Bus: new KeyRef(i % 12, i < 12), App: new Sholto.App.Analysis.Harmony.Key(i % 12, i < 12))).ToArray();

        foreach (var a in keys)
            foreach (var b in keys)
                Assert.Equal(a.App.Compatibility(b.App) != Sholto.App.Analysis.Harmony.HarmonicMatchResult.Far, a.Bus.MixesWith(b.Bus));
    }

    private SetJoinDraft LastDraft => Assert.Single(_rig.Sets.Joins[^1].Joins);

    private SetJoin ReadyJoin(int from, int to) => new(Guid.Empty, Guid.Empty, JoinState.Ready) { FromBar = from, ToBar = to, LengthBars = 16 };

    private double AxisOf(JoinPanelViewModel panel, double fromBar) => fromBar - panel.Picture.AxisFromBar;

    private JoinPanelViewModel Open(SetListDetail set)
    {
        _rig.Sets.PutSilently(set);
        _rig.Attach();
        _rig.Vm.IsShown = true;
        _rig.Vm.ToggleJoin(_rig.Vm.Rows[0].Join!);
        return _rig.Vm.Rows[0].Join!.Panel!;
    }
}
