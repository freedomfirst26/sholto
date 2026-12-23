using Avalonia.Input;
using Sholto.Data.SetLists;
using Sholto.Data.Tracklist;

namespace Sholto.Interface.MainUI.Tests.SetLists;

/// <summary>What the set view shows as sets are saved, and what each of the DJ's edits sends.</summary>
[Collection(AvaloniaXamlCollection.Name)]
public class SetListViewModelTests
{
    private readonly SetListRig _rig = new();

    // ---- What Claude saves shows up -------------------------------------------------------------

    [Fact]
    public void The_first_set_ever_saved_opens_by_itself_when_the_track_list_is_empty()
    {
        _rig.Attach();
        Assert.True(_rig.Vm.HasNoSets);

        _rig.Sets.Put(_rig.Demo.With("Harbour Friday", JoinState.Ready));

        Assert.True(_rig.Vm.IsShown);
        Assert.False(_rig.Vm.HasNoSets);
        Assert.Equal("Harbour Friday", _rig.Vm.Name);
        Assert.Equal(["Song 1", "Song 2"], _rig.Titles);
    }

    [Fact]
    public void The_first_set_leaves_a_track_list_in_use_alone_and_waits_behind_the_switch()
    {
        _rig.Attach();
        _rig.Bus.Publish(new TrackListChanged([], 3));

        _rig.Sets.Put(_rig.Demo.With("Harbour Friday", JoinState.Ready));
        Assert.False(_rig.Vm.IsShown);

        _rig.Vm.IsShown = true;
        Assert.Equal("Harbour Friday", _rig.Vm.Name);
    }

    [Fact]
    public void A_later_set_joins_the_menu_and_does_not_take_the_screen_from_the_open_one()
    {
        _rig.Open(3);

        _rig.Sets.Put(_rig.Demo.With("Warm Up", JoinState.Unplanned));

        Assert.Equal("Harbour Friday", _rig.Vm.Name);
        Assert.Equal(["Warm Up", "Harbour Friday"], _rig.Vm.Picker.Sets.Select(set => set.Name));
        Assert.Equal("Harbour Friday", Assert.Single(_rig.Vm.Picker.Sets, set => set.IsCurrent).Name);
    }

    [Fact]
    public void A_second_set_does_not_switch_an_empty_track_list_away()
    {
        _rig.Open(2);
        _rig.Vm.IsShown = false;

        _rig.Sets.Put(_rig.Demo.With("Warm Up", JoinState.Ready));

        Assert.False(_rig.Vm.IsShown);
        _rig.Vm.IsShown = true;
        Assert.Equal("Warm Up", _rig.Vm.Name);
    }

    [Fact]
    public void The_open_set_redraws_when_it_is_saved_again_and_keeps_its_rows_and_highlight()
    {
        var set = _rig.Open(3);
        _rig.Vm.SelectedIndex = 2;
        var last = _rig.Vm.Rows[2];

        _rig.Sets.Put(set with { Revision = 2, Name = "Harbour Saturday", Songs = [set.Songs[2], set.Songs[0]] });

        Assert.Equal("Harbour Saturday", _rig.Vm.Name);
        Assert.Equal(["Song 3", "Song 1"], _rig.Titles);
        Assert.Same(last, _rig.Vm.Rows[0]);
        Assert.Equal(0, _rig.Vm.SelectedIndex);
        Assert.Equal(1, last.Number);
    }

    [Fact]
    public void Deleting_the_open_set_shows_the_next_and_deleting_the_last_shows_the_empty_view()
    {
        var friday = _rig.Open(2);
        var warmUp = _rig.Demo.With("Warm Up", JoinState.Ready);
        _rig.Sets.Put(warmUp);

        _rig.Sets.Delete(friday);
        Assert.Equal("Warm Up", _rig.Vm.Name);

        _rig.Sets.Delete(warmUp);
        Assert.True(_rig.Vm.HasNoSets);
        Assert.Empty(_rig.Vm.Rows);
    }

