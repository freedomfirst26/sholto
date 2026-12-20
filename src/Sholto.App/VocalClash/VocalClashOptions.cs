namespace Sholto.App.VocalClash;

/// <summary>Thresholds of the vocal-clash forecast. Defaults live here.</summary>
public sealed class VocalClashOptions
{
    /// <summary>How far ahead, in bars at the reference BPM, a clash may start and still count.</summary>
    public int HorizonBars { get; set; } = 32;

    /// <summary>The horizon never exceeds this many real seconds.</summary>
    public double MaxHorizonSec { get; set; } = 90;

    /// <summary>Overlaps shorter than this are ignored.</summary>
    public double MinClashSec { get; set; } = 0.5;

    /// <summary>A deck whose fader/crossfade gain is below this is silent, so its vocals cannot clash.</summary>
    public double AudibleGain { get; set; } = 0.05;

    /// <summary>The "near zero" vocal stem level (SHIFT + EQ, 0..1): a deck playing stems whose vocal level is below this
    /// counts as vocals off, so its vocals cannot clash. The one place this threshold is decided.</summary>
    public double AudibleVocalLevel { get; set; } = 0.1;

    /// <summary>An audible clash within this many bars is "soon".</summary>
    public int SoonBars { get; set; } = 4;

    /// <summary>A span bound must move this far before the spans are republished.</summary>
    public double SpanToleranceSec { get; set; } = 0.05;

    /// <summary>The most loop passes unrolled into the timeline.</summary>
    public int MaxLoopPasses { get; set; } = 256;
}
