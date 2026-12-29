//! The deck meter's reading (`MaxAbs`).

use crate::maths;

/// The largest absolute sample; not a number if any sample is one.
///
/// C# takes the maximum in vector lanes and then across them. Both `Vector.Max` and `MathF.Max` pass a not-a-number
/// through, so one pass in order gives the same answer at any lane width.
pub fn max_abs(samples: &[f32]) -> f32 {
    samples
        .iter()
        .fold(0.0, |peak, &sample| maths::maxf(peak, libm::fabsf(sample)))
}
