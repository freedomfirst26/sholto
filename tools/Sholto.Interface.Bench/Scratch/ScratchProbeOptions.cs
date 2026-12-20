namespace Sholto.Interface.Bench.Scratch;

/// <summary>The probe's fixed set-up: the measurement window and thresholds and the probe track.</summary>
public sealed class ScratchProbeOptions
{
    /// <summary>Seconds the deck plays (or sits) before the platter is grabbed.</summary>
    public double LeadSeconds { get; set; } = 0.5;

    /// <summary>Seconds at the start of the lead the deck always plays at its own speed, to calibrate the master
    /// path's gain; a case with the deck paused pauses it here, before the grab.</summary>
    public double CalibrationSeconds { get; set; } = 0.3;

    /// <summary>Seconds rendered after the hand leaves, so the release is heard.</summary>
    public double TailSeconds { get; set; } = 0.5;

    /// <summary>Milliseconds after the grab before measuring starts: the hand's speed takes over from the deck's.</summary>
    public double SettleMs { get; set; } = 150;

    /// <summary>A block moving the right way at under this fraction of the wind's speed counts as a stall.</summary>
    public double StallFraction { get; set; } = 0.25;

    /// <summary>After a hold, the audio counts as stopped once a block moves under this fraction of the wind's speed.</summary>
    public double StopFraction { get; set; } = 0.05;

    /// <summary>Output frames per measured block (1 ms at 48 kHz).</summary>
    public int BlockFrames { get; set; } = 48;

    /// <summary>Length of the probe track, seconds; the wind starts in its middle.</summary>
    public double TrackSeconds { get; set; } = 30;
}
