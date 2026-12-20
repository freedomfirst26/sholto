namespace Sholto.App.Analysis.Analyzers.Vocals;

/// <summary>Tunable settings for <see cref="VocalRegionAnalyzer"/> and <see cref="VocalRegionMeter"/>: how a
/// stretch of the vocal stem becomes a green vocal bar, and which bars are thrown out as bleed or noise.</summary>
public sealed class VocalRegionOptions
{
    /// <summary>A peak counts as vocal when it is above this fraction of the vocal stem's own loudest peak.</summary>
    public float PresenceThreshold { get; set; } = 0.12f;

    /// <summary>Spans shorter than this are dropped, in seconds.</summary>
    public double MinSpanSec { get; set; } = 0.20;

    /// <summary>Gaps shorter than this between two spans are bridged, in seconds.</summary>
    public double MergeGapSec { get; set; } = 0.25;

    /// <summary>A bar is kept only when its vocal stem is no more than this many dB below the four stems summed
    /// (median over the bar). Negative.</summary>
    public double MinVocalToMixDb { get; set; } = -18.0;

    /// <summary>A bar is kept only when at least this share of its frames are pitched.</summary>
    public double MinVoicedFraction { get; set; } = 0.25;

    /// <summary>A frame is pitched when its strongest normalised autocorrelation is above this.</summary>
    public double VoicedCorrelation { get; set; } = 0.6;

    /// <summary>Lowest pitch looked for, in Hz.</summary>
    public double PitchMinHz { get; set; } = 70.0;

    /// <summary>Highest pitch looked for, in Hz.</summary>
    public double PitchMaxHz { get; set; } = 900.0;

    /// <summary>The rate the meter works at, in Hz (the stems are averaged down to about this).</summary>
    public int MeterRateHz { get; set; } = 16000;

    /// <summary>Samples per meter frame (64 ms at 16 kHz).</summary>
    public int MeterFrameSamples { get; set; } = 1024;

    /// <summary>Samples between pitch frames.</summary>
    public int PitchHopSamples { get; set; } = 512;
}
