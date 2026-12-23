namespace Sholto.App.Audio.Effects;

/// <summary>
/// The level the level-dependent effects (the COLOR filter's resonance drive, CRUSH's quantiser) were tuned at. They were
/// voiced when a SoundFlow pan stage put the deck's signal 3 dB down before them; that stage is now unity, so each of them
/// scales its input by <see cref="InputReference"/> into its non-linearity and back out, and sounds exactly as before.
/// </summary>
public sealed class EffectDriveOptions
{
    /// <summary>Linear gain into the non-linear part of the filter and crush (sqrt(0.5), -3.01 dB: the old pan stage).</summary>
    public double InputReference { get; set; } = 0.70710678118654752;
}
