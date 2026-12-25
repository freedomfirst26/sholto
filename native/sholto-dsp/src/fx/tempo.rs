//! `Tempo/TempoMath.cs`.

/// A length in beats as whole samples, held to `1..capacity_frames - 1`. `Math.Round` rounds halves to even.
pub fn beats_to_samples(beats: f64, bpm: f64, sample_rate: u32, capacity_frames: usize) -> usize {
    let samples = libm::rint(beats * (60.0 / bpm) * f64::from(sample_rate)) as i64;
    samples.clamp(1, (capacity_frames as i64 - 1).max(1)) as usize
}

/// The one-pole coefficient of a 5 ms ramp. The exponential is taken in `f64` and rounded once, which is how the C
/// library's `expf` (what .NET calls) comes out.
pub fn five_ms_gain_alpha(sample_rate: u32) -> f32 {
    let x = -1.0_f32 / (0.005 * sample_rate as f32);
    1.0 - libm::exp(f64::from(x)) as f32
}
