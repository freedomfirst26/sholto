using Sholto.Data.BeatFx;
using Sholto.Interface.Controller.Mappings.DdjFlx4;
using Sholto.Interface.Controller.Midi;
using Sholto.Interface.Controller.Model;

namespace Sholto.Interface.Controller.Tests;

/// <summary>The BEAT FX section on the wire (Mixxx's DDJ-FLX4 values; not yet captured on this unit): channel 5
/// (status 0x94 / 0xB4) carries FX SELECT, FX ON/OFF, CH SELECT and the LEVEL/DEPTH knob.</summary>
public class DdjFlx4BeatFxMappingTests
{
    private const int Ch = 5;
    private readonly DdjFlx4Mapping _mapping = new();

    private ControllerEvent? Press(int note) => _mapping.Translate(new NoteEvent(Ch, note, 127, IsDown: true));
    private ControllerEvent? Release(int note) => _mapping.Translate(new NoteEvent(Ch, note, 0, IsDown: false));

    [Fact]
    public void Fx_select_steps_forward_and_its_shift_chord_steps_back()
    {
        Assert.Equal(new ControllerEvent.BeatFxSelect(+1), Press(0x63));
        Assert.Equal(new ControllerEvent.BeatFxSelect(-1), Press(0x64));
    }

    [Fact]
    public void Fx_on_off_is_a_press()
    {
        Assert.Equal(new ControllerEvent.BeatFxOnOffPressed(), Press(0x47));
    }

    [Theory]
    [InlineData(0x10, BeatFxChannel.Deck1)]
    [InlineData(0x11, BeatFxChannel.Deck2)]
    [InlineData(0x14, BeatFxChannel.Both)]
    public void Ch_select_names_the_channel(int note, BeatFxChannel channel)
    {
        Assert.Equal(new ControllerEvent.BeatFxChannelSelected(channel), Press(note));
    }

    [Theory]
    [InlineData(0x63)]
    [InlineData(0x64)]
    [InlineData(0x47)]
    [InlineData(0x10)]
    [InlineData(0x11)]
    [InlineData(0x14)]
    public void Release_edges_mean_nothing(int note)
    {
        Assert.Null(Release(note));
    }

    [Fact]
    public void The_beat_arrows_on_channel_5_still_nudge()
    {
        Assert.Equal(new ControllerEvent.NudgeGrid(-1, -1), Press(0x4A));
        Assert.Equal(new ControllerEvent.NudgeGrid(-1, +1), Press(0x4B));
    }

    [Theory]
    [InlineData(0, 0.0)]
    [InlineData(127, 1.0)]
    [InlineData(64, 64 / 127.0)]
    public void Level_depth_is_the_msb_over_127(int value, double expected)
    {
        var evt = Assert.IsType<ControllerEvent.BeatFxLevelMoved>(_mapping.Translate(new CcEvent(Ch, 0x02, value)));
        Assert.Equal(expected, evt.Value, 6);
    }

    [Fact]
    public void Level_depth_lsb_is_dropped()
    {
        Assert.Null(_mapping.Translate(new CcEvent(Ch, 0x22, 64)));
    }

    [Fact]
    public void Cc_2_on_a_deck_channel_is_not_the_level()
    {
        Assert.IsNotType<ControllerEvent.BeatFxLevelMoved>(_mapping.Translate(new CcEvent(1, 0x02, 64)));
    }

    [Fact]
    public void The_fx_on_light_is_note_0x47_on_status_0x94()
    {
        Assert.Equal(new byte[] { 0x94, 0x47, 0x7F }, _mapping.RenderLight(new ControllerLight(0, LightFunction.BeatFxOn), true));
        Assert.Equal(new byte[] { 0x94, 0x47, 0x00 }, _mapping.RenderLight(new ControllerLight(0, LightFunction.BeatFxOn), false));
    }

    [Fact]
    public void Beat_fx_option_defaults_are_mixxx_values()
    {
        var o = new DdjFlx4Options();
        Assert.Equal(5, o.BeatFxMidiChannel);
        Assert.Equal(0x63, o.BeatFxSelectNextNote);
        Assert.Equal(0x64, o.BeatFxSelectPreviousNote);
        Assert.Equal(0x47, o.BeatFxOnOffNote);
        Assert.Equal(6, o.BeatFxOnOffCapturedChannel);
        Assert.Equal(0x10, o.BeatFxChannel1Note);
        Assert.Equal(0x11, o.BeatFxChannel2Note);
        Assert.Equal(0x14, o.BeatFxChannelBothNote);
        Assert.Equal(0x02, o.BeatFxLevelControl);
        Assert.Equal(0x94, o.BeatFxOnLightStatus);
        Assert.Equal(0x47, o.BeatFxOnLightNote);
    }
}
