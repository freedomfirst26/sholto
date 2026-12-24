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

    /// <summary>How long a transition is until the DJ changes it in the editor.</summary>
    public TransitionLength DefaultLength { get; set; } = TransitionLength.Auto;

    /// <summary>How the stems the DJ picks move until the DJ changes it in the editor.</summary>
    public TransitionStemMove DefaultStemMove { get; set; } = TransitionStemMove.Switch;

    /// <summary>The length <see cref="TransitionLength.Auto"/> gives when neither track's sections are known, in bars: one
    /// phrase. A length that is not 4, 8, 16 or 32 goes down to the nearest that is.</summary>
    public int FallbackLengthBars { get; set; } = 8;

    /// <summary>A stem on its way when the DJ takes over stays on from this share of its level (0..1), else it goes off.</summary>
    public double StemStayLevel { get; set; } = 0.5;

    /// <summary>A knob or fader (0..1) that moved further than this was touched: one step of a 7-bit control.</summary>
    public double TouchDeadZone { get; set; } = 1.0 / 127;
}
