using Sholto.Data.Surface;
using Sholto.Interface.Controller.Midi;

namespace Sholto.Interface.Controller.Mappings.Shared;

/// <summary>What a pad does, once a device mapping has worked out which pad of which page it is. It knows no wire
/// number, so every controller with these pages gives its pads the same jobs.
/// <para>HOT CUE and PAD FX1 pads 1 to 7 act on both edges; every other pad acts on its press only. With Shift only
/// HOT CUE (it deletes the cue) and BEAT JUMP (pads 7 and 8 change the jump size) mean anything, but a PAD FX1 pad
/// still held when Shift goes down releases as a shifted pad, and that must let go of the effect. KEYBOARD and
/// PAD FX2 pads have no job.</para></summary>
public sealed class PadJobs(PadJobOptions options)
{
    private readonly PadJobOptions _o = options;

    /// <summary>The event of pad <paramref name="pad"/> (0-7) of <paramref name="page"/>, or null when it means nothing.</summary>
    public ControllerEvent? Translate(int deck, PadPage page, int pad, bool shifted, bool isDown) => page switch
    {
        PadPage.HotCue => shifted && !isDown ? null : new ControllerEvent.HotCuePad(deck, pad, shifted, isDown),
        PadPage.PadFx1 => shifted && isDown ? null : Hold(deck, pad, isDown),
        _ when !isDown => null,
        PadPage.BeatJump => pad < _o.BeatJumpBeats.Length
            ? new ControllerEvent.BeatJumpPad(deck, pad, _o.BeatJumpBeats[pad], shifted)
            : null,
        _ when shifted => null,
        PadPage.Sampler => Stem(deck, pad),
        PadPage.BeatLoop => pad < _o.BeatLoopBeats.Length
            ? new ControllerEvent.BeatLoopPad(deck, pad, _o.BeatLoopBeats[pad])
            : null,
        PadPage.KeyShift => new ControllerEvent.KeyShiftPad(deck, pad, Pressed: true),
        _ => null,
    };

    private ControllerEvent? Hold(int deck, int pad, bool isDown) => pad switch
    {
        0 => new ControllerEvent.EchoHold(deck, isDown),
        1 => new ControllerEvent.CrushHold(deck, isDown),
        2 => new ControllerEvent.RollHold(deck, isDown),
        3 => new ControllerEvent.TransHold(deck, isDown),
        4 => new ControllerEvent.ReverbHold(deck, isDown),
        5 => new ControllerEvent.FlangerHold(deck, isDown),
        6 => new ControllerEvent.FilterHold(deck, isDown),
        _ => null,
    };

    private ControllerEvent? Stem(int deck, int pad)
    {
        if (pad == _o.StemDrumsPad) return new ControllerEvent.StemToggle(deck, Group: 0);
        if (pad == _o.StemVocalsPad) return new ControllerEvent.StemToggle(deck, Group: 1);
        if (pad == _o.StemInstrumentalPad) return new ControllerEvent.StemToggle(deck, Group: 2);
        if (pad == _o.StemSoloDrumsPad) return new ControllerEvent.StemSolo(deck, Group: 0);
        if (pad == _o.StemSoloVocalsPad) return new ControllerEvent.StemSolo(deck, Group: 1);
        if (pad == _o.StemSoloInstrumentalPad) return new ControllerEvent.StemSolo(deck, Group: 2);
        return null;
    }
}
