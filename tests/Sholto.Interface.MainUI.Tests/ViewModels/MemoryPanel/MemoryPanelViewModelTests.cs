using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Messaging;
using Sholto.Data.Mixer;
using Sholto.Data.Surface;
using Sholto.Interface.MainUI.ViewModels;
using Sholto.Interface.MainUI.ViewModels.MemoryPanel;

namespace Sholto.Interface.MainUI.Tests.ViewModels.MemoryPanel;

/// <summary>The memory panel: its rows (order, bar.beat, loop length, running), and that every row action is
/// exactly one command on the bus for its deck.</summary>
public class MemoryPanelViewModelTests
{
    private const int Deck = 1;

    private readonly DataBus _bus = new(new ThrowingFailureSink());
    private readonly MemoryPanelViewModel _panel;

    public MemoryPanelViewModelTests()
    {
        _panel = new MemoryPanelViewModel(new MemoryCommands(Deck, _bus));
        _panel.SetGrid(0, 2.0); // 120 BPM: a bar is 2 s, a beat 0.5 s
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
    public void Rows_are_one_per_point_sorted_by_start_with_the_counts()
    {
        _panel.SetPoints([Cue(3, 4.0), Loop(1, 10.0, 14.0), Cue(2, 20.0)]);

        Assert.Equal([3, 1, 2], _panel.Rows.Select(r => r.Id));
        Assert.Equal(2, _panel.CueCount);
        Assert.Equal(1, _panel.LoopCount);
        Assert.False(_panel.IsEmpty);
    }

    [Fact]
    public void Position_of_ten_seconds_at_120_bpm_from_a_downbeat_at_zero_is_bar_6_beat_1()
    {
        _panel.SetPoints([Cue(3, 1.9), Cue(4, 3.9999999999), Cue(1, 10.0), Cue(2, 10.5)]);

        Assert.Equal("1.4", _panel.Rows[0].Position);
        Assert.Equal("3.1", _panel.Rows[1].Position);   // float noise just under a beat counts as on it
        Assert.Equal("6.1", _panel.Rows[2].Position);
        Assert.Equal("6.2", _panel.Rows[3].Position);
    }

    [Fact]
    public void Positions_follow_the_first_downbeat_and_a_new_grid()
    {
        _panel.SetPoints([Cue(1, 10.0)]);
        _panel.SetGrid(1.0, 2.0);

        Assert.Equal("5.3", _panel.Rows[0].Position);
    }

    [Fact]
    public void A_track_with_no_grid_shows_minutes_and_seconds_and_no_loop_length()
    {
        _panel.SetGrid(0, 0);
        _panel.SetPoints([Loop(1, 75.0, 79.0)]);

        Assert.Equal("1:15", _panel.Rows[0].Position);
        Assert.Null(_panel.Rows[0].LengthBeats);
        Assert.False(_panel.Rows[0].HasLength);
    }

    [Fact]
    public void A_saved_loop_shows_its_length_in_beats()
    {
        _panel.SetPoints([Loop(1, 10.0, 14.0), Loop(2, 20.0, 21.25), Cue(3, 30.0)]);

        Assert.Equal(8.0, _panel.Rows[0].LengthBeats);
        Assert.Equal("8", _panel.Rows[0].LengthDisplay);
        Assert.Equal("2.5", _panel.Rows[1].LengthDisplay);
        Assert.Null(_panel.Rows[2].LengthBeats);
    }

    [Fact]
    public void The_running_saved_loop_is_marked()
    {
        _panel.SetPoints([Loop(1, 10.0, 14.0), Loop(2, 20.0, 24.0)]);
        _panel.SetRunning(2);

        Assert.False(_panel.Rows[0].IsRunning);
        Assert.True(_panel.Rows[1].IsRunning);

        _panel.SetRunning(null);
        Assert.False(_panel.Rows[1].IsRunning);
    }

    [Fact]
    public void A_point_keeps_its_row_across_updates_and_a_deleted_one_loses_it()
    {
        _panel.SetPoints([Cue(1, 4.0), Cue(2, 8.0)]);
        var row = _panel.Rows[0];

        _panel.SetPoints([Cue(1, 4.0, "Intro")]);

        Assert.Same(row, Assert.Single(_panel.Rows));
        Assert.Equal("Intro", row.Name);
        Assert.Null(_panel.RowFor(2));
    }

    [Fact]
    public void Call_sends_CallMemoryPoint_for_its_deck_and_id()
    {
        var sent = Record<CallMemoryPoint>();
        _panel.SetPoints([Cue(7, 4.0)]);

        _panel.Rows[0].Call();

        var command = Assert.Single(sent.Received);
        Assert.Equal(Deck, command.Deck);
        Assert.Equal(7, command.Id);
        Assert.Equal(InterfaceIds.MainUI, command.Origin.InterfaceId);
    }

    [Fact]
    public void Rename_sends_UpdateMemoryPoint_with_only_the_name_changed()
    {
        var sent = Record<UpdateMemoryPoint>();
        var point = new MemoryPoint(4, 12.0, 16.0, CueColour.Blue, null, true);
        _panel.SetPoints([point]);

        _panel.Rows[0].Rename("Drop");

        var command = Assert.Single(sent.Received);
        Assert.Equal(Deck, command.Deck);
        Assert.Equal(point with { Name = "Drop" }, command.Point);
    }

    [Fact]
    public void Rename_to_blank_clears_the_name_and_the_same_name_sends_nothing()
    {
        var sent = Record<UpdateMemoryPoint>();
        _panel.SetPoints([Cue(1, 4.0, "Drop")]);

        _panel.Rows[0].Rename("Drop");
        _panel.Rows[0].Rename("   ");

        Assert.Null(Assert.Single(sent.Received).Point.Name);
    }

    [Fact]
    public void The_name_box_commits_on_enter_and_keeps_the_old_name_on_cancel()
    {
        var sent = Record<UpdateMemoryPoint>();
        _panel.SetPoints([Cue(1, 4.0, "Old")]);
        var row = _panel.Rows[0];

        _panel.BeginRename(1);
        Assert.True(_panel.IsOpen);
        Assert.True(row.IsRenaming);
        Assert.Equal("Old", row.EditName);
        row.EditName = "Gone";
        row.CancelRename();
        Assert.Empty(sent.Received);

        row.BeginRename();
        row.EditName = "  Hook ";
        row.CommitRename();

        Assert.False(row.IsRenaming);
        Assert.Equal("Hook", Assert.Single(sent.Received).Point.Name);
    }

    [Fact]
    public void ToggleActive_on_a_saved_loop_sends_it_active_and_on_a_memory_cue_sends_nothing()
    {
        var sent = Record<UpdateMemoryPoint>();
        _panel.SetPoints([Cue(1, 4.0), Loop(2, 10.0, 14.0)]);

        _panel.Rows[0].ToggleActive();
        _panel.Rows[1].ToggleActive();

        var command = Assert.Single(sent.Received);
        Assert.Equal(2, command.Point.Id);
        Assert.True(command.Point.IsActiveLoop);
    }

    [Fact]
    public void SetColour_sends_the_new_colour_and_closes_the_swatches()
    {
        var sent = Record<UpdateMemoryPoint>();
        _panel.SetPoints([Cue(1, 4.0)]);
        var row = _panel.Rows[0];

        row.ToggleColourPicker();
        Assert.True(row.IsPickingColour);
        row.SetColour(CueColour.Aqua);

        Assert.False(row.IsPickingColour);
        Assert.Equal(Cue(1, 4.0) with { Colour = CueColour.Aqua }, Assert.Single(sent.Received).Point);
    }

    [Fact]
    public void Delete_sends_DeleteMemoryPoint()
    {
        var sent = Record<DeleteMemoryPoint>();
        _panel.SetPoints([Cue(9, 4.0)]);

        _panel.Rows[0].Delete();

        var command = Assert.Single(sent.Received);
        Assert.Equal(Deck, command.Deck);
        Assert.Equal(9, command.Id);
    }

    [Fact]
    public void A_drag_moves_a_memory_cue_and_both_ends_of_a_saved_loop()
    {
        var sent = Record<UpdateMemoryPoint>();
        _panel.SetPoints([Cue(1, 4.0), Loop(2, 10.0, 14.0)]);

        _panel.Move(1, 5.0, 99.0, snap: true);
        _panel.Move(2, 11.0, 15.0, snap: true);
        _panel.Move(3, 1.0, null, snap: true);   // not in the list: nothing

        Assert.Equal(2, sent.Received.Count);
        Assert.Equal(Cue(1, 5.0), sent.Received[0].Point);
        Assert.Equal(Loop(2, 11.0, 15.0), sent.Received[1].Point);
    }

    [Fact]
    public void A_handle_drag_sends_MoveLoopEdge()
    {
        var sent = Record<MoveLoopEdge>();

        _panel.MoveLoopEdge(LoopEdge.Out, 12.5);

        var command = Assert.Single(sent.Received);
        Assert.Equal((Deck, LoopEdge.Out, 12.5), (command.Deck, command.Edge, command.Sec));
    }

    [Fact]
    public void The_chip_toggles_the_panel_and_close_closes_it()
    {
        var changed = new List<string?>();
        _panel.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _panel.Toggle();
        Assert.True(_panel.IsOpen);
        _panel.Close();

        Assert.False(_panel.IsOpen);
        Assert.Equal(2, changed.Count(n => n == nameof(MemoryPanelViewModel.IsOpen)));
    }
}
