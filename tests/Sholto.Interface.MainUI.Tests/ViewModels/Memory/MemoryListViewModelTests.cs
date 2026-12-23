using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.CuePane;
using Sholto.Interface.MainUI.ViewModels.Memory;

namespace Sholto.Interface.MainUI.Tests.ViewModels.Memory;

/// <summary>The deck's memory list: its rows (order, bar.beat, loop length, running), and that every row action is
/// exactly one command on the bus for its deck.</summary>
public class MemoryListViewModelTests
{
    private const int Deck = 1;

    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly MemoryListViewModel _list;

    public MemoryListViewModelTests()
    {
        _list = new MemoryListViewModel(new MemoryCommands(Deck, _bus), new BarBeatFormatter());
        _list.SetGrid(0, 2.0); // 120 BPM: a bar is 2 s, a beat 0.5 s
    }

    private F9RecordingCommandHandler<T> Record<T>() where T : struct, ICommand
    {
        var handler = new F9RecordingCommandHandler<T>();
        _bus.Register<T>(handler);
        return handler;
    }

    private MemoryPoint Cue(int id, double sec, string? name = null) => new(id, sec, null, CueColour.Red, name, false);

    private MemoryPoint Loop(int id, double start, double end, bool active = false) => new(id, start, end, CueColour.Orange, null, active);

    [Fact]
    public void Rows_are_one_per_point_sorted_by_start_with_the_count()
    {
        _list.SetPoints([Cue(3, 4.0), Loop(1, 10.0, 14.0), Cue(2, 20.0)]);

        Assert.Equal([3, 1, 2], _list.Rows.Select(r => r.Id));
        Assert.Equal(3, _list.Count);
        Assert.False(_list.IsEmpty);
    }

    [Fact]
    public void Position_of_ten_seconds_at_120_bpm_from_a_downbeat_at_zero_is_bar_6_beat_1()
    {
        _list.SetPoints([Cue(3, 1.9), Cue(4, 3.9999999999), Cue(1, 10.0), Cue(2, 10.5)]);

        Assert.Equal("1.4", _list.Rows[0].Position);
        Assert.Equal("3.1", _list.Rows[1].Position);   // float noise just under a beat counts as on it
        Assert.Equal("6.1", _list.Rows[2].Position);
        Assert.Equal("6.2", _list.Rows[3].Position);
    }

    [Fact]
    public void Positions_follow_the_first_downbeat_and_a_new_grid()
    {
        _list.SetPoints([Cue(1, 10.0)]);
        _list.SetGrid(1.0, 2.0);

        Assert.Equal("5.3", _list.Rows[0].Position);
    }

    [Fact]
    public void A_track_with_no_grid_shows_minutes_and_seconds_and_no_loop_length()
    {
        _list.SetGrid(0, 0);
        _list.SetPoints([Loop(1, 75.0, 79.0)]);

        Assert.Equal("1:15", _list.Rows[0].Position);
        Assert.Null(_list.Rows[0].LengthBeats);
        Assert.False(_list.Rows[0].HasLength);
    }

    [Fact]
    public void A_saved_loop_shows_its_length_in_beats()
    {
        _list.SetPoints([Loop(1, 10.0, 14.0), Loop(2, 20.0, 21.25), Cue(3, 30.0)]);

        Assert.Equal(8.0, _list.Rows[0].LengthBeats);
        Assert.Equal("8", _list.Rows[0].LengthDisplay);
        Assert.Equal("2.5", _list.Rows[1].LengthDisplay);
        Assert.Null(_list.Rows[2].LengthBeats);
    }

    [Fact]
    public void The_running_saved_loop_is_marked()
    {
        _list.SetPoints([Loop(1, 10.0, 14.0), Loop(2, 20.0, 24.0)]);
        _list.SetRunning(2);

        Assert.False(_list.Rows[0].IsRunning);
        Assert.True(_list.Rows[1].IsRunning);

        _list.SetRunning(null);
        Assert.False(_list.Rows[1].IsRunning);
    }

    [Fact]
    public void A_point_keeps_its_row_across_updates_and_a_deleted_one_loses_it()
    {
        _list.SetPoints([Cue(1, 4.0), Cue(2, 8.0)]);
        var row = _list.Rows[0];

        _list.SetPoints([Cue(1, 4.0, "Intro")]);

        Assert.Same(row, Assert.Single(_list.Rows));
        Assert.Equal("Intro", row.Name);
        Assert.Null(_list.RowFor(2));
    }

    [Fact]
    public void Call_sends_CallMemoryPoint_for_its_deck_and_id()
    {
        var sent = Record<CallMemoryPoint>();
        _list.SetPoints([Cue(7, 4.0)]);

        _list.Rows[0].Call();

        var command = Assert.Single(sent.Received);
        Assert.Equal(Deck, command.Deck);
        Assert.Equal(7, command.Id);
        Assert.Equal(InterfaceIds.MainUI, command.Origin.InterfaceId);
    }

