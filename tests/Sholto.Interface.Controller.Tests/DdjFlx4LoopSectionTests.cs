using Sholto.Data;
using Sholto.Interface.Controller.Gestures;
using Sholto.Interface.Controller.Mappings.DdjFlx4;

namespace Sholto.Interface.Controller.Tests;

/// <summary>The DDJ-FLX4's loop section: IN (0x10), OUT (0x11), Shift + IN (0x4C), Shift + OUT (0x4E),
/// Shift + 4 BEAT/EXIT (0x50), CUE/LOOP CALL ◀ ▶ (0x51 / 0x53) and their Shift chords DELETE (0x3E) and
/// MEMORY (0x3D), on each deck's own channel (1 = deck 1, 2 = deck 2), through mapping, recognizer and
/// translator.</summary>
public class DdjFlx4LoopSectionTests
{
    private static readonly DateTime T0 = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly DdjFlx4Mapping _mapping = new();
    private readonly GestureRecognizer _recognizer = new(phraseTransitions: true);
    private readonly RecordingCommandSender _sender = new();

    private ControllerEvent? Down(int channel, int key) => _mapping.Translate(new NoteEvent(channel, key, 127, IsDown: true));

    private object Send(int channel, int key)
    {
        _sender.Sent.Clear();
        var evt = Down(channel, key);
        Assert.NotNull(evt);
        var gesture = _recognizer.Recognize(evt!, T0);
        Assert.NotNull(gesture);
        new GestureCommandTranslator(_sender, _recognizer, new RecordingLogFactory().Create("Controller")).Translate(gesture!.Value);
        return Assert.Single(_sender.Sent);
    }

    [Fact]
    public void Note0x10OnDeck2Channel_IsLoopInDeck1() =>
        Assert.Equal(new ControllerEvent.LoopIn(1), Down(2, 0x10));

    [Fact]
    public void Note0x11OnDeck1Channel_IsLoopOutDeck0() =>
        Assert.Equal(new ControllerEvent.LoopOut(0), Down(1, 0x11));

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    public void Each_loop_section_note_maps_to_its_event(int channel, int deck)
    {
        Assert.Equal(new ControllerEvent.LoopIn(deck), Down(channel, 0x10));
        Assert.Equal(new ControllerEvent.LoopOut(deck), Down(channel, 0x11));
        Assert.Equal(new ControllerEvent.LoopAdjust(deck, LoopEdge.In), Down(channel, 0x4C));
        Assert.Equal(new ControllerEvent.LoopAdjust(deck, LoopEdge.Out), Down(channel, 0x4E));
        Assert.Equal(new ControllerEvent.Reloop(deck), Down(channel, 0x50));
        Assert.Equal(new ControllerEvent.CueLoopCall(deck, CallDirection.Previous), Down(channel, 0x51));
        Assert.Equal(new ControllerEvent.CueLoopCall(deck, CallDirection.Next), Down(channel, 0x53));
        Assert.Equal(new ControllerEvent.MemoryDelete(deck), Down(channel, 0x3E));
        Assert.Equal(new ControllerEvent.MemorySave(deck), Down(channel, 0x3D));
        Assert.Equal(new ControllerEvent.BeatLoopToggle(deck, 4), Down(channel, 0x4D));
    }

    [Fact]
    public void Note0x51IsCueLoopCallPrevious() =>
        Assert.Equal(new ControllerEvent.CueLoopCall(0, CallDirection.Previous), Down(1, 0x51));

    [Fact]
    public void Releases_of_the_loop_section_send_nothing()
    {
        foreach (var key in new[] { 0x10, 0x11, 0x4C, 0x4E, 0x50, 0x51, 0x53, 0x3D, 0x3E })
            Assert.Null(_mapping.Translate(new NoteEvent(1, key, 0, IsDown: false)));
    }

    [Fact]
    public void In_sends_PressLoopIn_from_the_in_button()
    {
        var cmd = Assert.IsType<PressLoopIn>(Send(2, 0x10));
        Assert.Equal(1, cmd.Deck);
        Assert.Equal(("deck.loop.in", "loop.in"), (cmd.Origin.ControlId, cmd.Origin.GestureName));
    }

    [Fact]
    public void Out_sends_PressLoopOut_from_the_out_button()
    {
        var cmd = Assert.IsType<PressLoopOut>(Send(1, 0x11));
        Assert.Equal(0, cmd.Deck);
        Assert.Equal(("deck.loop.out", "loop.out"), (cmd.Origin.ControlId, cmd.Origin.GestureName));
    }

