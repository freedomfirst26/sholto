using Sholto.Data.Surface;
using Sholto.Interface.Controller.Mappings.Ddj200;

namespace Sholto.Interface.Controller.Tests.PioneerDdj;

public sealed class Ddj200MappingTests() : PioneerDdjDeviceTests(new Ddj200Options(), new ExpectedDevice
{
    Name = "DDJ-200",
    PadChannels = [8, 10],
    PadShiftChannels = [9, 11],
    Pads = new() { [PadPage.HotCue] = 0x00 },
    PadButtons = [],
    Buttons = _ => [],
    MasterCue = 0x63,
    HasBrowseLoadAndTrim = false,
    HasHeadphoneMix = false,
    ShiftPlatter = 0x29,
    LoadedStatus = 0x9F,
});