    [Fact]
    public void Typing_a_name_sends_UpdateMemoryPoint_with_only_the_name_changed()
    {
        var sent = Record<UpdateMemoryPoint>();
        var point = new MemoryPoint(4, 12.0, 16.0, CueColour.Blue, null, true);
        _list.SetPoints([point]);

        _list.Rows[0].BeginEdit();
        Assert.Empty(sent.Received);   // opening the popover changes nothing
        _list.Rows[0].EditName = "  Drop ";

        var command = Assert.Single(sent.Received);
        Assert.Equal(Deck, command.Deck);
        Assert.Equal(point with { Name = "Drop" }, command.Point);
    }

    [Fact]
    public void Clearing_the_name_sends_no_name_and_closing_sends_nothing()
    {
        var sent = Record<UpdateMemoryPoint>();
        _list.SetPoints([Cue(1, 4.0, "Drop")]);
        var row = _list.Rows[0];

        row.BeginEdit();
        Assert.Equal("Drop", row.EditName);
        row.ClearName();
        row.Save();

        Assert.False(row.IsEditing);
        Assert.Null(Assert.Single(sent.Received).Point.Name);
    }

    [Fact]
    public void Memory_names_may_be_64_long()
    {
        _list.SetPoints([Cue(1, 4.0)]);
        Assert.Equal(64, _list.Rows[0].MaxNameLength);
    }

    [Fact]
    public void A_row_being_edited_keeps_its_place_when_another_point_comes_and_closes_when_deleted()
    {
        _list.SetPoints([Cue(1, 4.0), Cue(2, 8.0)]);
        var row = _list.Rows[1];
        row.BeginEdit();
        var moves = new List<System.Collections.Specialized.NotifyCollectionChangedEventArgs>();
        _list.Rows.CollectionChanged += (_, e) => moves.Add(e);

        _list.SetPoints([Cue(1, 4.0), Cue(3, 6.0), Cue(2, 8.0)]);
        Assert.Equal([1, 3, 2], _list.Rows.Select(r => r.Id));
        Assert.Equal(System.Collections.Specialized.NotifyCollectionChangedAction.Add, Assert.Single(moves).Action);
        Assert.True(row.IsEditing);

        _list.SetPoints([Cue(3, 9.0), Cue(1, 10.0)]);
        Assert.Equal([3, 1], _list.Rows.Select(r => r.Id));
        Assert.False(row.IsEditing);
    }

    [Fact]
    public void ToggleActive_on_a_saved_loop_sends_it_active_and_on_a_memory_cue_sends_nothing()
    {
        var sent = Record<UpdateMemoryPoint>();
        _list.SetPoints([Cue(1, 4.0), Loop(2, 10.0, 14.0)]);

        _list.Rows[0].ToggleActive();
        _list.Rows[1].ToggleActive();

        var command = Assert.Single(sent.Received);
        Assert.Equal(2, command.Point.Id);
        Assert.True(command.Point.IsActiveLoop);
    }

    [Fact]
    public void Picking_a_colour_sends_it_from_the_popover_and_from_the_waveforms_menu()
    {
        var sent = Record<UpdateMemoryPoint>();
        _list.SetPoints([Cue(1, 4.0, "Drop")]);
        var row = _list.Rows[0];

        row.BeginEdit();
        row.PickColour(CueColour.Aqua);
        row.SetColour(CueColour.Pink);
        row.SetColour(CueColour.Red);   // its own colour: nothing

        Assert.Equal([CueColour.Aqua, CueColour.Pink], sent.Received.Select(c => c.Point.Colour));
        Assert.All(sent.Received, c => Assert.Equal("Drop", c.Point.Name));
    }

    [Fact]
    public void Delete_sends_DeleteMemoryPoint()
    {
        var sent = Record<DeleteMemoryPoint>();
        _list.SetPoints([Cue(9, 4.0)]);

        _list.Rows[0].Delete();

        var command = Assert.Single(sent.Received);
        Assert.Equal(Deck, command.Deck);
        Assert.Equal(9, command.Id);
    }

    [Fact]
    public void A_drag_moves_a_memory_cue_and_both_ends_of_a_saved_loop()
    {
        var sent = Record<UpdateMemoryPoint>();
        _list.SetPoints([Cue(1, 4.0), Loop(2, 10.0, 14.0)]);

        _list.Move(1, 5.0, 99.0, snap: true);
        _list.Move(2, 11.0, 15.0, snap: true);
        _list.Move(3, 1.0, null, snap: true);   // not in the list: nothing

        Assert.Equal(2, sent.Received.Count);
        Assert.Equal(Cue(1, 5.0), sent.Received[0].Point);
        Assert.Equal(Loop(2, 11.0, 15.0), sent.Received[1].Point);
    }

    [Fact]
    public void A_handle_drag_sends_MoveLoopEdge()
    {
        var sent = Record<MoveLoopEdge>();

        _list.MoveLoopEdge(LoopEdge.Out, 12.5);

        var command = Assert.Single(sent.Received);
        Assert.Equal((Deck, LoopEdge.Out, 12.5), (command.Deck, command.Edge, command.Sec));
    }
}
