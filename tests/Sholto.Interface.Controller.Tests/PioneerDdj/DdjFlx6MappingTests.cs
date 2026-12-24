using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.DdjFlx6;

namespace Sholto.Interface.Controller.Tests.PioneerDdj;

public sealed class DdjFlx6MappingTests() : PioneerDdjDeviceTests(new DdjFlx6Options(), new ExpectedDevice
{
    Name = "DDJ-FLX6",
    PadChannels = [8, 10],
    PadShiftChannels = [9, 11],
    Pads = new()
    {
        [PadPage.HotCue] = 0x00, [PadPage.PadFx1] = 0x10, [PadPage.BeatJump] = 0x20, [PadPage.Sampler] = 0x30,
        [PadPage.Keyboard] = 0x40, [PadPage.KeyShift] = 0x50, [PadPage.BeatLoop] = 0x60,
    },
    PadButtons = new()
    {
        [PadPage.HotCue] = 0x1B, [PadPage.PadFx1] = 0x1E, [PadPage.BeatJump] = 0x20, [PadPage.Sampler] = 0x22,
        [PadPage.Keyboard] = 0x69, [PadPage.BeatLoop] = 0x6D,
    },
    Buttons = b => new()
    {
        [0x10] = b.In, [0x11] = b.Out, [0x14] = b.FourBeat, [0x4C] = b.InAdjust,
        [0x77] = b.OutAdjust, [0x4D] = b.ReloopExit, [0x50] = b.ActiveLoop, [0x51] = b.Previous,
        [0x53] = b.Next, [0x3D] = b.Memory, [0x3E] = b.Delete,
    },
    BeatArrowChannels = [5, 6],
    BeatLeft = 0x06,
    BeatRight = 0x07,
    BrowsePress = 0x41,
    MasterCue = 0x63,
    ShiftPlatter = 0x29,
    ShiftRing = 0x26,
    LoopInLight = 0x10,
    LoopOutLight = 0x11,
});