    [Fact]
    public void Picking_a_set_opens_it_and_closes_the_menu()
    {
        _rig.Open(2);
        _rig.Sets.Put(_rig.Demo.With("Warm Up", JoinState.Unplanned, JoinState.Unplanned));
        _rig.Vm.Picker.IsOpen = true;

        _rig.Vm.Picker.Choose(_rig.Vm.Picker.Sets.Single(set => set.Name == "Warm Up").Id);

        Assert.False(_rig.Vm.Picker.IsOpen);
        Assert.Equal("Warm Up", _rig.Vm.Name);
        Assert.Equal(3, _rig.Vm.Rows.Count);
        Assert.True(_rig.Vm.Picker.Sets.Single(set => set.IsCurrent).IsUnplanned);
    }

    // ---- Edits ----------------------------------------------------------------------------------

    [Theory]
    [InlineData(0, 3, new[] { 1, 2, 0, 3 })]   // the gap below the third row
    [InlineData(0, 4, new[] { 1, 2, 3, 0 })]   // below the last
    [InlineData(3, 0, new[] { 3, 0, 1, 2 })]   // above the first
    [InlineData(2, 1, new[] { 0, 2, 1, 3 })]
    public void Dragging_sends_the_whole_new_order_once_with_the_revision_shown(int from, int gap, int[] order)
    {
        var set = _rig.Open(4);

        _rig.Vm.BeginDrag(_rig.Vm.Rows[from]);
        _rig.Vm.UpdateDrag(gap);
        _rig.Vm.CompleteDrag();

        var save = Assert.Single(_rig.Sets.Saves);
        Assert.Equal((set.Id, 1), (save.SetListId, save.Revision));
        Assert.Null(save.Name);
        Assert.Equal(order.Select(i => new SetSongDraft(set.Songs[i].Song.TrackId, set.Songs[i].EntryId)), save.Songs);
        Assert.False(_rig.Vm.IsDragging);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void Dropping_a_song_where_it_was_sends_nothing(int gap)
    {
        _rig.Open(3);

        _rig.Vm.BeginDrag(_rig.Vm.Rows[1]);
        _rig.Vm.UpdateDrag(gap);
        _rig.Vm.CompleteDrag();

        Assert.Empty(_rig.Sets.Saves);
    }

    [Fact]
    public void Delete_removes_the_highlighted_song_and_highlights_the_one_after_it()
    {
        _rig.Open(3);
        _rig.Sets.AnswersAtOnce = true;
        _rig.Vm.SelectedIndex = 1;

        Assert.True(_rig.Vm.HandleKey(Key.Delete, KeyModifiers.None));

        Assert.Equal(["Song 1", "Song 3"], _rig.Titles);
        Assert.Equal(1, _rig.Vm.SelectedIndex);
        Assert.Equal(2, _rig.Vm.Chips!.Songs);

        _rig.Vm.HandleKey(Key.Delete, KeyModifiers.None);
        Assert.Equal([1, 2], _rig.Sets.Saves.Select(save => save.Revision));
        Assert.Equal(["Song 1"], _rig.Titles);
        Assert.Equal(0, _rig.Vm.SelectedIndex);
    }

    [Fact]
    public void A_second_edit_waits_for_the_first_ones_answer()
    {
        var set = _rig.Open(3);
        _rig.Vm.SelectedIndex = 0;

        _rig.Vm.RemoveSelected();
        _rig.Vm.RemoveSelected();
        Assert.Single(_rig.Sets.Saves);

        _rig.Sets.Answer(SetListWriteResult.Failed, "the disk is full", set);
        _rig.Vm.RemoveSelected();
        Assert.Equal(2, _rig.Sets.Saves.Count);
    }

    [Fact]
    public void A_stale_edit_shows_the_newer_set_and_says_so()
    {
        var set = _rig.Open(3);
        _rig.Vm.SelectedIndex = 0;
        _rig.Vm.RemoveSelected();
        _rig.Sets.PutSilently(set with { Revision = 5, Name = "Newer" });

        _rig.Sets.Answer(SetListWriteResult.Stale, "the set has changed");

        Assert.Equal("Newer", _rig.Vm.Name);
        Assert.Equal(3, _rig.Vm.Rows.Count);
        Assert.Single(_rig.Notices);
        _rig.Vm.RemoveSelected();
        Assert.Equal(5, _rig.Sets.Saves[^1].Revision);
    }

    [Fact]
    public void A_refused_edit_says_why_and_changes_nothing()
    {
        _rig.Open(2);
        _rig.Vm.SelectedIndex = 0;
        _rig.Vm.RemoveSelected();

        _rig.Sets.Answer(SetListWriteResult.Failed, "the disk is full");

        Assert.Contains("the disk is full", Assert.Single(_rig.Notices));
        Assert.Equal(["Song 1", "Song 2"], _rig.Titles);
    }

    [Fact]
    public void Another_interfaces_answer_is_not_ours()
    {
        _rig.Open(2);
        _rig.Vm.SelectedIndex = 0;
        _rig.Vm.RemoveSelected();

        _rig.Bus.Publish(new SetListWriteFinished(Guid.NewGuid(), SetListWriteResult.Stale, "the set has changed", null));

        Assert.Empty(_rig.Notices);
        _rig.Vm.RemoveSelected();
        Assert.Single(_rig.Sets.Saves);
    }

    // ---- Rows, joins and keys --------------------------------------------------------------------

    [Fact]
    public void A_row_shows_the_tempo_a_deck_would_play_and_the_step_from_the_song_before()
    {
        var set = _rig.Demo.With("Set", JoinState.Ready, JoinState.Ready);
        var songs = set.Songs.ToArray();
        songs[1] = songs[1] with { Song = songs[1].Song with { Bpm = 60.25, BpmMultiplier = 2 } };
        songs[2] = songs[2] with { Song = songs[2].Song with { Bpm = 112.5 } };
        _rig.Sets.PutSilently(set with { Songs = songs });
        _rig.Attach();
        _rig.Vm.IsShown = true;

        Assert.Equal(["120.0", "120.5", "112.5"], _rig.Vm.Rows.Select(row => row.BpmText));
        Assert.Equal(["", "+0.5", "−8.0"], _rig.Vm.Rows.Select(row => row.BpmStepText));
        Assert.Equal([false, false, true], _rig.Vm.Rows.Select(row => row.IsSlower));
        Assert.Equal("5:42", _rig.Vm.Rows[0].TimeText);
        Assert.Equal("8A", _rig.Vm.Rows[0].KeyText);
        Assert.Null(_rig.Vm.Rows[2].Join);
    }

    [Fact]
    public void One_join_is_open_at_a_time_and_it_stays_open_through_a_save()
    {
        var set = _rig.Open(3);
        var (first, second) = (_rig.Vm.Rows[0].Join!, _rig.Vm.Rows[1].Join!);

        _rig.Vm.ToggleJoin(first);
        _rig.Vm.ToggleJoin(second);
        Assert.Equal((false, true), (first.IsOpen, second.IsOpen));

        _rig.Sets.Put(set with { Revision = 2 });
        Assert.Same(second, _rig.Vm.Rows[1].Join);
        Assert.True(second.IsOpen);

        _rig.Vm.ToggleJoin(second);
        Assert.False(second.IsOpen);
    }

    [Fact]
    public void Escape_closes_the_menu_then_the_open_join_then_is_left_to_others()
    {
        _rig.Open(2);
        _rig.Vm.ToggleJoin(_rig.Vm.Rows[0].Join!);
        _rig.Vm.Picker.IsOpen = true;

        Assert.True(_rig.Vm.HandleKey(Key.Escape, KeyModifiers.None));
        Assert.True(_rig.Vm.Rows[0].Join!.IsOpen);
        Assert.True(_rig.Vm.HandleKey(Key.Escape, KeyModifiers.None));
        Assert.False(_rig.Vm.Rows[0].Join!.IsOpen);
        Assert.False(_rig.Vm.HandleKey(Key.Escape, KeyModifiers.None));
    }

    [Fact]
    public void A_song_analysed_meanwhile_updates_its_set()
    {
        var set = _rig.Open(2);
        _rig.Sets.PutSilently(set with { PlayedSeconds = 60 });

        _rig.Bus.Publish(new Sholto.Data.Library.TrackSummaryChanged(
            new("/music/song1.mp3", "Song 1", "Artist", TimeSpan.FromMinutes(5)) { TrackId = set.Songs[0].Song.TrackId }));

        Assert.Equal("1:00", _rig.Vm.Chips!.Time);
    }
}
