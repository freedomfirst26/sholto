using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.Ddj1000Srt;

namespace Sholto.Interface.Controller.Tests.PioneerDdj;

public sealed class Ddj1000SrtMappingTests() : PioneerDdjDeviceTests(new Ddj1000SrtOptions(), new ExpectedDevice
{
    Name = "DDJ-1000SRT",
    PadChannels = [8, 9],
    PadShiftOffset = 8,
    Pads = new()
    {
        [PadPage.HotCue] = 0x00, [PadPage.PadFx1] = 0x10, [PadPage.BeatJump] = 0x20, [PadPage.Sampler] = 0x30,
        [PadPage.Keyboard] = 0x40, [PadPage.PadFx2] = 0x50, [PadPage.BeatLoop] = 0x60, [PadPage.KeyShift] = 0x70,
    },
    PadButtons = new()
    {
        [PadPage.HotCue] = 0x1B, [PadPage.PadFx1] = 0x1E, [PadPage.BeatJump] = 0x20, [PadPage.Sampler] = 0x22,
        [PadPage.Keyboard] = 0x69, [PadPage.PadFx2] = 0x6B, [PadPage.BeatLoop] = 0x6D, [PadPage.KeyShift] = 0x6F,
    },
    Buttons = b => new()
    {
        [0x10] = b.In, [0x11] = b.Out, [0x14] = b.FourBeat, [0x50] = b.ActiveLoop,
        [0x12] = b.Previous, [0x13] = b.Next, [0x1A] = b.KeyLock,
    },
    BeatArrowChannels = [5],
    MasterCue = 0x63,
    ShiftPlatter = 0x1F,
    ShiftRing = 0x26,
    LoopInLight = 0x10,
    LoopOutLight = 0x11,
    HeadphoneCueLights = false,
    MasterCueLights = false,
    ButtonsLitLikePads = [(PadPage.KeyShift, 0, 0x1A)],
});
