using Sholto.Interface.Controller.Mappings.NumarkDj;

namespace Sholto.Interface.Controller.Mappings.MixtrackPlatinumFx;

/// <summary>The Numark Mixtrack Platinum FX's MIDI numbers. <b>Every one of them comes from Mixxx's mapping
/// alone:</b> no MIDI list by the maker was found.
/// <para><b>Experimental: never tried on a real unit.</b> Mixxx asks for the unit's firmware 1.10. The displays in the
/// wheels are not used.</para></summary>
public sealed class MixtrackPlatinumFxOptions : NumarkDjOptions
{
    public MixtrackPlatinumFxOptions()
    {
        DeviceNameMatch = "Mixtrack Platinum FX";
        // Mixxx's manual (hardware/controllers/numark_mixtrack_platinum_fx, "Audio Interface"): a class-compliant card, main
        // output on channels 1-2 and headphones on 3-4.
        AudioDeviceNameMatches = ["Mixtrack Platinum FX Analog", "Mixtrack Platinum FX Multichannel", "Mixtrack_Platinum_FX-"];

        // The unit plays its demo lights until something speaks to it. This is the MIDI standard's own question "who are
        // you?" (Universal Device Inquiry), which Mixxx uses for the same purpose; Sholto ignores the answer. The maker's own
        // messages that Mixxx sends after it (fader cuts, a report of every knob) are left out: no control mapped here is
        // known to need them.
        StartupMessage = [0xF0, 0x7E, 0x00, 0x06, 0x01, 0xF7];

        DeckShiftNote = 0x20;
        ShiftPlayNote = 0x04;
        ShiftCueNote = 0x05;
        HeadphoneCueNote = 0x1B;
        JogTouchNote = 0x06;
        // SHIFT with PITCH BEND + and -.
        KeyLockNote = 0x2B;
        CycleTempoRangeNote = 0x2C;

        // LOOP, 1/2 and x2; with SHIFT they are RELOOP, IN and OUT.
        LoopNote = 0x40;
        ReloopNote = 0x41;
        CallPreviousNote = 0x34;
        CallNextNote = 0x35;
        LoopInNote = 0x36;
        LoopOutNote = 0x37;

        BrowsePressNote = 0x06;
        TrimControl = 0x16;
        EqHighControl = 0x17;
        EqMidControl = 0x18;
        EqLowControl = 0x19;
        FilterControl = 0x1A;
        HeadphoneMixChannel = 16;
        HeadphoneMixControl = 0x0D;
        // Mixxx takes a turn of this wheel for 1024 steps, and 2048 / 1024 = 2.
        JogTicksPerStep = 2;
    }
}
