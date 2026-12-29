using Sholto.Data.Surface;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Tests.PioneerDdj;

/// <summary>What one device must do, written out a second time from the maker's list, apart from the device's options
/// class. It starts as what every unit of the family sends; each device's test adds the rest. Channels are 1-16.</summary>
public sealed class ExpectedDevice
{
    public required string Name { get; init; }

    /// <summary>The channels of decks 1 and 2's pads, and, where the unit has them, of the same pads with SHIFT.</summary>
    public required int[] PadChannels { get; init; }
    public int[] PadShiftChannels { get; init; } = [];
    /// <summary>For a unit without SHIFT pad channels: how much higher a pad's note is with SHIFT.</summary>
    public int PadShiftOffset { get; init; }
    public bool ShiftDeletesHotCues { get; init; } = true;

    /// <summary>The first note of each pad page, and the button that selects it.</summary>
    public required Dictionary<PadPage, int> Pads { get; init; }
    public required Dictionary<PadPage, int> PadButtons { get; init; }

    /// <summary>What a press of a deck's note does, besides what every unit shares and the pad buttons.</summary>
    public required Func<DeckButtons, Dictionary<int, Func<int, ControllerEvent>>> Buttons { get; init; }
    public int Sync { get; init; } = 0x58;

    public int[] BeatArrowChannels { get; init; } = [];
    public int BeatLeft { get; init; } = 0x4A;
    public int BeatRight { get; init; } = 0x4B;

    public int? BrowsePress { get; init; }
    public bool HasBrowseLoadAndTrim { get; init; } = true;
    public int? MasterCue { get; init; }
    public bool HasHeadphoneMix { get; init; } = true;
    /// <summary>The jog controls sent only with SHIFT.</summary>
    public required int ShiftPlatter { get; init; }
    public int? ShiftRing { get; init; }

    public int? LoopInLight { get; init; }
    public int? LoopOutLight { get; init; }
    public bool HeadphoneCueLights { get; init; } = true;
    public bool MasterCueLights { get; init; } = true;
    public bool PadButtonsLight { get; init; } = true;
    public byte PadOn { get; init; } = 0x7F;
    public int? LoadedStatus { get; init; }
    /// <summary>Buttons that light with a pad: the page, the pad and the button's note.</summary>
    public (PadPage Page, int Pad, byte Note)[] ButtonsLitLikePads { get; init; } = [];
}
