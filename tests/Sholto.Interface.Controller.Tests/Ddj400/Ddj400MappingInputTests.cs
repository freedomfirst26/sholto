using Sholto.Data.Cues;
using Sholto.Data.Loops;
using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.Ddj400;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests.Ddj400;

/// <summary>Every DDJ-400 message Sholto acts on, as the maker's published list numbers it, and that every other one is
/// ignored. No test here says that a real unit sends these: nobody has checked one.</summary>
public class Ddj400MappingInputTests
{
    private const int MixerChannel = 7;
    private const int BeatFxChannel = 5;

    private readonly Ddj400Mapping _mapping = new();

    private ControllerEvent? Down(int channel, int key) => _mapping.Translate(new NoteEvent(channel, key, 127, IsDown: true));
    private ControllerEvent? Up(int channel, int key) => _mapping.Translate(new NoteEvent(channel, key, 0, IsDown: false));
    private ControllerEvent? Cc(int channel, int control, int value) => _mapping.Translate(new CcEvent(channel, control, value));

    // ---- deck buttons -------------------------------------------------------------

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    public void The_transport_buttons_press_on_their_own_deck(int channel, int deck)
    {
        Assert.Equal(new ControllerEvent.PlayPressed(deck), Down(channel, 0x0B));
        Assert.Equal(new ControllerEvent.ShiftPlayPressed(deck), Down(channel, 0x47));
        Assert.Equal(new ControllerEvent.TransportCuePressed(deck, Shifted: false, Pressed: true), Down(channel, 0x0C));
        Assert.Equal(new ControllerEvent.TransportCuePressed(deck, Shifted: true), Down(channel, 0x48));
        Assert.Equal(new ControllerEvent.CueToggle(deck), Down(channel, 0x54));
        Assert.Equal(new ControllerEvent.CycleTempoRange(deck), Down(channel, 0x60));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    public void Beat_sync_syncs_once_and_its_long_press_does_nothing(int channel, int deck)
    {
        Assert.Equal(new ControllerEvent.BeatSyncPressed(deck), Down(channel, 0x58));
        Assert.Null(Up(channel, 0x58));

        Assert.Null(Down(channel, 0x5C));
        Assert.Null(Up(channel, 0x5C));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    public void Shift_the_platter_touch_and_cue_report_both_edges(int channel, int deck)
    {
        Assert.Equal(new ControllerEvent.DeckShift(deck, true), Down(channel, 0x3F));
        Assert.Equal(new ControllerEvent.DeckShift(deck, false), Up(channel, 0x3F));
        Assert.Equal(new ControllerEvent.JogTouch(deck, true), Down(channel, 0x36));
        Assert.Equal(new ControllerEvent.JogTouch(deck, false), Up(channel, 0x36));
        Assert.Equal(new ControllerEvent.JogTouch(deck, true), Down(channel, 0x67));
        Assert.Equal(new ControllerEvent.JogTouch(deck, false), Up(channel, 0x67));
        Assert.Equal(new ControllerEvent.TransportCuePressed(deck, Shifted: false, Pressed: false), Up(channel, 0x0C));
        Assert.Equal(new ControllerEvent.TransportCuePressed(deck, Shifted: true, Pressed: false), Up(channel, 0x48));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    public void The_loop_section(int channel, int deck)
    {
        Assert.Equal(new ControllerEvent.LoopIn(deck), Down(channel, 0x10));
        Assert.Equal(new ControllerEvent.BeatLoopToggle(deck, Bars: 4), Down(channel, 0x14));
        Assert.Equal(new ControllerEvent.LoopOut(deck), Down(channel, 0x11));
        Assert.Equal(new ControllerEvent.LoopAdjust(deck, LoopEdge.In), Down(channel, 0x4C));
        Assert.Equal(new ControllerEvent.LoopAdjust(deck, LoopEdge.Out), Down(channel, 0x4E));
        Assert.Equal(new ControllerEvent.Reloop(deck, ExitsRunningLoop: true), Down(channel, 0x4D));
        Assert.Equal(new ControllerEvent.Reloop(deck), Down(channel, 0x50));
        Assert.Equal(new ControllerEvent.CueLoopCall(deck, CallDirection.Previous), Down(channel, 0x51));
        Assert.Equal(new ControllerEvent.CueLoopCall(deck, CallDirection.Next), Down(channel, 0x53));
        Assert.Equal(new ControllerEvent.MemoryDelete(deck), Down(channel, 0x3E));
        Assert.Equal(new ControllerEvent.MemorySave(deck), Down(channel, 0x3D));
    }

    [Theory]
    [InlineData(0x1B, PadPage.HotCue)]
    [InlineData(0x6D, PadPage.BeatLoop)]
    [InlineData(0x20, PadPage.BeatJump)]
    [InlineData(0x22, PadPage.Sampler)]
    [InlineData(0x69, PadPage.Keyboard)]
    [InlineData(0x1E, PadPage.PadFx1)]
    [InlineData(0x6B, PadPage.PadFx2)]
    [InlineData(0x6F, PadPage.KeyShift)]
    public void The_pad_mode_buttons_select_their_page_on_press(int note, PadPage page)
    {
        Assert.Equal(new ControllerEvent.PadPageSelected(0, page), Down(1, note));
        Assert.Equal(new ControllerEvent.PadPageSelected(1, page), Down(2, note));
        Assert.Null(Up(1, note));
    }

    // ---- pads ---------------------------------------------------------------------

    [Theory]
    [InlineData(8, 9, 0)]
    [InlineData(10, 11, 1)]
    public void Hot_cue_pads_report_both_edges_also_with_shift(int channel, int shiftChannel, int deck)
    {
        for (var pad = 0; pad < 8; pad++)
        {
            Assert.Equal(new ControllerEvent.HotCuePad(deck, pad, Shifted: false, Pressed: true), Down(channel, pad));
            Assert.Equal(new ControllerEvent.HotCuePad(deck, pad, Shifted: false, Pressed: false), Up(channel, pad));
            Assert.Equal(new ControllerEvent.HotCuePad(deck, pad, Shifted: true, Pressed: true), Down(shiftChannel, pad));
            Assert.Equal(new ControllerEvent.HotCuePad(deck, pad, Shifted: true, Pressed: false), Up(shiftChannel, pad));
        }
    }

    [Theory]
    [InlineData(8, 9, 0)]
    [InlineData(10, 11, 1)]
    public void Pad_fx1_pads_hold_their_effect_and_let_go_even_with_shift(int channel, int shiftChannel, int deck)
    {
        ControllerEvent[] held =
        [
            new ControllerEvent.EchoHold(deck, true), new ControllerEvent.CrushHold(deck, true), new ControllerEvent.RollHold(deck, true),
            new ControllerEvent.TransHold(deck, true), new ControllerEvent.ReverbHold(deck, true), new ControllerEvent.FlangerHold(deck, true),
            new ControllerEvent.FilterHold(deck, true),
        ];
        ControllerEvent[] released =
        [
            new ControllerEvent.EchoHold(deck, false), new ControllerEvent.CrushHold(deck, false), new ControllerEvent.RollHold(deck, false),
            new ControllerEvent.TransHold(deck, false), new ControllerEvent.ReverbHold(deck, false), new ControllerEvent.FlangerHold(deck, false),
            new ControllerEvent.FilterHold(deck, false),
        ];
        for (var pad = 0; pad < held.Length; pad++)
        {
            Assert.Equal(held[pad], Down(channel, 0x10 + pad));
            Assert.Equal(released[pad], Up(channel, 0x10 + pad));
            Assert.Null(Down(shiftChannel, 0x10 + pad));
            Assert.Equal(released[pad], Up(shiftChannel, 0x10 + pad));
        }
        Assert.Null(Down(channel, 0x17));
    }

    [Theory]
    [InlineData(8, 9, 0)]
    [InlineData(10, 11, 1)]
    public void Beat_jump_and_beat_loop_pads(int channel, int shiftChannel, int deck)
    {
        double[] jumps = [-16, 16, -32, 32, -64, 64, -128, 128];
        double[] loops = [0.25, 0.5, 1, 2, 4, 8, 16, 32];
        for (var pad = 0; pad < 8; pad++)
        {
            Assert.Equal(new ControllerEvent.BeatJumpPad(deck, pad, jumps[pad], Shifted: false), Down(channel, 0x20 + pad));
            Assert.Equal(new ControllerEvent.BeatJumpPad(deck, pad, jumps[pad], Shifted: true), Down(shiftChannel, 0x20 + pad));
            Assert.Equal(new ControllerEvent.BeatLoopPad(deck, pad, loops[pad]), Down(channel, 0x60 + pad));
            Assert.Null(Down(shiftChannel, 0x60 + pad));
            Assert.Null(Up(channel, 0x20 + pad));
        }
    }

    [Theory]
    [InlineData(8, 0)]
    [InlineData(10, 1)]
    public void Sampler_pads_mute_and_solo_stems_and_key_shift_pads_report_their_press(int channel, int deck)
    {
        Assert.Equal(new ControllerEvent.StemToggle(deck, Group: 1), Down(channel, 0x30));
        Assert.Equal(new ControllerEvent.StemToggle(deck, Group: 2), Down(channel, 0x31));
        Assert.Equal(new ControllerEvent.StemToggle(deck, Group: 0), Down(channel, 0x32));
        Assert.Null(Down(channel, 0x33));
        Assert.Equal(new ControllerEvent.StemSolo(deck, Group: 1), Down(channel, 0x34));
        Assert.Equal(new ControllerEvent.StemSolo(deck, Group: 2), Down(channel, 0x35));
        Assert.Equal(new ControllerEvent.StemSolo(deck, Group: 0), Down(channel, 0x36));
        Assert.Null(Down(channel, 0x37));
        Assert.Equal(new ControllerEvent.KeyShiftPad(deck, 0, Pressed: true), Down(channel, 0x70));
    }

    // ---- browse, load, master cue, BEAT arrows ------------------------------------------

    [Fact]
    public void Browse_load_and_master_cue()
    {
        Assert.Equal(new ControllerEvent.BrowsePressed(), Down(MixerChannel, 0x41));
        Assert.Equal(new ControllerEvent.BrowseReleased(), Up(MixerChannel, 0x41));
        Assert.Equal(new ControllerEvent.LoadToDeck(0), Down(MixerChannel, 0x46));
        Assert.Equal(new ControllerEvent.LoadToDeck(1), Down(MixerChannel, 0x47));
        Assert.Equal(new ControllerEvent.MasterCuePressed(), Down(MixerChannel, 0x63));
    }

    [Theory]
    [InlineData(0x4A, -1)]
    [InlineData(0x66, -1)]
    [InlineData(0x4B, 1)]
    [InlineData(0x6B, 1)]
    public void The_beat_arrows_are_the_same_event_with_and_without_shift(int note, int beats)
    {
        Assert.Equal(new ControllerEvent.NudgeGrid(-1, beats), Down(BeatFxChannel, note));
        Assert.Null(Up(BeatFxChannel, note));
    }

    // ---- faders, knobs, wheels -------------------------------------------------------------

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    public void Deck_faders_and_knobs_read_the_msb_and_ignore_the_lsb(int channel, int deck)
    {
        (int Msb, int Lsb, Func<double, ControllerEvent> Event)[] centred =
        [
            (0x00, 0x20, v => new ControllerEvent.TempoMoved(deck, v)),
            (0x04, 0x24, v => new ControllerEvent.TrimMoved(deck, v)),
            (0x07, 0x27, v => new ControllerEvent.EqMoved(deck, EqBand.High, v)),
            (0x0B, 0x2B, v => new ControllerEvent.EqMoved(deck, EqBand.Mid, v)),
            (0x0F, 0x2F, v => new ControllerEvent.EqMoved(deck, EqBand.Low, v)),
        ];
        foreach (var (msb, lsb, evt) in centred)
        {
            Assert.Equal(evt(0.0), Cc(channel, msb, 0));
            Assert.Equal(evt(0.5), Cc(channel, msb, 64));
            Assert.Equal(evt(1.0), Cc(channel, msb, 127));
            Assert.Null(Cc(channel, lsb, 127));
        }
        Assert.Equal(new ControllerEvent.ChannelVolumeMoved(deck, 0.0), Cc(channel, 0x13, 0));
        Assert.Equal(new ControllerEvent.ChannelVolumeMoved(deck, 1.0), Cc(channel, 0x13, 127));
        Assert.Null(Cc(channel, 0x33, 127));
    }

    [Fact]
    public void Mixer_faders_and_knobs_read_the_msb_and_ignore_the_lsb()
    {
        (int Msb, int Lsb, Func<double, ControllerEvent> Event)[] controls =
        [
            (0x1F, 0x3F, v => new ControllerEvent.CrossfaderMoved(v)),
            (0x0C, 0x2C, v => new ControllerEvent.HeadphoneMixMoved(v)),
            (0x17, 0x37, v => new ControllerEvent.FilterMoved(0, v)),
            (0x18, 0x38, v => new ControllerEvent.FilterMoved(1, v)),
        ];
        foreach (var (msb, lsb, evt) in controls)
        {
            Assert.Equal(evt(0.0), Cc(MixerChannel, msb, 0));
            Assert.Equal(evt(1.0), Cc(MixerChannel, msb, 127));
            Assert.Null(Cc(MixerChannel, lsb, 127));
        }
    }

    [Theory]
    [InlineData(0x22, JogSource.TopPlatter)]
    [InlineData(0x29, JogSource.TopPlatter)]
    [InlineData(0x21, JogSource.SideRing)]
    [InlineData(0x23, JogSource.SideRing)]
    public void The_jog_wheel_turns_from_its_rest_value(int control, JogSource source)
    {
        Assert.Equal(new ControllerEvent.JogRotated(0, 1, source), Cc(1, control, 0x41));
        Assert.Equal(new ControllerEvent.JogRotated(1, -1, source), Cc(2, control, 0x3F));
        Assert.Null(Cc(1, control, 0x40));
    }

    [Theory]
    [InlineData(0x01, 1)]
    [InlineData(0x1E, 30)]
    [InlineData(0x7F, -1)]
    [InlineData(0x62, -30)]
    public void The_browse_knob_turns_both_ways(int value, int delta) =>
        Assert.Equal(new ControllerEvent.BrowseRotated(delta), Cc(MixerChannel, 0x40, value));

    // ---- nothing else ------------------------------------------------------------------------

    [Fact]
    public void Every_other_note_is_ignored()
    {
        int[] deckNotes =
        [
            0x0B, 0x0C, 0x10, 0x11, 0x14, 0x1B, 0x1E, 0x20, 0x22, 0x36, 0x3D, 0x3E, 0x3F, 0x47, 0x48, 0x4C, 0x4D, 0x4E, 0x50,
            0x51, 0x53, 0x54, 0x58, 0x60, 0x67, 0x69, 0x6B, 0x6D, 0x6F,
        ];
        // Pages in note order: HOT CUE, PAD FX1 (7), BEAT JUMP, SAMPLER (3 + 3), BEAT LOOP, KEY SHIFT.
        int[] padNotes =
        [
            .. Enumerable.Range(0x00, 8), .. Enumerable.Range(0x10, 7), .. Enumerable.Range(0x20, 8), .. Enumerable.Range(0x30, 3),
            .. Enumerable.Range(0x34, 3), .. Enumerable.Range(0x60, 8), .. Enumerable.Range(0x70, 8),
        ];
        int[] shiftPadNotes = [.. Enumerable.Range(0x00, 8), .. Enumerable.Range(0x20, 8)];
        var expected = new Dictionary<int, int[]>
        {
            [1] = deckNotes, [2] = deckNotes, [BeatFxChannel] = [0x4A, 0x4B, 0x66, 0x6B], [MixerChannel] = [0x41, 0x46, 0x47, 0x63],
            [8] = padNotes, [10] = padNotes, [9] = shiftPadNotes, [11] = shiftPadNotes,
        };

        for (var channel = 1; channel <= 16; channel++)
            Assert.Equal(expected.GetValueOrDefault(channel, []), Enumerable.Range(0, 128).Where(key => Down(channel, key) is not null));
    }

    [Fact]
    public void Every_other_control_is_ignored()
    {
        int[] deckControls = [0x00, 0x04, 0x07, 0x0B, 0x0F, 0x13, 0x21, 0x22, 0x23, 0x29];
        var expected = new Dictionary<int, int[]>
        {
            [1] = deckControls, [2] = deckControls, [MixerChannel] = [0x0C, 0x17, 0x18, 0x1F, 0x40],
        };

        for (var channel = 1; channel <= 16; channel++)
            Assert.Equal(expected.GetValueOrDefault(channel, []), Enumerable.Range(0, 128).Where(control => Cc(channel, control, 1) is not null));
    }
}
