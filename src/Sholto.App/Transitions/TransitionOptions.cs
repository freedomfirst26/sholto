using Sholto.Data.Transitions;

namespace Sholto.App.Transitions;

/// <summary>Timing of the phrase transition (SHIFT + PLAY). Defaults live here.</summary>
public sealed class TransitionOptions
{
    /// <summary>The incoming deck starts silently this many bars before the line.</summary>
    public int PreRollBars { get; set; } = 2;

    /// <summary>A phrase line closer than this many beats goes to the next one.</summary>
    public double MinLeadBeats { get; set; } = 4;

    /// <summary>An incoming cue this many beats or fewer before a phrase line snaps forward to it.</summary>
    public double EntrySnapBeats { get; set; } = 1;

    /// <summary>How far, in bars, the incoming deck may be off its planned bar before it is corrected.</summary>
    public double BarCheckToleranceBars { get; set; } = 0.5;

    /// <summary>How far, in bars, a deck placed exactly on a bar may read short of or past it: a bar read from a whole-sample
    /// position is off by up to half a sample (about 5e-6 bar at 124 BPM). Far above that, far below a frame.</summary>
    public double BarReadToleranceBars { get; set; } = 1e-4;

    /// <summary>The largest tempo difference, as a fraction, still within reach: twice
    /// <c>MagnetismOptions.HoldNudgeCap</c>.</summary>
    public double TempoReachFraction { get; set; } = 0.01;

    /// <summary>While queued, the PLAY lamp and the chip blink once every this many beats.</summary>
    public double ArmedBlinkBeats { get; set; } = 1;

    /// <summary>In pre-roll they blink once every this many beats.</summary>
    public double PreRollBlinkBeats { get; set; } = 0.5;

    /// <summary>How long, in seconds, a refusal stays on show.</summary>
    public double RefusedHoldSec { get; set; } = 2;

    /// <summary>How long a blend lasts after the line, in bars. A cut has no length.</summary>
    public int LengthBars { get; set; } = 8;

    /// <summary>What a transition does until the DJ changes it in the editor.</summary>
    public TransitionShape DefaultShape { get; set; } = TransitionShape.Blend;

    /// <summary>The incoming deck's LOW cap (0..1) until the end of a blend, unless the DJ changes it: 0 holds the bass back.</summary>
    public double DefaultInLow { get; set; } = 0.0;

    /// <summary>When the DJ takes a fader back while mixing, the automation lets go over this many beats.</summary>
    public double ReleaseGlideBeats { get; set; } = 1.0;

    /// <summary>A knob or fader (0..1) that moved further than this was touched: one step of a 7-bit control.</summary>
    public double TouchDeadZone { get; set; } = 1.0 / 127;
}