    [Fact]
    public void Shift_in_and_out_toggle_adjust_of_their_edge()
    {
        var inAdjust = Assert.IsType<ToggleLoopAdjust>(Send(1, 0x4C));
        Assert.Equal((0, LoopEdge.In, "deck.loop.in", "loop.in.shift"),
            (inAdjust.Deck, inAdjust.Edge, inAdjust.Origin.ControlId, inAdjust.Origin.GestureName));
        var outAdjust = Assert.IsType<ToggleLoopAdjust>(Send(2, 0x4E));
        Assert.Equal((1, LoopEdge.Out, "deck.loop.out", "loop.out.shift"),
            (outAdjust.Deck, outAdjust.Edge, outAdjust.Origin.ControlId, outAdjust.Origin.GestureName));
    }

    [Fact]
    public void Shift_4_beat_is_reloop_on_the_4_beat_button()
    {
        var cmd = Assert.IsType<Reloop>(Send(2, 0x50));
        Assert.Equal((1, "deck.beatloop.toggle", "beatloop.shift"), (cmd.Deck, cmd.Origin.ControlId, cmd.Origin.GestureName));
    }

    [Fact]
    public void Cue_loop_call_arrows_send_press_cue_loop_call()
    {
        var prev = Assert.IsType<PressCueLoopCall>(Send(1, 0x51));
        Assert.Equal((CallDirection.Previous, "deck.beatloop.halve", "cueloopcall.prev"),
            (prev.Direction, prev.Origin.ControlId, prev.Origin.GestureName));
        var next = Assert.IsType<PressCueLoopCall>(Send(1, 0x53));
        Assert.Equal((CallDirection.Next, "deck.beatloop.double", "cueloopcall.next"),
            (next.Direction, next.Origin.ControlId, next.Origin.GestureName));
    }

    [Fact]
    public void Shift_left_arrow_deletes_and_shift_right_arrow_saves_a_memory()
    {
        var delete = Assert.IsType<DeleteCalledMemory>(Send(2, 0x3E));
        Assert.Equal((1, "deck.beatloop.halve", "cueloopcall.prev.shift"),
            (delete.Deck, delete.Origin.ControlId, delete.Origin.GestureName));
        var save = Assert.IsType<AddMarker>(Send(2, 0x3D));
        Assert.Equal((1, "deck.beatloop.double", "cueloopcall.next.shift"),
            (save.Deck, save.Origin.ControlId, save.Origin.GestureName));
    }

    [Fact]
    public void The_recognizer_names_each_loop_section_event()
    {
        string Id(ControllerEvent e) => _recognizer.Recognize(e, T0)!.Value.Id;
        Assert.Equal("loop.in", Id(new ControllerEvent.LoopIn(0)));
        Assert.Equal("loop.out", Id(new ControllerEvent.LoopOut(1)));
        Assert.Equal("loop.in.shift", Id(new ControllerEvent.LoopAdjust(0, LoopEdge.In)));
        Assert.Equal("loop.out.shift", Id(new ControllerEvent.LoopAdjust(0, LoopEdge.Out)));
        Assert.Equal("beatloop.shift", Id(new ControllerEvent.Reloop(0)));
        Assert.Equal("cueloopcall.prev", Id(new ControllerEvent.CueLoopCall(0, CallDirection.Previous)));
        Assert.Equal("cueloopcall.next", Id(new ControllerEvent.CueLoopCall(0, CallDirection.Next)));
        Assert.Equal("cueloopcall.prev.shift", Id(new ControllerEvent.MemoryDelete(0)));
        Assert.Equal("cueloopcall.next.shift", Id(new ControllerEvent.MemorySave(0)));
    }

    [Fact]
    public void Loop_section_options_default_to_mixxx_values()
    {
        var o = new DdjFlx4Options();
        Assert.Equal((0x10, 0x11, 0x4C, 0x4E, 0x50, 0x3E, 0x3D),
            (o.LoopInNote, o.LoopOutNote, o.LoopInAdjustNote, o.LoopOutAdjustNote, o.ReloopNote, o.MemoryDeleteNote, o.MemorySaveNote));
        Assert.Equal((0x4D, 0x51, 0x53), (o.BeatLoopToggleNote, o.BeatLoopHalveNote, o.BeatLoopDoubleNote));
    }
}
