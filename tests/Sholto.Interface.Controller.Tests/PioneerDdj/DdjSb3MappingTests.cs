using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.DdjSb3;

namespace Sholto.Interface.Controller.Tests.PioneerDdj;

public sealed class DdjSb3MappingTests() : PioneerDdjDeviceTests(new DdjSb3Options(), new ExpectedDevice
{
    Name = "DDJ-SB3",
    PadChannels = [8, 9],
    PadShiftOffset = 8,
    Pads = new()
    {
        [PadPage.HotCue] = 0x00, [PadPage.Sampler] = 0x30, [PadPage.BeatJump] = 0x40, [PadPage.PadFx1] = 0x50, [PadPage.BeatLoop] = 0x60,
    },
    PadButtons = new()
    {
        [PadPage.HotCue] = 0x1B, [PadPage.Sampler] = 0x22, [PadPage.BeatJump] = 0x69, [PadPage.PadFx1] = 0x6B, [PadPage.BeatLoop] = 0x6D,
    },
    Buttons = b => new()
    {
        [0x14] = b.FourBeat, [0x50] = b.ReloopExit, [0x12] = b.Previous, [0x13] = b.Next,
        [0x61] = b.In, [0x62] = b.Out, [0x1A] = b.KeyLock,
    },
    BrowsePress = 0x41,
    MasterCue = 0x5B,
    HasHeadphoneMix = false,
    ShiftPlatter = 0x1F,
    ShiftRing = 0x26,
    LoopInLight = 0x61,
    LoopOutLight = 0x62,
    ButtonsLitLikePads = [(PadPage.KeyShift, 0, 0x1A)],
});
