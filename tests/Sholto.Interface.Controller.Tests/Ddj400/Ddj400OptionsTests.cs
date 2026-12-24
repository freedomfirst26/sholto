using Sholto.Interface.Controller.Mappings.Ddj400;
using Sholto.Interface.Controller.Mappings.Shared;

namespace Sholto.Interface.Controller.Tests.Ddj400;

public class Ddj400OptionsTests
{
    private readonly Ddj400Options _o = new();

    [Fact]
    public void Names_and_channels()
    {
        Assert.Equal("DDJ-400", _o.DeviceNameMatch);
        Assert.Equal(["DDJ-400"], _o.AudioDeviceNameMatches);
        Assert.Equal((1, 2, 5, 7), (_o.Deck0Channel, _o.Deck1Channel, _o.BeatFxChannel, _o.MixerChannel));
        Assert.Equal((8, 9, 10, 11), (_o.PadDeck0Channel, _o.PadShiftDeck0Channel, _o.PadDeck1Channel, _o.PadShiftDeck1Channel));
    }

    [Fact]
    public void Deck_notes()
    {
        Assert.Equal((0x3F, 0x0B, 0x47, 0x0C, 0x48), (_o.DeckShiftNote, _o.PlayNote, _o.ShiftPlayNote, _o.TransportCueNote, _o.ShiftCueNote));
        Assert.Equal((0x54, 0x58, 0x60, 0x36, 0x67), (_o.HeadphoneCueNote, _o.BeatSyncNote, _o.CycleTempoRangeNote, _o.JogTouchNote, _o.JogTouchShiftNote));
        Assert.Equal((0x10, 0x14, 0x11, 0x4C, 0x4E), (_o.LoopInNote, _o.FourBeatNote, _o.LoopOutNote, _o.LoopInAdjustNote, _o.LoopOutAdjustNote));
        Assert.Equal((0x4D, 0x50, 0x51, 0x53, 0x3E, 0x3D), (_o.ReloopExitNote, _o.ShiftReloopNote, _o.CallPreviousNote, _o.CallNextNote, _o.MemoryDeleteNote, _o.MemorySaveNote));
        Assert.Equal(4, _o.FourBeatLoopBars);
    }

    [Fact]
    public void Pad_notes()
    {
        Assert.Equal((0x1B, 0x6D, 0x20, 0x22), (_o.PadModeHotCueNote, _o.PadModeBeatLoopNote, _o.PadModeBeatJumpNote, _o.PadModeSamplerNote));
        Assert.Equal((0x69, 0x1E, 0x6B, 0x6F), (_o.PadModeKeyboardNote, _o.PadModePadFx1Note, _o.PadModePadFx2Note, _o.PadModeKeyShiftNote));
        Assert.Equal((0x00, 0x10, 0x20, 0x30), (_o.PadHotCueNoteBase, _o.PadFx1NoteBase, _o.PadBeatJumpNoteBase, _o.PadSamplerNoteBase));
        Assert.Equal((0x40, 0x50, 0x60, 0x70), (_o.PadKeyboardNoteBase, _o.PadFx2NoteBase, _o.PadBeatLoopNoteBase, _o.PadKeyShiftNoteBase));
    }

    [Fact]
    public void Pad_jobs()
    {
        var jobs = new PadJobOptions();

        Assert.Equal([-16, 16, -32, 32, -64, 64, -128, 128], jobs.BeatJumpBeats);
        Assert.Equal([0.25, 0.5, 1, 2, 4, 8, 16, 32], jobs.BeatLoopBeats);
        Assert.Equal((0, 1, 2), (jobs.StemVocalsPad, jobs.StemInstrumentalPad, jobs.StemDrumsPad));
        Assert.Equal((4, 5, 6), (jobs.StemSoloVocalsPad, jobs.StemSoloInstrumentalPad, jobs.StemSoloDrumsPad));
        Assert.Equivalent(jobs, _o.PadJobs, strict: true);
    }

    [Fact]
    public void Mixer_notes_controls_and_lights()
    {
        Assert.Equal((0x41, 0x46, 0x47, 0x63), (_o.BrowsePressNote, _o.LoadDeck0Note, _o.LoadDeck1Note, _o.MasterCueNote));
        Assert.Equal((0x4A, 0x4B, 0x66, 0x6B), (_o.BeatLeftNote, _o.BeatRightNote, _o.BeatLeftShiftNote, _o.BeatRightShiftNote));
        Assert.Equal((0x00, 0x04, 0x07, 0x0B, 0x0F, 0x13), (_o.TempoControl, _o.TrimControl, _o.EqHighControl, _o.EqMidControl, _o.EqLowControl, _o.ChannelVolumeControl));
        Assert.Equal((0x1F, 0x0C, 0x17, 0x18), (_o.CrossfaderControl, _o.HeadphoneMixControl, _o.FilterDeck0Control, _o.FilterDeck1Control));
        Assert.Equal((0x40, 0x21, 0x22, 0x23, 0x29, 64), (_o.BrowseRotateControl, _o.JogSideRingControl, _o.JogTopPlatterControl, _o.JogTopPlatterVinylOffControl, _o.JogTopPlatterShiftControl, _o.JogCenter));
        Assert.Equal((0x90, 0x9F), (_o.NoteOnStatusBase, _o.TrackLoadedLightStatus));
        Assert.Equal<byte>(0x7F, _o.LightOnVelocity);
        Assert.Equal<byte>(0x00, _o.LightOffVelocity);
    }
}
