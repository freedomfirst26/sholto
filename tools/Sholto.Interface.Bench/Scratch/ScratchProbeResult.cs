namespace Sholto.Interface.Bench.Scratch;

/// <summary>What <see cref="IScratchProbe"/> measured of one wind, over the steady part of it (from
/// <see cref="ScratchProbeOptions.SettleMs"/> after the grab to the end of the wind). Velocities are source frames
/// moved per output frame (1 = forward at normal speed), measured per 1 ms block of output.</summary>
/// <param name="Case">The wind measured.</param>
/// <param name="MeanRate">Mean velocity over the window; a steady wind should land on the case's rate.</param>
/// <param name="RateJitter">Standard deviation of the block velocities over the magnitude of the mean (0 = perfectly
/// steady).</param>
/// <param name="WrongWayMs">Milliseconds of output that moved against the wind (forward during a backward wind).</param>
/// <param name="StallMs">Milliseconds of output that moved the right way at under
/// <see cref="ScratchProbeOptions.StallFraction"/> of the wind's speed.</param>
/// <param name="SilentMs">Milliseconds of exact silence (a paused deck between strokes), left out of the rest.</param>
/// <param name="MaxStepFrames">Largest jump between two consecutive output samples, in source frames.</param>
/// <param name="StopMs">With a hold after the wind: milliseconds from the hand stopping until the audio first moved
/// under <see cref="ScratchProbeOptions.StopFraction"/> of the wind's speed; null without a hold.</param>
/// <param name="BlockRates">Every block velocity in the window, in order, for a report or a plot.</param>
public sealed record ScratchProbeResult(
    ScratchProbeCase Case,
    double MeanRate,
    double RateJitter,
    double WrongWayMs,
    double StallMs,
    double SilentMs,
    double MaxStepFrames,
    double? StopMs,
    IReadOnlyList<double> BlockRates)
{
    public override string ToString() =>
        $"{Case.Name,-34} mean {MeanRate,6:F3}  jitter {RateJitter,6:P1}  wrong-way {WrongWayMs,5:F0} ms  stall {StallMs,5:F0} ms  silent {SilentMs,5:F0} ms  max-step {MaxStepFrames,6:F2}" + (StopMs is { } stop ? $"  stop {stop,4:F0} ms" : "");
}
