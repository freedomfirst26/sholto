using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.DdjFlx10;

namespace Sholto.Interface.Controller.Tests.PioneerDdj;

public sealed class DdjFlx10MappingTests() : PioneerDdjDeviceTests(new DdjFlx10Options(), new ExpectedDevice
{
    Name = "DDJ-FLX10",
    PadChannels = [8, 10],
    PadShiftChannels = [9, 11],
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
        [0x10] = b.In, [0x11] = b.Out, [0x14] = b.FourBeat, [0x4C] = b.InAdjust,
        [0x4D] = b.OutAdjust, [0x50] = b.ActiveLoop, [0x51] = b.Previous, [0x53] = b.Next,
        [0x3D] = b.Memory, [0x3E] = b.Delete, [0x0D] = b.Drums, [0x0E] = b.Vocals,
        [0x0F] = b.Instrumental,
    },
    BeatArrowChannels = [5],
    MasterCue = 0x63,
    ShiftPlatter = 0x1F,
    ShiftRing = 0x26,
    LoopInLight = 0x10,
    LoopOutLight = 0x11,
    MasterCueLights = false,
    ButtonsLitLikePads = [(PadPage.Sampler, 0, 0x0E), (PadPage.Sampler, 1, 0x0F), (PadPage.Sampler, 2, 0x0D)],
});
