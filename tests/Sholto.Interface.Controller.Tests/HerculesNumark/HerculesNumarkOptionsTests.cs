using Sholto.Interface.Controller.Mappings.DjControlInpulse200;
using Sholto.Interface.Controller.Mappings.DjControlInpulse300;
using Sholto.Interface.Controller.Mappings.DjControlInpulse500;
using Sholto.Interface.Controller.Mappings.DjControlStarlight;
using Sholto.Interface.Controller.Mappings.HerculesDj;
using Sholto.Interface.Controller.Mappings.MixtrackPlatinumFx;
using Sholto.Interface.Controller.Mappings.MixtrackProFx;
using Sholto.Interface.Controller.Mappings.NumarkDj;
using Sholto.Interface.Controller.Mappings.PartyMix;
using Sholto.Interface.Controller.Mappings.Shared;

namespace Sholto.Interface.Controller.Tests.HerculesNumark;

/// <summary>Pins the default numbers. Each device's own are pinned by its mapping test, which compares every message.</summary>
public class HerculesNumarkOptionsTests
{
    [Fact]
    public void What_the_hercules_units_share()
    {
        var o = new HerculesDjOptions();

        Assert.Equal((1, 2, 3, 7, 8), (o.GlobalChannel, o.Deck0Channel, o.Deck1Channel, o.PadDeck0Channel, o.PadDeck1Channel));
        Assert.Equal((5, 6, 5, 6), (o.ShiftDeck0ButtonChannel, o.ShiftDeck1ButtonChannel, o.ShiftDeck0ControlChannel, o.ShiftDeck1ControlChannel));
        Assert.Equal((0x05, 0x06, 0x07, 0x08, 0x0C), (o.SyncNote, o.CueNote, o.PlayNote, o.JogTouchNote, o.HeadphoneCueNote));
        Assert.Equal((0x00, 0x00, 0x01, 0x02, 0x08), (o.CrossfaderControl, o.ChannelVolumeControl, o.FilterControl, o.EqLowControl, o.TempoControl));
        Assert.Equal((0x09, 0x0A, 8, true), (o.JogEdgeControl, o.JogTopControl, o.JogTicksPerStep, o.TempoZeroIsFast));
        Assert.Equal((0x00, 8, 8, 4), (o.PadHotCueNoteBase, o.PadsPerPage, o.PadShiftNoteOffset, o.FourBeatLoopBars));
        Assert.Equal((0x90, (byte)0x7F, (byte)0x00, (byte)0x7F), (o.NoteOnStatusBase, o.LightOnVelocity, o.LightOffVelocity, o.PadLightOnVelocity));
        Assert.Empty(o.ShiftedControls);
        Assert.Empty(o.AudioDeviceNameMatches);
        Assert.Equivalent(new PadJobOptions(), o.PadJobs, strict: true);
    }

    [Fact]
    public void What_the_hercules_units_do_not_share_is_no_control_until_a_device_sets_it()
    {
        var o = new HerculesDjOptions();

        Assert.All(
            new[]
            {
                o.DeckShiftNote, o.SharedShiftNote, o.LoadNote, o.LoopInNote, o.LoopOutNote, o.FourBeatNote, o.ReloopExitNote,
                o.ShiftCallPreviousNote, o.ShiftCallNextNote, o.ShiftLoopInAdjustNote, o.ShiftLoopOutAdjustNote, o.ShiftFourBeatNote,
                o.BrowsePressNote, o.BrowseRotateControl, o.EqMidControl, o.EqHighControl, o.TrimControl,
                o.PadModeHotCueNote, o.PadModeBeatLoopNote, o.PadModeBeatJumpNote, o.PadModeSamplerNote, o.PadModePadFx1Note, o.PadModeKeyShiftNote,
                o.PadBeatLoopNoteBase, o.PadBeatJumpNoteBase, o.PadSamplerNoteBase, o.PadFx1NoteBase, o.PadKeyShiftNoteBase,
            },
            number => Assert.Equal(HerculesDjOptions.None, number));
    }

    [Fact]
    public void What_the_numark_units_share()
    {
        var o = new NumarkDjOptions();

        Assert.Equal((1, 2, 5, 6, 16), (o.Deck0Channel, o.Deck1Channel, o.PadDeck0Channel, o.PadDeck1Channel, o.MixerChannel));
        Assert.Equal((0x00, 0x01, 0x02, 0x02, 0x03), (o.PlayNote, o.CueNote, o.SyncNote, o.LoadDeck0Note, o.LoadDeck1Note));
        Assert.Equal((0x14, 8, 8, 4), (o.PadNoteBase, o.PadsPerDeck, o.PadShiftNoteOffset, o.LoopBars));
        Assert.Equal((0x06, 0x09, 0x1C, 0x08, 0x00), (o.JogControl, o.TempoControl, o.ChannelVolumeControl, o.CrossfaderControl, o.BrowseRotateControl));
        Assert.Equal((1, false, true), (o.JogTicksPerStep, o.TempoZeroIsFast, o.HeadphoneCueHasLight));
        Assert.Equal((0x90, (byte)0x7F, (byte)0x01), (o.NoteOnStatusBase, o.LightOnVelocity, o.LightOffVelocity));
        Assert.Empty(o.StartupMessage);
        Assert.Empty(o.AudioDeviceNameMatches);
        Assert.Equivalent(new PadJobOptions(), o.PadJobs, strict: true);
    }

    [Fact]
    public void What_the_numark_units_do_not_share_is_no_control_until_a_device_sets_it()
    {
        var o = new NumarkDjOptions();

        Assert.All(
            new[]
            {
                o.HeadphoneMixChannel, o.HeadphoneMixControl, o.DeckShiftNote, o.ShiftPlayNote, o.ShiftCueNote, o.HeadphoneCueNote,
                o.JogTouchNote, o.KeyLockNote, o.CycleTempoRangeNote, o.LoopNote, o.ReloopNote, o.CallPreviousNote, o.CallNextNote,
                o.LoopInNote, o.LoopOutNote, o.BrowsePressNote, o.TrimControl, o.EqHighControl, o.EqMidControl, o.EqLowControl, o.FilterControl,
            },
            number => Assert.Equal(NumarkDjOptions.None, number));
    }

    [Fact]
    public void One_step_of_each_wheel_and_the_tempo_sliders_fast_end()
    {
        Assert.Equal((8, true), (new DjControlInpulse200Options().JogTicksPerStep, new DjControlInpulse200Options().TempoZeroIsFast));
        Assert.Equal((8, true), (new DjControlInpulse300Options().JogTicksPerStep, new DjControlInpulse300Options().TempoZeroIsFast));
        Assert.Equal((3, true), (new DjControlInpulse500Options().JogTicksPerStep, new DjControlInpulse500Options().TempoZeroIsFast));
        Assert.Equal((8, true), (new DjControlStarlightOptions().JogTicksPerStep, new DjControlStarlightOptions().TempoZeroIsFast));
        Assert.Equal((2, false), (new MixtrackProFxOptions().JogTicksPerStep, new MixtrackProFxOptions().TempoZeroIsFast));
        Assert.Equal((2, false), (new MixtrackPlatinumFxOptions().JogTicksPerStep, new MixtrackPlatinumFxOptions().TempoZeroIsFast));
        Assert.Equal((6, true), (new PartyMixOptions().JogTicksPerStep, new PartyMixOptions().TempoZeroIsFast));
    }
}
