//! The steady-1x stem sum of `StemMixDataProvider.ReadChunk`. The C# does it on vectors, lane by lane, with the same
//! operations in the same order as the scalar code, so this loop gives the same bits.

use super::STEM_COUNT;

/// Fills `out` with the gain-weighted sum of the stems from sample `from`. Each stem must reach `from + out.len()`;
/// returns false, writing nothing, if one does not.
pub(super) fn sum_stems(
    stems: [&[f32]; STEM_COUNT],
    gains: [f32; STEM_COUNT],
    from: usize,
    out: &mut [f32],
) -> bool {
    let [s0, s1, s2, s3] = stems.map(|stem| stem.get(from..from + out.len()));
    let (Some(a0), Some(a1), Some(a2), Some(a3)) = (s0, s1, s2, s3) else {
        return false;
    };
    let [g0, g1, g2, g3] = gains;
    let sources = a0.iter().zip(a1).zip(a2).zip(a3);
    if g0 == 1.0 && g1 == 1.0 && g2 == 1.0 && g3 == 1.0 {
        for (sample, (((&x0, &x1), &x2), &x3)) in out.iter_mut().zip(sources) {
            *sample = x0 + x1 + x2 + x3;
        }
    } else {
        for (sample, (((&x0, &x1), &x2), &x3)) in out.iter_mut().zip(sources) {
            *sample = x0 * g0 + x1 * g1 + x2 * g2 + x3 * g3;
        }
    }
    true
}
